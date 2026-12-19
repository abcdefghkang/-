using System;
using System.Collections.Generic;
using System.Data.OleDb;
using System.Globalization;
using System.IO;
using System.Text;

namespace ProductCtrl
{
    // ============================================================
    // 422 产品协议（RIU4B / RIU4C 自定义报文）
    //
    // 依据 15_协议信号解析定义表_全量.csv：
    //   13 个 MsgID（100/101/200/201/300/301/400/401/500/501/600/601），共 1869 个字段。
    //   每个字段 = (MsgID, 信号名, 位偏移, 位长, 类型, 单位, LSB)。
    // 帧结构（以 MsgID 100 为例）：
    //   [0] 包头字1 [1] 包头字2 [2] 帧计数字 [3] 帧长度字 [4] 保留字 [5] 帧计数反馈字
    //   [6..] bit 级故障字/状态字     [..] U8/U16 数值量     [末尾] 校验和1 / 校验和2
    // 位序：小端（LSB 在低地址位），与 LabVIEW 原生报文一致。
    // ============================================================

    public sealed class RiuField
    {
        public int MsgId;
        public string Name;
        public int OffsetBits;
        public int LenBits;
        public string Kind;      // bit / U8 / U16 / I16 / I8 / U32
        public string Unit;
        public double Lsb;
        public string Device;
        // TDMS 通道属性（原工程 01_Create TDMS file.vi 对 接收值 组通道设的三个属性）：
        // 协议信号解析定义表的 传感器Max / 传感器Min / 信号100% 列，缺列时为 NaN 不写属性
        public double SensorMin = double.NaN;
        public double SensorMax = double.NaN;
        public double Scale100 = double.NaN;
        public bool Signed { get { return Kind == "I16" || Kind == "I8"; } }
        public bool IsBit { get { return LenBits == 1 || Kind == "bit"; } }
        public override string ToString() { return Name; }
    }

    public static class RiuBits
    {
        // 小端位读取：位偏移 0 = 第 0 字节最低位
        public static uint Get(byte[] d, int offBits, int lenBits)
        {
            uint v = 0;
            for (int i = 0; i < lenBits; i++)
            {
                int bit = offBits + i;
                int by = bit >> 3;
                if (by >= d.Length) break;
                if ((d[by] & (1 << (bit & 7))) != 0) v |= (uint)1 << i;
            }
            return v;
        }

        public static void Set(byte[] d, int offBits, int lenBits, uint value)
        {
            for (int i = 0; i < lenBits; i++)
            {
                int bit = offBits + i;
                int by = bit >> 3;
                if (by >= d.Length) break;
                int mask = 1 << (bit & 7);
                if (((value >> i) & 1) != 0) d[by] |= (byte)mask;
                else d[by] &= (byte)~mask;
            }
        }

        // 有符号扩展
        public static int Sign(uint raw, int lenBits)
        {
            uint signBit = 1u << (lenBits - 1);
            if ((raw & signBit) == 0) return (int)raw;
            return (int)(raw | ~((1u << lenBits) - 1));
        }
    }

    public static class RiuProtocol
    {
        public static readonly List<RiuField> Fields = new List<RiuField>();
        private static readonly Dictionary<int, List<RiuField>> ByMsg = new Dictionary<int, List<RiuField>>();
        private static readonly Dictionary<int, int> FrameLen = new Dictionary<int, int>();
        private static readonly Dictionary<int, Dictionary<string, RiuField>> ByName =
            new Dictionary<int, Dictionary<string, RiuField>>();
        private static readonly Dictionary<int, byte[]> LastFrames = new Dictionary<int, byte[]>();
        private static bool loaded;

        public static bool Loaded { get { return loaded; } }
        public static int MsgCount { get { return ByMsg.Count; } }

        public static int[] MsgIds
        {
            get
            {
                int[] a = new int[ByMsg.Count];
                ByMsg.Keys.CopyTo(a, 0);
                Array.Sort(a);
                return a;
            }
        }

