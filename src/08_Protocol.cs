using System;
using System.Collections.Generic;
using System.Data.OleDb;
using System.Globalization;
using System.IO;
using System.Text;

namespace ProductCtrl
{
    // 一个 ARINC429 信号定义（来自通讯协议文档）
    public sealed class ArincSignal
    {
        public string Protocol;      // J4900-2019-A / 2034全电台
        public string Direction;     // RX=ECU接收飞机 / TX=ECU发送飞机
        public int Label;            // 八进制标号
        public string Name;          // 信号名称
        public string Range;         // 正常范围
        public string Unit;          // 单位
        public double Lsb;           // 分辨率
        public string Period;        // 周期 ms
        public string Code = "";     // 码制 BNR / BCD / 离散量
        public string SigType = "";  // 信号类型
        public string Source = "";   // 源
        public string Target = "";   // 目标
        public string Desc = "";     // 位定义要点
        public readonly string[] Bits = new string[33];   // 1..32 位说明

        // 运行值
        public double Value;
        public uint RawWord;
        public int SSM;
        public bool ParityOk;
        public long Version;
        public DateTime UpdateTime;

        // 老版 429-88（神州飞航板卡）专用：老表信号不走 2019/2034 协议库，标号为十进制、SSD 为文本、参数值按老软件格式化
        public bool OldTable;
        public string SsdText = "ARINC429B";
        public string ValueText = "";

        public string LabelOct { get { return Convert.ToString(Label, 8).PadLeft(3, '0'); } }
        public string SsmText
        {
            get
            {
                switch (SSM)
                {
                    case 0: return "故障";
                    case 1: return "无效";
                    case 2: return "测试";
                    case 3: return "正常";
                    default: return "-";
                }
            }
        }
        public override string ToString() { return Name; }
    }

    // ============================================================
    // 协议信号仓库：启动时从 429_signals.csv 载入全部信号
    // 收到 ARINC429 字 -> 按标号找到信号 -> 解码 -> 写入 VarBus
    // 界面靠 VarBus 版本号变化检测刷新，无队列
    // ============================================================
    public static class ProtocolRepo
    {
        public static readonly List<ArincSignal> Signals = new List<ArincSignal>();
        private static readonly Dictionary<int, ArincSignal> ByLabelTx = new Dictionary<int, ArincSignal>();
        private static bool loaded = false;

        // 当前生效的 429 协议名（如 "J4900-2019-A" / "2034全电台"）。
        // 空 = 当前为老协议（控制器报文协议），429 新协议不激活：
        // 只对激活协议的信号做仿真/收发/解析，这样「协议版本选择」是真切换而不是只换界面。
        public static string ActiveProtocol = "";

        // 加载协议：优先 Access 协议库按版本分开的表（429协议信号表_2019 / 429信号位定义表_2019、
        // 429协议信号表_2034 / 429信号位定义表_2034，方便用户每个版本单独改表），
        // 分表不存在时回退合并表 429协议信号表 / 429信号位定义表，再回退 CSV。
        public static bool Load(out string msg)
        {
            Signals.Clear(); ByLabelTx.Clear();
            string keep = ActiveProtocol;
            ActiveProtocol = "";
            string source;
            int n = 0, nb = 0;
            if (LoadFromDb(out n, out nb))
            {
                source = "Access 数据库 " + Path.GetFileName(App.ProtocolMdbPath);
            }
            else
            {
                n = LoadFromCsv();
                nb = LoadBits();
                source = "CSV " + (string.IsNullOrEmpty(FindCsv()) ? "(未找到)" : Path.GetFileName(FindCsv()));
            }
            loaded = true;
            if (keep.Length > 0) SetActiveProtocol(keep);   // 重新载入后恢复当前激活协议
            msg = "载入 429 协议信号 " + n + " 个（RX " + CountRx + " / TX " + CountTx +
                "，位定义 " + nb + " 条，来源 " + source + "）";
            App.Log(msg);
            return true;
        }

        // 从 Access 读取 429 协议。返回 false 表示库/表不可用（由调用方回退 CSV）。
        private static bool LoadFromDb(out int n, out int nb)
        {
            n = 0; nb = 0;
            string db = App.ProtocolMdbPath;
            if (string.IsNullOrEmpty(db) || !File.Exists(db)) return false;
            try
            {
                string conn = "Provider=Microsoft.ACE.OLEDB.12.0;Data Source=" + db + ";Persist Security Info=False;";
                using (OleDbConnection c = new OleDbConnection(conn))
                {
                    c.Open();
                    Dictionary<string, ArincSignal> idx = new Dictionary<string, ArincSignal>();
                    HashSet<string> tables = TableNames(c);
                    HashSet<string> loadedSig = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    HashSet<string> loadedBit = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    NewProtocolVersions.Ensure();

                    // 1) 每个版本单独一张信号表：429协议信号表_<版本键>（版本键来自 新协议版本表）
                    foreach (NewProtocolVersion v in NewProtocolVersions.Items)
                    {
                        string st = "429协议信号表_" + v.Key;
                        if (!tables.Contains(st)) continue;
                        int got = ReadSignalTable(c, st, v.Proto429, null, idx);
                        if (got > 0) { n += got; loadedSig.Add(v.Proto429); }
                    }
                    // 2) 合并表里尚未从分表读到的协议（兼容尚未建分表的版本）
                    if (tables.Contains("429协议信号表"))
                        n += ReadSignalTable(c, "429协议信号表", "", loadedSig, idx);
                    if (n == 0) return false;

                    // 3) 位定义：分表优先（429信号位定义表_<版本键>），其余协议从合并表补
                    foreach (NewProtocolVersion v in NewProtocolVersions.Items)
                    {
                        string bt = "429信号位定义表_" + v.Key;
                        if (!tables.Contains(bt)) continue;
                        int got = ReadBitTable(c, bt, v.Proto429, null, idx);
                        if (got > 0) loadedBit.Add(v.Proto429);
                        nb += got;
                    }
                    if (tables.Contains("429信号位定义表"))
                        nb += ReadBitTable(c, "429信号位定义表", "", loadedBit, idx);
                    return true;
                }
            }
            catch (Exception ex)
            {
                App.Log("429 协议库读取失败，回退 CSV: " + ex.Message);
                Signals.Clear(); ByLabelTx.Clear();
                return false;
            }
        }

