using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace ApscTest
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
                s.Protocol = c[0];
                s.Direction = c[1];
                // 标号是八进制（如 205、072），按八进制解析成数值存 Label
                int label;
                try { label = Convert.ToInt32(c[2].Trim(), 8); }
                catch { if (!int.TryParse(c[2], out label)) continue; }
                s.Label = label;
                s.Name = c[3];
                s.Range = c.Length > 4 ? c[4] : "";
                s.Unit = c.Length > 5 ? c[5] : "";
                double lsb;
                s.Lsb = c.Length > 6 && double.TryParse(c[6], NumberStyles.Any, CultureInfo.InvariantCulture, out lsb) ? lsb : 0;
                s.Period = c.Length > 7 ? c[7] : "";
                s.Version = 0;
                Signals.Add(s);
                n++;
            }
            loaded = true;
            msg = "载入 429 协议信号(2019+2034) " + n + " 个（RX " + CountRx + " / TX " + CountTx + "）";
            App.Log(msg);
            return true;
        }

        public static int CountRx { get { int c = 0; foreach (ArincSignal s in Signals) if (s.Direction == "RX") c++; return c; } }
        public static int CountTx { get { int c = 0; foreach (ArincSignal s in Signals) if (s.Direction == "TX") c++; return c; } }
        public static bool Loaded { get { return loaded; } }

        private static string FindCsv()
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
                    string p2 = Path.Combine(Path.GetFullPath(d), "429_signals_master.csv");
                    if (File.Exists(p2)) return p2;
                    string p = Path.Combine(Path.GetFullPath(d), "429_signals.csv");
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
                double baseV = 20 + 10 * Math.Sin((tick + s.Label) / 30.0);
                uint word = Arinc429.BuildWord(s.Label, 1,
                    (uint)((baseV / (s.Lsb == 0 ? 1 : s.Lsb)) * 100),
                    0, 3);
                s.RawWord = word;
                s.SSM = 3;
                s.ParityOk = Arinc429.ParityOk(word);
                s.Value = baseV;
                s.Version++;
                s.UpdateTime = DateTime.Now;
                VarBus.Set("429_" + s.Direction + "_" + s.LabelOct, s.Value);
            }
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