        public static bool Load(out string msg)
        {
            Fields.Clear(); ByMsg.Clear(); FrameLen.Clear(); ByName.Clear(); LastFrames.Clear();

            // 1) 优先 Access 协议库按老协议版本分开的表「协议信号解析定义表_<版本键>」
            //    （版本键来自 协议版本规则表：全 / 1B / 128 / 20A / 20A_C / 2A，每版本一张，可用 Access 直接改）；
            //    一张分表都没读到则试合并表「协议信号解析定义表」。
            string src;
            if (LoadFromDb(out src))
            {
                loaded = Fields.Count > 0;
                msg = "载入 422 协议定义 " + Fields.Count + " 个字段 / " + ByMsg.Count + " 个报文（来源 " + src + "）";
                App.Log(msg);
                return loaded;
            }

            // 2) 回退 CSV
            string csv = FindCsv();
            if (string.IsNullOrEmpty(csv))
            {
                msg = "未找到 15_协议信号解析定义表_全量.csv";
                loaded = false;
                return false;
            }

            string[] lines = File.ReadAllLines(csv, Encoding.UTF8);
            if (lines.Length < 2) { msg = "协议定义表为空"; loaded = false; return false; }

            string[] head = SplitCsv(lines[0].TrimStart('\uFEFF'));
            int iMsg = Col(head, "MsgID");
            int iName = Col(head, "信号名称");
            int iLen = Col(head, "长度");
            int iOff = Col(head, "偏移");
            int iUnit = Col(head, "单位");
            int iLsb = Col(head, "LSB");
            int iKind = Col(head, "信号类型");
            int iDev = Col(head, "所属设备");
            int iSMax = Col(head, "传感器Max");
            int iSMin = Col(head, "传感器Min");
            int iS100 = Col(head, "信号100%");

            for (int i = 1; i < lines.Length; i++)
            {
                string line = lines[i];
                if (string.IsNullOrEmpty(line)) continue;
                string[] c = SplitCsv(line);
                if (c.Length <= iOff) continue;
                int msgId, off, len;
                if (!int.TryParse(Cell(c, iMsg), out msgId)) continue;
                if (!int.TryParse(Cell(c, iOff), out off)) continue;
                if (!int.TryParse(Cell(c, iLen), out len) || len <= 0) continue;
                AddField(msgId, Cell(c, iName).Trim(), off, len, Cell(c, iKind).Trim(),
                    Cell(c, iUnit).Trim(), Cell(c, iLsb), Cell(c, iDev).Trim(),
                    iSMax >= 0 ? Cell(c, iSMax) : "", iSMin >= 0 ? Cell(c, iSMin) : "",
                    iS100 >= 0 ? Cell(c, iS100) : "");
            }

            loaded = Fields.Count > 0;
            msg = "载入 422 协议定义 " + Fields.Count + " 个字段 / " + ByMsg.Count + " 个报文";
            App.Log(msg);
            return loaded;
        }

        // 把一个字段加入索引（CSV 与 Access 分表共用；Min/Max/100% 缺列传空串）
        private static bool AddField(int msgId, string name, int off, int len, string kind,
            string unit, string lsbText, string dev, string sMax, string sMin, string s100)
        {
            if (name.Length == 0 || len <= 0) return false;
            RiuField f = new RiuField();
            f.MsgId = msgId;
            f.Name = name;
            f.OffsetBits = off;
            f.LenBits = len;
            f.Kind = kind;
            f.Unit = unit;
            f.Device = dev;
            double lsb;
            if (!double.TryParse((lsbText ?? "").Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out lsb) || lsb == 0)
                lsb = 1;
            f.Lsb = lsb;
            double d;
            if (double.TryParse((sMax ?? "").Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out d)) f.SensorMax = d;
            if (double.TryParse((sMin ?? "").Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out d)) f.SensorMin = d;
            if (double.TryParse((s100 ?? "").Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out d)) f.Scale100 = d;

            Fields.Add(f);
            List<RiuField> list;
            if (!ByMsg.TryGetValue(msgId, out list)) { list = new List<RiuField>(); ByMsg[msgId] = list; }
            list.Add(f);

            Dictionary<string, RiuField> nm;
            if (!ByName.TryGetValue(msgId, out nm)) { nm = new Dictionary<string, RiuField>(); ByName[msgId] = nm; }
            if (!nm.ContainsKey(f.Name)) nm[f.Name] = f;

            int endBits = off + len;
            int cur;
            if (!FrameLen.TryGetValue(msgId, out cur) || endBits > cur * 8)
                FrameLen[msgId] = (endBits + 7) / 8;
            return true;
        }