        // 库内所有用户表名（忽略大小写）
        private static HashSet<string> TableNames(OleDbConnection c)
        {
            HashSet<string> set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                System.Data.DataTable dt = c.GetOleDbSchemaTable(OleDbSchemaGuid.Tables, new object[] { null, null, null, "TABLE" });
                if (dt != null)
                    foreach (System.Data.DataRow row in dt.Rows)
                    {
                        string nm = Convert.ToString(row["TABLE_NAME"]).Trim();
                        if (nm.Length > 0) set.Add(nm);
                    }
            }
            catch { }
            return set;
        }

        // 读一张 429 信号表。fallbackProto：行内协议列为空时使用的协议名；
        // skipProtos：跳过这些协议的行（合并表补读已从分表加载的协议时用，null=不跳过）
        private static int ReadSignalTable(OleDbConnection c, string table, string fallbackProto,
            HashSet<string> skipProtos, Dictionary<string, ArincSignal> idx)
        {
            int cnt = 0;
            using (OleDbCommand q = new OleDbCommand(
                "SELECT [协议],[方向],[标号],[信号名称],[范围],[单位],[分辨率],[周期ms],[码制],[信号类型],[源],[目标],[说明] FROM [" + table + "] ORDER BY [ID]", c))
            using (OleDbDataReader r = q.ExecuteReader())
            {
                while (r.Read())
                {
                    ArincSignal s = new ArincSignal();
                    s.Protocol = S(r, 0);
                    if (s.Protocol.Length == 0) s.Protocol = fallbackProto ?? "";
                    if (skipProtos != null && skipProtos.Contains(s.Protocol)) continue;
                    s.Direction = S(r, 1);
                    string oct = S(r, 2);
                    int label;
                    try { label = Convert.ToInt32(oct, 8); }
                    catch { if (!int.TryParse(oct, out label)) continue; }
                    s.Label = label;
                    s.Name = S(r, 3); s.Range = S(r, 4); s.Unit = S(r, 5);
                    double lsb;
                    string ls = S(r, 6);
                    s.Lsb = double.TryParse(ls, NumberStyles.Any, CultureInfo.InvariantCulture, out lsb) ? lsb : 0;
                    s.Period = S(r, 7); s.Code = S(r, 8); s.SigType = S(r, 9);
                    s.Source = S(r, 10); s.Target = S(r, 11); s.Desc = S(r, 12);
                    s.Version = 0;
                    Signals.Add(s);
                    string k = s.Protocol + "|" + s.Direction + "|" + oct.TrimStart('0').PadLeft(3, '0');
                    if (!idx.ContainsKey(k)) idx[k] = s;
                    cnt++;
                }
            }
            return cnt;
        }

        // 读一张 429 位定义表；规则同 ReadSignalTable
        private static int ReadBitTable(OleDbConnection c, string table, string fallbackProto,
            HashSet<string> skipProtos, Dictionary<string, ArincSignal> idx)
        {
            int cnt = 0;
            using (OleDbCommand q = new OleDbCommand(
                "SELECT [协议],[方向],[标号],[位],[信号名称] FROM [" + table + "] ORDER BY [ID]", c))
            using (OleDbDataReader r = q.ExecuteReader())
            {
                while (r.Read())
                {
                    int bit;
                    if (!int.TryParse(S(r, 3), out bit) || bit < 1 || bit > 32) continue;
                    string proto = S(r, 0);
                    if (proto.Length == 0) proto = fallbackProto ?? "";
                    if (skipProtos != null && skipProtos.Contains(proto)) continue;
                    string oct = S(r, 2).TrimStart('0').PadLeft(3, '0');
                    ArincSignal s;
                    if (!idx.TryGetValue(proto + "|" + S(r, 1) + "|" + oct, out s)) continue;
                    s.Bits[bit] = S(r, 4);
                    cnt++;
                }
            }
            return cnt;
        }

        private static string S(OleDbDataReader r, int i)
        {
            try { return r.IsDBNull(i) ? "" : Convert.ToString(r.GetValue(i)).Trim(); }
            catch { return ""; }
        }

