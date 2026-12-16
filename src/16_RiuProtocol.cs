using System;
using System.Collections.Generic;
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

                RiuField f = new RiuField();
                f.MsgId = msgId;
                f.Name = Cell(c, iName).Trim();
                f.OffsetBits = off;
                f.LenBits = len;
                f.Kind = Cell(c, iKind).Trim();
                f.Unit = Cell(c, iUnit).Trim();
                f.Device = Cell(c, iDev).Trim();
                double lsb;
                if (!double.TryParse(Cell(c, iLsb), NumberStyles.Any, CultureInfo.InvariantCulture, out lsb) || lsb == 0)
                    lsb = 1;
                f.Lsb = lsb;
                if (f.Name.Length == 0) continue;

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
            }

            loaded = Fields.Count > 0;
            msg = "载入 422 协议定义 " + Fields.Count + " 个字段 / " + ByMsg.Count + " 个报文";
            App.Log(msg);
            return loaded;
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