        // 从 Access 协议库读 422 协议定义：
        //   分表优先——按 协议版本规则表 的版本键依次读 协议信号解析定义表_<版本键>；
        //   分表一张都不存在时读合并表 协议信号解析定义表；都读不到返回 false（由调用方回退 CSV）。
        private static bool LoadFromDb(out string src)
        {
            src = "";
            string db = App.ProtocolMdbPath;
            if (string.IsNullOrEmpty(db) || !File.Exists(db)) return false;
            try
            {
                VersionRules.Ensure();
                string conn = "Provider=Microsoft.ACE.OLEDB.12.0;Data Source=" + db + ";Persist Security Info=False;";
                using (OleDbConnection c = new OleDbConnection(conn))
                {
                    c.Open();
                    HashSet<string> tables = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    try
                    {
                        System.Data.DataTable dt = c.GetOleDbSchemaTable(OleDbSchemaGuid.Tables, new object[] { null, null, null, "TABLE" });
                        if (dt != null)
                            foreach (System.Data.DataRow row in dt.Rows)
                            {
                                string nm = Convert.ToString(row["TABLE_NAME"]).Trim();
                                if (nm.Length > 0) tables.Add(nm);
                            }
                    }
                    catch { }

                    HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    int tablesRead = 0;
                    foreach (VersionRule v in VersionRules.Items)
                    {
                        if (v == null || string.IsNullOrEmpty(v.Key)) continue;
                        if (!seen.Add(v.Key)) continue;
                        string t = "协议信号解析定义表_" + v.Key;
                        if (!tables.Contains(t)) continue;
                        if (ReadDbTable(c, t) > 0) tablesRead++;
                    }
                    if (Fields.Count > 0)
                    {
                        src = "Access 数据库 " + Path.GetFileName(db) + " 分表 协议信号解析定义表_<版本键> ×" + tablesRead;
                        return true;
                    }
                    if (tables.Contains("协议信号解析定义表") && ReadDbTable(c, "协议信号解析定义表") > 0)
                    {
                        src = "Access 数据库 " + Path.GetFileName(db) + " 合并表 协议信号解析定义表";
                        return true;
                    }
                    return false;
                }
            }
            catch (Exception ex)
            {
                App.Log("422 协议定义数据库读取失败，回退 CSV: " + ex.Message);
                Fields.Clear(); ByMsg.Clear(); FrameLen.Clear(); ByName.Clear(); LastFrames.Clear();
                return false;
            }
        }