        // CSV 兜底：读出信号行，返回条数
        private static int LoadFromCsv()
        {
            string csv = FindCsv();
            if (string.IsNullOrEmpty(csv) || !File.Exists(csv)) return 0;
            string[] lines = File.ReadAllLines(csv, Encoding.UTF8);
            int n = 0;
            for (int i = 1; i < lines.Length; i++)
            {
                string line = lines[i].TrimStart('\uFEFF');
                if (string.IsNullOrWhiteSpace(line)) continue;
                string[] c = SplitCsv(line);
                if (c.Length < 4) continue;
                ArincSignal s = new ArincSignal();
                s.Protocol = c[0].Trim();
                s.Direction = c[1].Trim();
                int label;
                try { label = Convert.ToInt32(c[2].Trim(), 8); }
                catch { if (!int.TryParse(c[2], out label)) continue; }
                s.Label = label;
                s.Name = c[3].Trim();
                s.Range = c.Length > 4 ? c[4].Trim() : "";
                s.Unit = c.Length > 5 ? c[5].Trim() : "";
                double lsb;
                s.Lsb = c.Length > 6 && double.TryParse(c[6].Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out lsb) ? lsb : 0;
                s.Period = c.Length > 7 ? c[7].Trim() : "";
                s.Code = c.Length > 8 ? c[8].Trim() : "";
                s.SigType = c.Length > 9 ? c[9].Trim() : "";
                s.Source = c.Length > 10 ? c[10].Trim() : "";
                s.Target = c.Length > 11 ? c[11].Trim() : "";
                s.Desc = c.Length > 12 ? c[12].Trim() : "";
                s.Version = 0;
                Signals.Add(s);
                n++;
            }
            return n;
        }

        // 位定义：协议,方向,标号,位,信号名称（统一列名后位名从"信号名称"列读取）
        private static int LoadBits()
        {
            string csv = FindFile("429_bits.csv");
            if (string.IsNullOrEmpty(csv) || !File.Exists(csv)) return 0;
            Dictionary<string, ArincSignal> idx = new Dictionary<string, ArincSignal>();
            foreach (ArincSignal s in Signals)
            {
                string k = s.Protocol + "|" + s.Direction + "|" + s.LabelOct;
                if (!idx.ContainsKey(k)) idx[k] = s;
            }
            int n = 0;
            string[] lines = File.ReadAllLines(csv, Encoding.UTF8);
            for (int i = 1; i < lines.Length; i++)
            {
                string line = lines[i].TrimStart('\uFEFF');
                if (string.IsNullOrWhiteSpace(line)) continue;
                string[] c = SplitCsv(line);
                if (c.Length < 5) continue;
                ArincSignal s;
                if (!idx.TryGetValue(c[0].Trim() + "|" + c[1].Trim() + "|" + c[2].Trim(), out s)) continue;
                int bit;
                if (!int.TryParse(c[3].Trim(), out bit) || bit < 1 || bit > 32) continue;
                s.Bits[bit] = c[4].Trim();
                n++;
            }
            return n;
        }

        public static int CountRx { get { int c = 0; foreach (ArincSignal s in Signals) if (s.Direction == "RX") c++; return c; } }
        public static int CountTx { get { int c = 0; foreach (ArincSignal s in Signals) if (s.Direction == "TX") c++; return c; } }
        public static int ActiveCountRx { get { int c = 0; foreach (ArincSignal s in Signals) if (s.Direction == "RX" && s.Protocol == ActiveProtocol) c++; return c; } }
        public static int ActiveCountTx { get { int c = 0; foreach (ArincSignal s in Signals) if (s.Direction == "TX" && s.Protocol == ActiveProtocol) c++; return c; } }

        // 当前激活协议的信号（仅激活协议；老协议下为空）
        public static List<ArincSignal> ActiveSignals
        {
            get
            {
                List<ArincSignal> list = new List<ArincSignal>();
                if (string.IsNullOrEmpty(ActiveProtocol)) return list;
                foreach (ArincSignal s in Signals)
                    if (s.Protocol == ActiveProtocol) list.Add(s);
                return list;
            }
        }

        // 真切换：设置当前激活的 429 协议；非激活协议信号的运行值清空（版本号++ 触发界面刷新为「--」/灰灯）
        public static void SetActiveProtocol(string proto)
        {
            proto = (proto ?? "").Trim();
            if (proto == ActiveProtocol) return;
            ActiveProtocol = proto;
            ByLabelTx.Clear();
            foreach (ArincSignal s in Signals)
            {
                if (proto.Length > 0 && s.Protocol == proto) continue;
                if (s.RawWord == 0 && s.Value == 0 && s.SSM == 0 && s.Version == 0) continue;
                s.Value = 0; s.RawWord = 0; s.SSM = 0; s.ParityOk = false;
                s.UpdateTime = DateTime.MinValue;
                s.Version++;
                VarBus.Set("429_" + s.Direction + "_" + s.LabelOct, 0.0, s.Unit, "429:未激活");
            }
            if (proto.Length > 0)
                App.Log("429 激活协议 → " + proto + "（RX " + ActiveCountRx + " / TX " + ActiveCountTx + " 个信号，其余协议停用）");
            else
                App.Log("429 新协议停用（当前为老协议）");
        }

        public static bool Loaded { get { return loaded; } }

        // 全部协议名（去重、保持库内顺序）：J4900-2019-A / 2034全电台
        public static List<string> ProtocolNames()
        {
            List<string> names = new List<string>();
            foreach (ArincSignal s in Signals)
                if (!string.IsNullOrEmpty(s.Protocol) && !names.Contains(s.Protocol)) names.Add(s.Protocol);
            return names;
        }

        // 按协议名+方向取信号；方向传 "" 表示不限。供新界面按新协议信号显示。
        public static List<ArincSignal> SignalsOf(string protocol, string direction)
        {
            List<ArincSignal> list = new List<ArincSignal>();
            foreach (ArincSignal s in Signals)
            {
                if (!string.IsNullOrEmpty(protocol) && s.Protocol != protocol) continue;
                if (!string.IsNullOrEmpty(direction) && s.Direction != direction) continue;
                list.Add(s);
            }
            return list;
        }

