using System;
using System.Collections.Generic;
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
        private static readonly Dictionary<int, ArincSignal> ByLabelRx = new Dictionary<int, ArincSignal>();
        private static bool loaded = false;

        // CSV 相对源码/ exe 目录查找
        public static bool Load(out string msg)
        {
            Signals.Clear(); ByLabelRx.Clear();
            string csv = FindCsv();
            if (string.IsNullOrEmpty(csv) || !File.Exists(csv))
            {
                msg = "未找到 429_signals.csv";
                loaded = false;
                return false;
            }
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
                // 标号是八进制（如 205、072），按八进制解析成数值存 Label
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
            int nb = LoadBits();
            loaded = true;
            msg = "载入 429 协议信号 " + n + " 个（RX " + CountRx + " / TX " + CountTx +
                "，位定义 " + nb + " 条）";
            App.Log(msg);
            return true;
        }

        // 位定义：协议,方向,标号OCT,位,说明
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
        public static bool Loaded { get { return loaded; } }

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
                @"C:\Users\heiyashi\Desktop\161\产品测控软件\CSharpRewrite\src",
                @"C:\Users\heiyashi\Desktop\161\产品测控软件\CSharpRewrite\bin",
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

        // 收到一个 429 字：查标号的 RX 信号 -> 解码 -> 更新全局
        public static ArincSignal OnWord(uint word)
        {
            if (!loaded) return null;
            int label = Arinc429.BitsToLabel(word);
            ArincSignal s;
            if (!ByLabelRx.TryGetValue(label, out s))
            {
                // 首次构建索引（RX 优先；同标号多协议取第一个）
                foreach (ArincSignal x in Signals)
                    if (x.Direction == "RX" && x.Label == label && !ByLabelRx.ContainsKey(label))
                        ByLabelRx[label] = x;
                if (!ByLabelRx.TryGetValue(label, out s)) return null;
            }
            s.RawWord = word;
            s.SSM = Arinc429.SSM(word);
            s.ParityOk = Arinc429.ParityOk(word);
            s.Lsb = s.Lsb == 0 ? 1 : s.Lsb;
            s.Value = Arinc429.DecodeBNR(word, s.Lsb);
            s.Version++;
            s.UpdateTime = DateTime.Now;
            // 写入 VarBus：键 = 信号标号，模块靠版本号检测
            VarBus.Set("429_RX_" + s.LabelOct, s.Value);
            return s;
        }

        // 仿真：给所有信号（RX/TX）写入模拟值，使信号表不出现空白/故障
        public static void Simulate(int tick)
        {
            if (!loaded) return;
            foreach (ArincSignal s in Signals)
            {
                double baseV = SampleValue(s, tick);
                double lsb = s.Lsb <= 0 ? 1 : s.Lsb;
                uint word = Arinc429.BuildWord(s.Label, 1,
                    (uint)(Math.Abs(baseV) / lsb) * 100,
                    baseV < 0 ? 1 : 0, 3);
                s.RawWord = word;
                s.SSM = 3;
                s.ParityOk = Arinc429.ParityOk(word);
                s.Value = baseV;
                s.Version++;
                s.UpdateTime = DateTime.Now;
                VarBus.Set("429_" + s.Direction + "_" + s.LabelOct, s.Value, s.Unit, "429:" + s.LabelOct);
                if (!string.IsNullOrEmpty(s.Name)) VarBus.Set(s.Name, s.Value, s.Unit, "429:" + s.LabelOct);
            }
        }

        // 按工程范围生成仿真值；离散量/状态字按 0/1 交替
        private static double SampleValue(ArincSignal s, int tick)
        {
            double lo, hi;
            if (ParseRange(s.Range, out lo, out hi))
            {
                double mid = (lo + hi) / 2;
                double amp = (hi - lo) * 0.35;
                return mid + amp * Math.Sin((tick + s.Label) / 30.0);
            }
            if (s.SigType == "模拟量" || s.Code == "BNR")
                return 50 + 30 * Math.Sin((tick + s.Label) / 30.0);
            return ((tick / 20 + s.Label) % 2);
        }

        private static bool ParseRange(string r, out double lo, out double hi)
        {
            lo = 0; hi = 0;
            if (string.IsNullOrEmpty(r)) return false;
            string t = r.Replace("~", "～");
            int i = t.IndexOf('～');
            if (i <= 0) return false;
            if (!double.TryParse(t.Substring(0, i).Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out lo)) return false;
            if (!double.TryParse(t.Substring(i + 1).Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out hi)) return false;
            return hi > lo;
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
}