        // 读一张 协议信号解析定义表（分表或合并表），列按表头名匹配
        private static int ReadDbTable(OleDbConnection c, string table)
        {
            int cnt = 0;
            using (OleDbCommand q = new OleDbCommand("SELECT * FROM [" + table + "]", c))
            using (OleDbDataReader r = q.ExecuteReader())
            {
                int iMsg = -1, iName = -1, iLen = -1, iOff = -1, iUnit = -1, iLsb = -1, iKind = -1, iDev = -1;
                int iSMax = -1, iSMin = -1, iS100 = -1;
                for (int i = 0; i < r.FieldCount; i++)
                {
                    string nm = r.GetName(i).Trim();
                    if (nm == "MsgID" || nm == "标号") iMsg = i;
                    else if (nm == "信号名称") iName = i;
                    else if (nm == "长度") iLen = i;
                    else if (nm == "偏移") iOff = i;
                    else if (nm == "单位") iUnit = i;
                    else if (nm == "LSB") iLsb = i;
                    else if (nm == "信号类型") iKind = i;
                    else if (nm == "所属设备") iDev = i;
                    else if (nm == "传感器Max") iSMax = i;
                    else if (nm == "传感器Min") iSMin = i;
                    else if (nm == "信号100%") iS100 = i;
                }
                if (iMsg < 0 || iName < 0 || iOff < 0 || iLen < 0) return 0;
                while (r.Read())
                {
                    int msgId, off, len;
                    if (!TryInt(r, iMsg, out msgId)) continue;
                    if (!TryInt(r, iOff, out off)) continue;
                    if (!TryInt(r, iLen, out len) || len <= 0) continue;
                    if (AddField(msgId, DbStr(r, iName).Trim(), off, len,
                        iKind >= 0 ? DbStr(r, iKind).Trim() : "",
                        iUnit >= 0 ? DbStr(r, iUnit).Trim() : "",
                        iLsb >= 0 ? DbStr(r, iLsb).Trim() : "",
                        iDev >= 0 ? DbStr(r, iDev).Trim() : "",
                        iSMax >= 0 ? DbStr(r, iSMax) : "", iSMin >= 0 ? DbStr(r, iSMin) : "",
                        iS100 >= 0 ? DbStr(r, iS100) : "")) cnt++;
                }
            }
            return cnt;
        }

        private static string DbStr(OleDbDataReader r, int i)
        {
            try { return r.IsDBNull(i) ? "" : Convert.ToString(r.GetValue(i)).Trim(); }
            catch { return ""; }
        }

        private static bool TryInt(OleDbDataReader r, int i, out int val)
        {
            val = 0;
            try
            {
                if (r.IsDBNull(i)) return false;
                object o = r.GetValue(i);
                if (o is string) return int.TryParse(((string)o).Trim(), out val);
                val = Convert.ToInt32(o);
                return true;
            }
            catch { return false; }
        }

        public static int BytesOf(int msgId)
        {
            int n;
            return FrameLen.TryGetValue(msgId, out n) ? n : 0;
        }

        public static List<RiuField> FieldsOf(int msgId)
        {
            List<RiuField> l;
            return ByMsg.TryGetValue(msgId, out l) ? l : new List<RiuField>();
        }

        // 解一帧报文，写入 VarBus，返回成功解码的字段数
        public static int Decode(int msgId, byte[] data)
        {
            List<RiuField> list;
            if (!ByMsg.TryGetValue(msgId, out list) || data == null) return 0;
            if (data.Length < BytesOf(msgId)) Array.Resize<byte>(ref data, BytesOf(msgId));
            LastFrames[msgId] = (byte[])data.Clone();

            int n = 0;
            for (int i = 0; i < list.Count; i++)
            {
                RiuField f = list[i];
                uint raw = RiuBits.Get(data, f.OffsetBits, f.LenBits);
                string unit = (f.Unit == "/" || f.Unit == "无") ? "" : f.Unit;
                string src = "RIU" + msgId;
                if (f.IsBit)
                {
                    bool on = raw != 0;
                    VarBus.Set("RIU" + msgId + "." + f.Name, on, "bool", src);
                    if (!IsHeaderName(f.Name)) VarBus.Set(f.Name, on, "bool", src);
                }
                else
                {
                    double val;
                    if (f.Signed) val = RiuBits.Sign(raw, f.LenBits) * f.Lsb;
                    else val = raw * f.Lsb;
                    VarBus.Set("RIU" + msgId + "." + f.Name, val, unit, src);
                    // 包头/帧计数/校验和等通用名在 12 个报文里重名，只保留带 MsgID 前缀的键
                    if (!IsHeaderName(f.Name)) VarBus.Set(f.Name, val, unit, src);
                }
                n++;
            }
            return n;
        }