        public static List<ArincSignal> SignalsOf(string protocol)
        {
            return SignalsOf(protocol, "");
        }

        private static string FindCsv()
        {
            return FindFile("429_signals.csv");
        }

        private static string FindFile(string name)
        {
            // exe 目录、源码目录、上级目录
            string[] dirs = new string[] {
                App.ExeDir,
                Path.Combine(App.ExeDir, "src"),
                Path.Combine(App.ExeDir, ".."),
                Path.Combine(App.ExeDir, "..", "src"),
            };
            foreach (string d in dirs)
            {
                try
                {
                    string p = Path.Combine(Path.GetFullPath(d), name);
                    if (File.Exists(p)) return p;
                }
                catch { }
            }
            return "";
        }

        // 收到一个 429 字（本软件=飞机侧/EICU 模拟器，收 ECU 回传的 TX 类字）：
        // 查标号的 TX 信号 -> 按位定义解码 -> 更新全局。
        // 只解析当前激活协议（老协议下不解析新协议 429 字）
        public static ArincSignal OnWord(uint word)
        {
            if (!loaded) return null;
            if (string.IsNullOrEmpty(ActiveProtocol)) return null;
            int label = Arinc429.BitsToLabel(word);
            ArincSignal s;
            if (!ByLabelTx.TryGetValue(label, out s))
            {
                // 首次构建索引（TX=ECU 发送飞机 方向；仅当前激活协议）
                foreach (ArincSignal x in Signals)
                    if (x.Direction == "TX" && x.Protocol == ActiveProtocol && x.Label == label && !ByLabelTx.ContainsKey(label))
                        ByLabelTx[label] = x;
                if (!ByLabelTx.TryGetValue(label, out s)) return null;
            }
            s.RawWord = word;
            s.SSM = Arinc429.SSM(word);
            s.ParityOk = Arinc429.ParityOk(word);
            s.Value = ArincCodec.DecodeValue(s, word);
            s.Version++;
            s.UpdateTime = DateTime.Now;
            // 写入 VarBus：TX 回传字用 429_TX_<标号>，同时维持按信号名写入（供监视/曲线）
            VarBus.Set("429_TX_" + s.LabelOct, s.Value, s.Unit, "429:" + s.LabelOct + " 回传");
            if (!string.IsNullOrEmpty(s.Name)) VarBus.Set(s.Name, s.Value, s.Unit, "429:" + s.LabelOct);
            return s;
        }

        // 仿真（无 429 板卡时的数据模拟）：只给当前激活协议的 TX（ECU→飞机 回传）信号
        // 造合格式的字并经 OnWord 解码填值；RX（飞机→APU 下发）方向由飞机侧数据仓
        // （人工/系统时间/采集转发）经 ArincCodec.Encode 组字，在 Arinc429Channel.TxOnce 中发出。
        public static void Simulate(int tick)
        {
            if (!loaded) return;
            if (string.IsNullOrEmpty(ActiveProtocol)) return;
            foreach (ArincSignal s in Signals)
            {
                if (s.Protocol != ActiveProtocol) continue;
                if (s.Direction != "TX") continue;
                uint word = ArincCodec.EncodeSimulated(s, tick);
                if (word == 0) continue;
                OnWord(word);
            }
        }