        // 纯解析（不写 VarBus、不更新缓存）：TDMS 接收值/发送值 通道数据用，
        // 对应原 01_ReceiveDataSolve.vi / 02_SendDataSolve.vi 返回的 数据名称 + 值。
        public static void Evaluate(int msgId, byte[] data, List<string> names, List<double> values)
        {
            List<RiuField> list;
            if (!ByMsg.TryGetValue(msgId, out list) || data == null) return;
            for (int i = 0; i < list.Count; i++)
            {
                RiuField f = list[i];
                uint raw = RiuBits.Get(data, f.OffsetBits, f.LenBits);
                double v;
                if (f.IsBit) v = raw != 0 ? 1 : 0;
                else if (f.Signed) v = RiuBits.Sign(raw, f.LenBits) * f.Lsb;
                else v = raw * f.Lsb;
                names.Add(f.Name);
                values.Add(v);
            }
        }

        // 组一帧报文；values 为空则按 0 值成帧，并自动写校验和1/2
        public static byte[] Build(int msgId, IDictionary<string, double> values)
        {
            return Build(msgId, values, BytesOf(msgId));
        }

        // frameLen 可覆盖：串口消息描述表的真实帧长（如 101 = 56 字节，信号定义只覆盖前 45 字节）
        public static byte[] Build(int msgId, IDictionary<string, double> values, int frameLen)
        {
            if (frameLen <= 0) frameLen = BytesOf(msgId);
            if (frameLen <= 0) return new byte[0];
            byte[] frame = new byte[frameLen];
            List<RiuField> list = FieldsOf(msgId);

            for (int i = 0; i < list.Count; i++)
            {
                RiuField f = list[i];
                if (f.Name == "校验和1" || f.Name == "校验和2") continue;
                if ((f.OffsetBits + f.LenBits + 7) / 8 > frameLen) continue;   // 超出帧长的字段不写
                double v = 0;
                if (values != null) values.TryGetValue(f.Name, out v);
                uint raw;
                if (f.IsBit) raw = v != 0 ? 1u : 0u;
                else if (f.Signed) raw = unchecked((uint)(int)Math.Round(v / f.Lsb));
                else raw = unchecked((uint)(long)Math.Round(v / f.Lsb));
                RiuBits.Set(frame, f.OffsetBits, f.LenBits, raw);
            }

            ApplyChecksum(msgId, frame);
            return frame;
        }

        // ============================================================
        // 发送帧（TxMsgId = 协议版本规则表「发报文号」，对应库 串口消息描述表 RxTxFlag='T' 行）
        //   对齐原工程下发链（还原归档 aixml 已核实）：
        //   · 03_ReadConfige.vi 启动时按协议版本查 串口消息描述表 WHERE RxTxFlag='T'
        //     + 协议信号解析定义表 WHERE MsgID=发送帧ID AND 测试模式='Y' —— 与接收同一套表；
        //   · 02_Send Msg Pack / 发送值.vi：包头/帧计数/帧长度/校验 程序自动填，
        //     时/分/秒、年/月/日 由 01_Obtain Date And Time 取系统时间自动填；
        //   · 其余字段值由界面（XControl：APSC运行命令字/有效字/通讯故障字/飞机状态字/
        //     控制模拟量等）人工输入，按字段定义的偏移/长度/LSB 写入帧缓冲后下发。
        // ============================================================
        private static int txTick = 0;

        // 当前协议版本的发送报文号（协议版本规则表「发报文号」；2019/2034 新协议模式回落「全」=101）
        public static int TxMsgId()
        {
            string key = ProtocolState.OldKey;
            if (string.IsNullOrEmpty(key)) key = "全";
            VersionRule vr = VersionRules.ByKey(key);
            return vr == null ? 0 : vr.TxMsgId;
        }

        public static int TxFrameLen()
        {
            string key = ProtocolState.OldKey;
            if (string.IsNullOrEmpty(key)) key = "全";
            VersionRule vr = VersionRules.ByKey(key);
            return vr == null ? 0 : vr.TxLen;
        }

        // 组发送帧：包头 0x55 0xAA、帧长度字、帧计数字自增、
        //   时/分/秒 年/月/日 自动取系统时间，其余字段取 values（键=字段名，缺省 0），校验和1/2 自动
        public static byte[] BuildTx(IDictionary<string, double> values)
        {
            int msgId = TxMsgId();
            int frameLen = TxFrameLen();
            if (msgId <= 0 || frameLen <= 0) return new byte[0];
            byte[] frame = Build(msgId, values, frameLen);
            if (frame.Length == 0) return frame;

            SetFirstOf(frame, msgId, new string[] { "包头字1", "包头1" }, 0x55);
            SetFirstOf(frame, msgId, new string[] { "包头字2", "包头2" }, 0xAA);
            SetFirstOf(frame, msgId, new string[] { "帧长度字", "包长度字" }, (uint)frameLen);
            txTick++;
            SetFirstOf(frame, msgId, new string[] { "帧计数字", "包计数字" }, (uint)(txTick & 0xFF));

            // 日期与时间（01_Obtain Date And Time：年/月/日/时/分/秒 直装字节，不走 LSB 换算）
            FillDateTime(msgId, frame);

            ApplyChecksum(msgId, frame);
            return frame;
        }

        // 当前发送帧的命令字段名：全/1B/128=「APSC运行命令1」，20A/20A_C/2A=「APSC运行命令字1」
        public static string TxCommandField()
        {
            int msgId = TxMsgId();
            if (msgId > 0)
            {
                if (ByteOffsetOf(msgId, "APSC运行命令1") >= 0) return "APSC运行命令1";
                if (ByteOffsetOf(msgId, "APSC运行命令字1") >= 0) return "APSC运行命令字1";
            }
            return "APSC运行命令1";
        }

        // 把当前系统时间写入发送帧的日期/时间字段（直装字节，不走 LSB 换算）。
        //   字段名各版本不同：1B=时/分/秒、年（低位）/年（高位）；20A 系=时分秒、年；
        //   全(101)=包计数字/包长度字 且无日期/校验字段；2A=月-1/日-1/时分秒-1 第二时间戳。
        //   字段不存在则跳过——供 BuildTx 与通讯层周期发送（空闲时报文）共用。
        public static void FillDateTime(int msgId, byte[] frame)
        {
            if (frame == null || frame.Length == 0) return;
            DateTime t = DateTime.Now;
            SetByFieldAll(frame, msgId,
                new string[] { "时/分/秒", "时分秒", "时分秒-1" }, (uint)((t.Hour << 16) | (t.Minute << 8) | t.Second));
            SetByFieldAll(frame, msgId, new string[] { "日", "日-1" }, (uint)t.Day);
            SetByFieldAll(frame, msgId, new string[] { "月", "月-1" }, (uint)t.Month);
            SetByFieldAll(frame, msgId, new string[] { "年（低位）", "年(低位)", "年" }, (uint)(t.Year & 0xFF));
            SetByFieldAll(frame, msgId, new string[] { "年（高位）", "年(高位)", "年-1" }, (uint)((t.Year >> 8) & 0xFF));
        }

        // 按候选名写原始值：凡命中的同义字段全部写入（如 2A 的 时分秒 / 时分秒-1）
        private static void SetByFieldAll(byte[] frame, int msgId, string[] names, uint v)
        {
            for (int i = 0; i < names.Length; i++)
            {
                if (ByteOffsetOf(msgId, names[i]) >= 0) SetByField(frame, msgId, names[i], v);
            }
        }

        // 校验和1/2：
        //   依据 协议提取\通信.txt 表10 注「校验1 = 0～12 字节异或；校验2 = 0 减 0～13 字节之和」
        //   以及 还原归档 07_校验计算.vi「整帧 Σbyte≡0 且 ⊕byte≡0」：
        //     校验和1 = B0..B[n-3] 逐字节异或      → 落在倒数第 2 字节
        //     校验和2 = 0 - Σ(B0..B[n-2]) 的低 8 位 → 落在末字节
        //   （因此整帧 XOR 必为 0、SUM 必为 0 mod 256，可直接复核）
        // 只有信号定义里带「校验和1/2」的报文才计算：100/200/300/400/500/600（收）与 201/401/501/601（发）；
        // 101/301 的定义里没有校验和字段，保持原样。
        public static bool HasChecksum(int msgId)
        {
            Dictionary<string, RiuField> nm;
            return ByName.TryGetValue(msgId, out nm) && nm.ContainsKey("校验和1") && nm.ContainsKey("校验和2");
        }