        // 协议编解码自检：对 2019 / 2034 全部 RX 字按当前数据源组字并校验
        // （标号/SSM/奇校验/解码回环），对全部 TX 字造仿真字校验可解析。
        // 供 --selftest 输出（离线可验证，不依赖硬件）。
        public static string SelfCheck()
        {
            StringBuilder sb = new StringBuilder();
            DateTime fixedNow = new DateTime(2026, 12, 18, 14, 25, 36);
            int total = 0, pass = 0;
            foreach (string proto in ProtocolNames())
            {
                int nRx = 0, nOk = 0, nMan = 0, nTime = 0, nFwd = 0;
                sb.AppendLine("429协议[" + proto + "] 下发(RX) / 回传(TX) 自检：");
                foreach (ArincSignal s in Signals)
                {
                    if (s.Protocol != proto || s.Direction != "RX") continue;
                    nRx++; total++;
                    ArincEncoded e = ArincCodec.Encode(s, fixedNow);
                    bool ok = e.Word != 0 && Arinc429.BitsToLabel(e.Word) == s.Label &&
                              Arinc429.SSM(e.Word) == 3 && Arinc429.ParityOk(e.Word);
                    if (ok && (ArincCodec.IsTimeSignal(s) || ArincCodec.IsDateSignal(s)))
                        ok = Math.Abs(ArincCodec.DecodeValue(s, e.Word) - e.Value) < 0.001;
                    else if (ok && ArincCodec.IsAnalogSignal(s))
                        ok = Math.Abs(ArincCodec.DecodeValue(s, e.Word) - e.Value) <= s.Lsb * 0.5001 + 1e-9;
                    string kind = Aircraft429.SourceKindOf(s);
                    if (kind == Aircraft429.SrcTime) nTime++;
                    else if (kind == Aircraft429.SrcForward) nFwd++;
                    else nMan++;
                    if (ok) { nOk++; pass++; }
                    sb.AppendLine("  RX " + s.LabelOct + " " + s.Name + " => 0x" + e.Word.ToString("X8") +
                        "  来源=" + kind + (ok ? "  OK" : "  FAIL"));
                }
                int nTx = 0, nTxOk = 0;
                foreach (ArincSignal s in Signals)
                {
                    if (s.Protocol != proto || s.Direction != "TX") continue;
                    nTx++; total++;
                    uint w = ArincCodec.EncodeSimulated(s, 7);
                    bool ok = w != 0 && Arinc429.ParityOk(w) && Arinc429.BitsToLabel(w) == s.Label;
                    if (ok && ArincCodec.IsAnalogSignal(s))
                    {
                        double v = ArincCodec.DecodeValue(s, w);
                        ok = !double.IsNaN(v) && !double.IsInfinity(v);
                    }
                    if (ok) { nTxOk++; pass++; }
                }
                sb.AppendLine("  RX 下发 " + nOk + "/" + nRx + "（人工 " + nMan + " · 系统时间 " + nTime +
                    " · 采集转发 " + nFwd + "）；TX 回传解析 " + nTxOk + "/" + nTx);
                sb.AppendLine("  结论：" + ((nOk == nRx && nTxOk == nTx) ? "通过" : "存在失败"));
            }
            sb.AppendLine("合计 " + pass + "/" + total + " 项通过");
            return sb.ToString();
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
                else if (ch == ',' && !q) { r.Add(cur.ToString()); cur.Length = 0; }
                else cur.Append(ch);
            }
            r.Add(cur.ToString());
            return r.ToArray();
        }
    }

    // ============================================================
    // 协议版本规则：来自用户可直接用 Access 编辑的「协议版本规则表」
    //   （工程根 协议库\TestData.mdb，与 429 协议库同一份）。
    // 每行把「版本显示名称 / 写入版本键 / 收报文号+帧长 / 发报文号+帧长」一一对应写好，
    // 版本选择卡片与 RIU 收发规则都从这张表读——用户改表重启即生效，无需改代码/CSV。
    // 表缺失或读取失败时回退到内置默认，保证老版本库也能正常启动。
    // ============================================================
    public sealed class VersionRule
    {
        public int Seq;
        public string Name = "";
        public string Key = "";
        public int RxMsgId;
        public int RxLen;
        public int TxMsgId;
        public int TxLen;
        public string Note = "";

        public override string ToString() { return Name; }
    }

    public static class VersionRules
    {
        public static readonly List<VersionRule> Items = new List<VersionRule>();
        private static bool loaded = false;

        // 内置兜底（表不可用时使用），与原工程 VI 的 7 个协议版本按钮一一对应。
        // 第 7 个按钮「429-88」的事件分支写入键同为「2A」（原工程即如此，不是退出）。
        // 第 1 个按钮「控制器-1A（090）」写入键为「全」= 缺省协议（090 即帧长 90）。
        private static readonly VersionRule[] Fallback = new VersionRule[] {
            new VersionRule { Seq=1, Name="控制器-1A（090）版本协议", Key="全",    RxMsgId=100, RxLen=90,  TxMsgId=101, TxLen=56 },
            new VersionRule { Seq=2, Name="控制器-1B（098）版本协议", Key="1B",    RxMsgId=200, RxLen=98,  TxMsgId=201, TxLen=58 },
            new VersionRule { Seq=3, Name="控制器-1B（128）版本协议", Key="128",   RxMsgId=300, RxLen=128, TxMsgId=301, TxLen=64 },
            new VersionRule { Seq=4, Name="控制器（20A）版本协议",    Key="20A",   RxMsgId=400, RxLen=128, TxMsgId=401, TxLen=64 },
            new VersionRule { Seq=5, Name="控制器（20A_C）版本协议",  Key="20A_C", RxMsgId=500, RxLen=128, TxMsgId=501, TxLen=64 },
            new VersionRule { Seq=6, Name="控制器（2A）版本协议",     Key="2A",    RxMsgId=600, RxLen=128, TxMsgId=601, TxLen=64 },
            new VersionRule { Seq=7, Name="429-88",                   Key="2A",    RxMsgId=600, RxLen=128, TxMsgId=601, TxLen=64 }
        };

        public static string Source = "";

        public static string Load()
        {
            Items.Clear();
            string db = App.ProtocolMdbPath;
            bool ok = false;
            if (!string.IsNullOrEmpty(db) && File.Exists(db))
            {
                try
                {
                    string conn = "Provider=Microsoft.ACE.OLEDB.12.0;Data Source=" + db + ";Persist Security Info=False;";
                    using (OleDbConnection c = new OleDbConnection(conn))
                    {
                        c.Open();
                        using (OleDbCommand q = new OleDbCommand(
                            "SELECT [序号],[版本名称],[版本键],[收报文号],[收帧长],[发报文号],[发帧长],[说明] FROM [协议版本规则表] ORDER BY [序号]", c))
                        using (OleDbDataReader r = q.ExecuteReader())
                        {
                            while (r.Read())
                            {
                                VersionRule v = new VersionRule();
                                v.Seq = PI(r, 0); v.Name = PS(r, 1); v.Key = PS(r, 2);
                                v.RxMsgId = PI(r, 3); v.RxLen = PI(r, 4);
                                v.TxMsgId = PI(r, 5); v.TxLen = PI(r, 6);
                                v.Note = PS(r, 7);
                                Items.Add(v);
                            }
                        }
                    }
                    ok = Items.Count > 0;
                }
                catch { ok = false; }
            }
            if (!ok)
            {
                Items.Clear();
                Items.AddRange(Fallback);
                Source = "内置默认";
            }
            else Source = "Access 数据库 " + Path.GetFileName(db);

            loaded = true;
            string msg = "载入协议版本规则 " + Items.Count + " 条（来源 " + Source + "）";
            App.Log(msg);
            return msg;
        }

        // 确保已加载（供 UI/通讯在初始化前调用）
        public static void Ensure()
        {
            if (!loaded || Items.Count == 0) Load();
        }

        // 按写入版本键找规则；找不到时回退到缺省协议「全」
        // 兼容历史库：早期误把第一个按钮写成独立键「090」，这里映射回「全」
        public static VersionRule ByKey(string key)
        {
            Ensure();
            if (key == "090") key = "全";
            if (!string.IsNullOrEmpty(key))
                foreach (VersionRule v in Items)
                    if (v.Key == key) return v;
            foreach (VersionRule v in Items)
                if (v.Key == "全") return v;
            return Items.Count > 0 ? Items[0] : null;
        }

        // 卡片列表：7 行协议版本全部作为可点击卡片（与原工程 7 个协议版本按钮一一对应）
        // 含第 7 个「429-88」（写入键 2A）。
        public static List<VersionRule> Cards()
        {
            Ensure();
            List<VersionRule> list = new List<VersionRule>();
            foreach (VersionRule v in Items) list.Add(v);
            return list;
        }

        private static string PS(OleDbDataReader r, int i)
        {
            try { return r.IsDBNull(i) ? "" : r.GetValue(i).ToString(); }
            catch { return ""; }
        }
        private static int PI(OleDbDataReader r, int i)
        {
            string s = PS(r, i); int n = 0;
            int.TryParse(s, out n);
            return n;
        }
    }

    // ============================================================
    // 新协议版本：来自用户可用 Access 编辑的「新协议版本表」。
    // 与老协议「协议版本规则表」分开：老界面=7 个老版本，新界面=2019/2034 两套新版本。
    // 新版本区别仅在 429 通讯信号名称；其他通讯链路信号保持不变。
    // ============================================================
    public sealed class NewProtocolVersion
    {
        public int Seq;
        public string Key = "";
        public string Name = "";
        public string Proto429 = "";   // 对应 429协议信号表 的 [协议] 名
        public int SignalCount;
        public int BitCount;
        public string Note = "";
        public override string ToString() { return Name; }
    }

    public static class NewProtocolVersions
    {
        public static readonly List<NewProtocolVersion> Items = new List<NewProtocolVersion>();
        public static string Source = "";
        private static bool loaded = false;

        private static readonly NewProtocolVersion[] Fallback = new NewProtocolVersion[] {
            new NewProtocolVersion { Seq=1, Key="2019", Name="J4900-2019-A（2019新版）", Proto429="J4900-2019-A", SignalCount=44, BitCount=1408 },
            new NewProtocolVersion { Seq=2, Key="2034", Name="2034全电台（2034新版）",   Proto429="2034全电台",   SignalCount=47, BitCount=1504 }
        };

        public static void Ensure()
        {
            if (loaded && Items.Count > 0) return;
            Items.Clear();
            bool ok = false;
            string db = App.ProtocolMdbPath;
            if (!string.IsNullOrEmpty(db) && File.Exists(db))
            {
                try
                {
                    string conn = "Provider=Microsoft.ACE.OLEDB.12.0;Data Source=" + db + ";Persist Security Info=False;";
                    using (OleDbConnection c = new OleDbConnection(conn))
                    {
                        c.Open();
                        using (OleDbCommand q = new OleDbCommand(
                            "SELECT [序号],[版本键],[版本名称],[429协议名],[信号数],[位定义数],[说明] FROM [新协议版本表] ORDER BY [序号]", c))
                        using (OleDbDataReader r = q.ExecuteReader())
                        {
                            while (r.Read())
                            {
                                NewProtocolVersion v = new NewProtocolVersion();
                                v.Seq = PI(r, 0); v.Key = PV(r, 1); v.Name = PV(r, 2); v.Proto429 = PV(r, 3);
                                v.SignalCount = PI(r, 4); v.BitCount = PI(r, 5); v.Note = PV(r, 6);
                                Items.Add(v);
                            }
                        }
                    }
                    ok = Items.Count > 0;
                }
                catch { ok = false; }
            }
            if (!ok)
            {
                Items.Clear();
                Items.AddRange(Fallback);
                Source = "内置默认";
            }
            else Source = "Access 数据库 " + Path.GetFileName(db);
            loaded = true;
            App.Log("载入新协议版本 " + Items.Count + " 套（来源 " + Source + "）");
        }

        private static string PV(OleDbDataReader r, int i)
        {
            try { return r.IsDBNull(i) ? "" : r.GetValue(i).ToString().Trim(); }
            catch { return ""; }
        }
        private static int PI(OleDbDataReader r, int i)
        {
            string s = PV(r, i); int n = 0; int.TryParse(s, out n); return n;
        }
    }

    // ============================================================
    // 当前生效协议状态：让「协议版本选择」是真切换而不是只换界面——
    //   · 新协议（2019 / 2034）：激活对应 429 协议（只仿真/收发/解析该协议信号），
    //     并把选择写入协议库的「协议版本状态」表，重启后仍是该协议、直接进对应新界面；
    //   · 老协议（7 个控制器版本）：写回「协议版本加载」表（原逻辑），停用 429 新协议，
    //     并把类别=老协议写入「协议版本状态」表。
    // 状态表在协议库 TestData.mdb（App.ProtocolMdbPath），单行 ID=1，程序自动维护。
    // ============================================================
    public static class ProtocolState
    {
        public static bool IsNew = false;       // true=当前生效的是新协议（2019/2034）
        public static string NewKey = "";       // 版本键：2019 / 2034
        public static string NewName = "";      // 版本显示名：J4900-2019-A（2019新版）
        public static string Proto429 = "";     // 对应的 429 协议名：J4900-2019-A / 2034全电台
        public static string OldKey = "";       // 老协议当前键（全/1B/128/20A/20A_C/2A）
        public static string OldName = "";      // 老协议当前显示名
        public static string UpdateTime = "";

        // 启动时调用（ProtocolRepo.Load / VersionRules.Load 之后）：读当前协议并应用
        public static void Load()
        {
            IsNew = false; NewKey = ""; NewName = ""; Proto429 = ""; OldKey = ""; OldName = ""; UpdateTime = "";
            string cat, key, name, proto;
            bool ok = ReadState(out cat, out key, out name, out proto);
            if (ok && cat == "新协议" && !App.NewProtoEnabled)
            {
                // 普通版（老软件完整复制）不兼容 2019/2034：库里状态即使为新协议，也按老协议运行
                App.Log("协议版本状态表为「新协议 " + key + "」，老版软件不启用 2019/2034，按老协议处理");
                cat = "";
            }
            if (ok && cat == "新协议")
            {
                NewProtocolVersions.Ensure();
                NewProtocolVersion nv = FindNew(key.Length > 0 ? key : proto);
                if (nv != null)
                {
                    IsNew = true; NewKey = nv.Key; NewName = nv.Name; Proto429 = nv.Proto429;
                    ProtocolRepo.SetActiveProtocol(nv.Proto429);
                    App.Log("当前协议状态：新协议 " + NewName + "（429 " + Proto429 + "，RX " +
                        ProtocolRepo.ActiveCountRx + " / TX " + ProtocolRepo.ActiveCountTx + "）");
                    return;
                }
                App.Log("协议版本状态表的新协议「" + key + "」未在 新协议版本表 中找到，按老协议处理");
            }
            ProtocolRepo.SetActiveProtocol("");
            // 老协议实际生效键以「协议版本加载」表（程序启动读入内存的那份）为准，
            // 状态表里的老键仅作记录（两者不一致时——如换了配置根——以实际生效键为准）
            string oldKey;
            try { oldKey = CommHub.ReadProtocolVersion(); } catch { oldKey = key; }
            if (string.IsNullOrEmpty(oldKey)) oldKey = key.Length > 0 ? key : "全";
            VersionRule vr = VersionRules.ByKey(oldKey);
            name = vr != null ? vr.Name : oldKey;
            OldKey = oldKey; OldName = name;
            App.Log("当前协议状态：老协议 " + name + "（" + oldKey + "）");
        }

        // 重新初始化 / 重载协议库后，按内存状态重新应用激活协议
        public static void Reapply()
        {
            ProtocolRepo.SetActiveProtocol(IsNew ? Proto429 : "");
        }

        // 当前协议显示名（主窗口标题 / 界面「协议版本」框）
        public static string CurrentDisplayName()
        {
            if (IsNew && NewName.Length > 0) return NewName;
            try { return CommHub.ProtocolVersionDisplayName(); } catch { return "全"; }
        }

        // 切换到新协议版本（2019 / 2034）；persist=true 时写「协议版本状态」表
        public static bool SwitchToNew(string keyOrName, bool persist, out string msg)
        {
            msg = "";
            if (!App.NewProtoEnabled)
            {
                msg = "当前为老版软件（不含 2019/2034 新协议），请使用对应分版 exe";
                return false;
            }
            NewProtocolVersions.Ensure();
            NewProtocolVersion nv = FindNew(keyOrName);
            if (nv == null) { msg = "未找到新协议版本：" + (keyOrName ?? ""); return false; }
            bool same = IsNew && NewKey == nv.Key && Proto429 == nv.Proto429 &&
                        ProtocolRepo.ActiveProtocol == nv.Proto429;
            IsNew = true; NewKey = nv.Key; NewName = nv.Name; Proto429 = nv.Proto429;
            OldKey = ""; OldName = "";
            ProtocolRepo.SetActiveProtocol(nv.Proto429);
            if (same && !persist)
            {
                msg = "当前已是新协议版本：" + nv.Name + "（429 协议 " + nv.Proto429 + "）";
                return true;
            }
            string wm = "";
            bool wrote = true;
            if (persist) wrote = WriteState("新协议", nv.Key, nv.Name, nv.Proto429, out wm);
            else UpdateTime = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            msg = "已切换协议版本：" + nv.Name + "（429 协议 " + nv.Proto429 + "，信号 " + CountOf(nv.Proto429) +
                " 个：RX " + ProtocolRepo.ActiveCountRx + " / TX " + ProtocolRepo.ActiveCountTx + "）";
            if (persist)
                msg += wrote ? "；已写入 " + Path.GetFileName(App.ProtocolMdbPath) + "「协议版本状态」"
                            : "；写库失败（" + wm + "），仅本次运行生效";
            else
                msg += "；未写库（仅本次运行生效）";
            App.Log(msg);
            return true;
        }

        // 切换到老协议版本：写「协议版本加载」表（原逻辑）+ 停用 429 新协议 + 写状态表
        public static bool SwitchToOld(string verKey, bool persist, out string msg)
        {
            msg = "";
            if (string.IsNullOrEmpty(verKey))
            {
                try { verKey = CommHub.ReadProtocolVersion(); } catch { verKey = "全"; }
            }
            string oldMsg;
            if (!CommHub.SetProtocolVersion(verKey, out oldMsg))
            {
                msg = string.IsNullOrEmpty(oldMsg) ? "老协议版本写入失败" : oldMsg;
                return false;
            }
            string key = CommHub.ProtocolVersion;
            VersionRule vr = VersionRules.ByKey(key);
            string name = vr != null ? vr.Name : key;
            IsNew = false; NewKey = ""; NewName = ""; Proto429 = "";
            OldKey = key; OldName = name;
            ProtocolRepo.SetActiveProtocol("");
            string wm = "";
            bool wrote = true;
            if (persist) wrote = WriteState("老协议", key, name, "", out wm);
            else UpdateTime = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            msg = "已切换协议版本：" + name + "（" + key + "）；429 新协议已停用（当前为老协议）；" + oldMsg;
            if (persist && !wrote) msg += "；状态表写入失败：" + wm;
            App.Log(msg);
            return true;
        }

        public static NewProtocolVersion FindNew(string keyOrName)
        {
            string k = (keyOrName ?? "").Trim();
            if (k.Length == 0) return null;
            foreach (NewProtocolVersion v in NewProtocolVersions.Items)
            {
                if (string.Equals(v.Key, k, StringComparison.OrdinalIgnoreCase)) return v;
                if (string.Equals(v.Name, k, StringComparison.OrdinalIgnoreCase)) return v;
                if (string.Equals(v.Proto429, k, StringComparison.OrdinalIgnoreCase)) return v;
            }
            foreach (NewProtocolVersion v in NewProtocolVersions.Items)
            {
                if (v.Key.Length > 0 && k.IndexOf(v.Key, StringComparison.OrdinalIgnoreCase) >= 0) return v;
                if (v.Name.Length > 0 && v.Name.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0) return v;
            }
            return null;
        }

        private static int CountOf(string proto)
        {
            int c = 0;
            foreach (ArincSignal s in ProtocolRepo.Signals) if (s.Protocol == proto) c++;
            return c;
        }

        private static string ReadStr(OleDbDataReader r, int i)
        {
            try { return r.IsDBNull(i) ? "" : Convert.ToString(r.GetValue(i)).Trim(); }
            catch { return ""; }
        }

        // 读「协议版本状态」表（协议库 TestData.mdb，ID=1 单行）
        private static bool ReadState(out string cat, out string key, out string name, out string proto)
        {
            cat = key = name = proto = "";
            string db = App.ProtocolMdbPath;
            if (string.IsNullOrEmpty(db) || !File.Exists(db)) return false;
            try
            {
                string conn = "Provider=Microsoft.ACE.OLEDB.12.0;Data Source=" + db + ";Persist Security Info=False;";
                using (OleDbConnection c = new OleDbConnection(conn))
                {
                    c.Open();
                    using (OleDbCommand q = new OleDbCommand("SELECT [协议类别],[版本键],[版本名称],[429协议名] FROM [协议版本状态] WHERE [ID] = 1", c))
                    using (OleDbDataReader r = q.ExecuteReader())
                    {
                        if (!r.Read()) return false;
                        cat = ReadStr(r, 0); key = ReadStr(r, 1); name = ReadStr(r, 2); proto = ReadStr(r, 3);
                    }
                }
                return true;
            }
            catch { return false; }
        }

        // 写「协议版本状态」表；表不存在时自动创建
        private static bool WriteState(string cat, string key, string name, string proto, out string msg)
        {
            msg = "";
            string db = App.ProtocolMdbPath;
            if (string.IsNullOrEmpty(db) || !File.Exists(db)) { msg = "协议库不存在：" + db; return false; }
            try
            {
                string conn = "Provider=Microsoft.ACE.OLEDB.12.0;Data Source=" + db + ";Persist Security Info=False;";
                using (OleDbConnection c = new OleDbConnection(conn))
                {
                    c.Open();
                    try
                    {
                        using (OleDbCommand ct = new OleDbCommand("CREATE TABLE [协议版本状态] ([ID] INTEGER, [协议类别] TEXT(20), [版本键] TEXT(30), [版本名称] TEXT(120), [429协议名] TEXT(100), [更新时间] TEXT(30))", c))
                            ct.ExecuteNonQuery();
                    }
                    catch { }
                    string ts = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                    int affected;
                    using (OleDbCommand q = new OleDbCommand("UPDATE [协议版本状态] SET [协议类别]=?, [版本键]=?, [版本名称]=?, [429协议名]=?, [更新时间]=? WHERE [ID]=1", c))
                    {
                        q.Parameters.AddWithValue("p1", cat);
                        q.Parameters.AddWithValue("p2", key ?? "");
                        q.Parameters.AddWithValue("p3", name ?? "");
                        q.Parameters.AddWithValue("p4", proto ?? "");
                        q.Parameters.AddWithValue("p5", ts);
                        affected = q.ExecuteNonQuery();
                    }
                    if (affected <= 0)
                    {
                        using (OleDbCommand q = new OleDbCommand("INSERT INTO [协议版本状态] ([ID],[协议类别],[版本键],[版本名称],[429协议名],[更新时间]) VALUES (1,?,?,?,?,?)", c))
                        {
                            q.Parameters.AddWithValue("p1", cat);
                            q.Parameters.AddWithValue("p2", key ?? "");
                            q.Parameters.AddWithValue("p3", name ?? "");
                            q.Parameters.AddWithValue("p4", proto ?? "");
                            q.Parameters.AddWithValue("p5", ts);
                            q.ExecuteNonQuery();
                        }
                    }
                    UpdateTime = ts;
                }
                return true;
            }
            catch (Exception ex)
            {
                msg = ex.Message;
                App.Log("协议版本状态写入失败：" + msg);
                return false;
            }
        }
    }
}