        public static void ApplyChecksum(int msgId, byte[] frame)
        {
            if (frame == null || frame.Length < 3 || !HasChecksum(msgId)) return;
            int n = frame.Length;
            int x = 0;
            for (int i = 0; i < n - 2; i++) x ^= frame[i];
            frame[n - 2] = (byte)x;
            int sum = 0;
            for (int i = 0; i < n - 1; i++) sum += frame[i];
            frame[n - 1] = (byte)((0 - sum) & 0xFF);
        }

        // 整帧复核：B0..B[n-2] 异或为 0（校验和1 自身被异或掉）且整帧累加为 0 mod 256
        public static bool CheckSum(int msgId, byte[] frame)
        {
            if (frame == null || frame.Length < 3 || !HasChecksum(msgId)) return true;
            int n = frame.Length;
            int x = 0, sum = 0;
            for (int i = 0; i < n - 1; i++) x ^= frame[i];
            for (int i = 0; i < n; i++) sum += frame[i];
            return x == 0 && (sum & 0xFF) == 0;
        }

        // 字段字节偏移（丢帧统计要读帧计数字，不写死字节号）
        public static int ByteOffsetOf(int msgId, string fieldName)
        {
            Dictionary<string, RiuField> nm;
            if (!ByName.TryGetValue(msgId, out nm)) return -1;
            RiuField f;
            if (!nm.TryGetValue(fieldName, out f)) return -1;
            return f.OffsetBits / 8;
        }

        // 生成一帧模拟报文（长度可覆盖）：无硬件时也走同一套组帧/校验/解析链路
        public static byte[] SimFrame(int msgId, int tick, int frameLen)
        {
            if (frameLen <= 0) frameLen = BytesOf(msgId);
            if (frameLen <= 0) return new byte[0];
            List<RiuField> list = FieldsOf(msgId);
            Dictionary<string, double> vals = new Dictionary<string, double>();
            for (int i = 0; i < list.Count; i++)
            {
                RiuField f = list[i];
                if (f.Name == "校验和1" || f.Name == "校验和2") continue;
                if ((f.OffsetBits + f.LenBits + 7) / 8 > frameLen) continue;
                if (IsHeaderName(f.Name)) continue;   // 包头/长度/计数单独写
                vals[f.Name] = SimValue(f, tick);
            }
            byte[] frame = Build(msgId, vals, frameLen);
            // 同步头：协议提取\通信.txt 表10 规定 字节0=0x55、字节1=0xAA（16 位常数 AA55 低字节先发）
            SetFirstOf(frame, msgId, new string[] { "包头字1", "包头1" }, 0x55);
            SetFirstOf(frame, msgId, new string[] { "包头字2", "包头2" }, 0xAA);
            SetFirstOf(frame, msgId, new string[] { "帧计数字", "包计数字" }, (uint)(tick & 0xFF));
            SetFirstOf(frame, msgId, new string[] { "帧长度字", "包长度字" }, (uint)frameLen);
            ApplyChecksum(msgId, frame);
            return frame;
        }

        private static void SetFirstOf(byte[] frame, int msgId, string[] names, uint v)
        {
            for (int i = 0; i < names.Length; i++)
            {
                if (ByteOffsetOf(msgId, names[i]) >= 0) { SetByField(frame, msgId, names[i], v); return; }
            }
        }

        public static byte[] LastFrame(int msgId)
        {
            byte[] b;
            return LastFrames.TryGetValue(msgId, out b) ? b : null;
        }

        // 模拟模式：按字段名生成量纲合理、可校验的帧
        public static int Simulate(int tick)
        {
            if (!loaded) return 0;
            int total = 0;
            foreach (int msgId in MsgIds)
            {
                byte[] frame = SimFrame(msgId, tick, BytesOf(msgId));
                if (frame.Length == 0) continue;
                total += Decode(msgId, frame);
            }
            return total;
        }

        private static void SetByField(byte[] frame, int msgId, string name, uint v)
        {
            Dictionary<string, RiuField> nm;
            if (!ByName.TryGetValue(msgId, out nm)) return;
            RiuField f;
            if (!nm.TryGetValue(name, out f)) return;
            RiuBits.Set(frame, f.OffsetBits, f.LenBits, v);
        }

        // 包头/帧计数/帧长度/保留/校验和/备份 在 12 个报文里重名，不写裸键避免互相覆盖
        private static bool IsHeaderName(string n)
        {
            if (n.StartsWith("包头", StringComparison.Ordinal)) return true;
            if (n == "保留字" || n == "备份" || n == "校验和1" || n == "校验和2") return true;
            if (n.IndexOf("帧计数", StringComparison.Ordinal) >= 0) return true;
            if (n.IndexOf("帧长度", StringComparison.Ordinal) >= 0) return true;
            return false;
        }

        // 按信号名生成模拟量：温度/压力/转速/电压/电流 等给合理区间
        private static double SimValue(RiuField f, int tick)
        {
            string n = f.Name;
            double wave = Math.Sin((tick + f.OffsetBits) / 40.0);
            if (f.IsBit)
            {
                if (n.IndexOf("故障", StringComparison.Ordinal) >= 0) return 0;   // 正常：无故障
                if (n.IndexOf("备份", StringComparison.Ordinal) >= 0) return 0;
                return wave > 0.6 ? 1 : 0;
            }
            if (n.IndexOf("转速", StringComparison.Ordinal) >= 0) return 90 + 8 * wave;
            if (n.IndexOf("温度", StringComparison.Ordinal) >= 0) return 120 + 40 * wave;
            if (n.IndexOf("压力", StringComparison.Ordinal) >= 0) return 300 + 60 * wave;
            if (n.IndexOf("电压", StringComparison.Ordinal) >= 0) return 27.5 + 1.2 * wave;
            if (n.IndexOf("电流", StringComparison.Ordinal) >= 0) return 12 + 4 * wave;
            if (n.IndexOf("计数", StringComparison.Ordinal) >= 0) return tick;
            if (n.IndexOf("位置", StringComparison.Ordinal) >= 0) return 50 + 30 * wave;
            if (n.IndexOf("时间", StringComparison.Ordinal) >= 0) return tick;
            if (n.IndexOf("校验和", StringComparison.Ordinal) >= 0) return 0;
            return 50 + 30 * wave;
        }

        private static string FindCsv()
        {
            List<string> dirs = new List<string>();
            dirs.Add(App.ExeDir);
            try { dirs.Add(Path.Combine(App.ExeDir, "..", "src")); } catch { }
            try { dirs.Add(Path.Combine(App.ExeDir, "..")); } catch { }
            if (!string.IsNullOrEmpty(App.CfgRoot)) dirs.Add(App.CfgRoot);
            foreach (string d in dirs)
            {
                try
                {
                    string p = Path.Combine(Path.GetFullPath(d), "15_协议信号解析定义表_全量.csv");
                    if (File.Exists(p)) return p;
                }
                catch { }
            }
            return "";
        }

        private static int Col(string[] head, string name)
        {
            for (int i = 0; i < head.Length; i++)
                if (head[i].Trim().Trim('"') == name) return i;
            return -1;
        }

        private static string Cell(string[] c, int i)
        {
            if (i < 0 || i >= c.Length) return "";
            return c[i];
        }

        private static string[] SplitCsv(string line)
        {
            List<string> r = new List<string>();
            StringBuilder cur = new StringBuilder();
            bool q = false;
            for (int i = 0; i < line.Length; i++)
            {
                char ch = line[i];
                if (ch == '"')
                {
                    if (q && i + 1 < line.Length && line[i + 1] == '"') { cur.Append('"'); i++; }
                    else q = !q;
                }
                else if (ch == ',' && !q) { r.Add(cur.ToString().Trim()); cur.Length = 0; }
                else cur.Append(ch);
            }
            r.Add(cur.ToString().Trim());
            return r.ToArray();
        }
    }
}
