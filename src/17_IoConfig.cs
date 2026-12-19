using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace ProductCtrl
{
    // ============================================================
    // 试验台 IO 配置（AI / DI / AO / DO）
    // 依据 08_IO配置汇总.csv，21 列：
    //   类型,序号,信号ID,信号名称,单位,板卡号,通道号,AIMax,AIMin,传感器Max,传感器Min,
    //   校准K,校准B,Gk,Gb,Kk,Bb,信号100%,参数名,公式,可见,保存
    // 量程换算（与 LabVIEW 原工程一致）：
    //   归一化 = (raw - AIMin) / (AIMax - AIMin)
    //   工程值 = 传感器Min + 归一化 × (传感器Max - 传感器Min)
    //   校准后 = 工程值 × 校准K + 校准B
    // ============================================================
    public static class IoConfig
    {
        public static readonly List<SignalDef> Ai = new List<SignalDef>();
        public static readonly List<SignalDef> Di = new List<SignalDef>();
        public static readonly List<SignalDef> Ao = new List<SignalDef>();
        public static readonly List<SignalDef> Do = new List<SignalDef>();
        private static bool loaded;

        public static bool Loaded { get { return loaded; } }
        public static int Total { get { return Ai.Count + Di.Count + Ao.Count + Do.Count; } }

        public static List<SignalDef> Of(string kind)
        {
            if (kind == "AI") return Ai;
            if (kind == "DI") return Di;
            if (kind == "AO") return Ao;
            if (kind == "DO") return Do;
            return new List<SignalDef>();
        }

        public static bool Load(out string msg)
        {
            Ai.Clear(); Di.Clear(); Ao.Clear(); Do.Clear();
            string csv = FindCsv();
            if (string.IsNullOrEmpty(csv))
            {
                msg = "未找到 08_IO配置汇总.csv";
                loaded = false;
                return false;
            }

            string[] lines = File.ReadAllLines(csv, Encoding.UTF8);
            for (int i = 1; i < lines.Length; i++)
            {
                string line = lines[i].TrimStart('\uFEFF');
                if (string.IsNullOrWhiteSpace(line)) continue;
                string[] c = SplitCsv(line);
                if (c.Length < 10) continue;

                SignalDef s = new SignalDef();
                string kind = c[0].Trim();
                s.Index = c[1].Trim();
                s.SignalId = c[2].Trim();
                s.Name = c[3].Trim();
                s.Unit = c[4].Trim();
                s.Board = c[5].Trim();
                s.Channel = c[6].Trim();
                s.AiMax = N(c, 7);
                s.AiMin = N(c, 8);
                s.SensorMax = N(c, 9);
                s.SensorMin = N(c, 10);
                s.CalK = c.Length > 11 ? N(c, 11) : 1;
                s.CalB = c.Length > 12 ? N(c, 12) : 0;
                s.Gk = c.Length > 13 ? N(c, 13) : 0;
                s.Gb = c.Length > 14 ? N(c, 14) : 0;
                s.Kk = c.Length > 15 ? N(c, 15) : 0;
                s.Bb = c.Length > 16 ? N(c, 16) : 0;
                s.FullScale = c.Length > 17 ? N(c, 17) : 0;
                s.ParamName = c.Length > 18 ? c[18].Trim() : "";
                s.Formula = c.Length > 19 ? c[19].Trim() : "";
                s.Visible = c.Length > 20 ? (c[20].Trim().ToUpperInvariant() == "Y") : true;
                s.Save = c.Length > 21 ? (c[21].Trim().ToUpperInvariant() == "Y") : true;
                if (s.CalK == 0) s.CalK = 1;

                Of(kind).Add(s);
            }

            // 同步到全局表，供其它模块按 kind 取用
            App.Signals["AI"] = Ai;
            App.Signals["DI"] = Di;
            App.Signals["AO"] = Ao;
            App.Signals["DO"] = Do;

            loaded = Total > 0;
            msg = "载入 IO 配置 AI=" + Ai.Count + " DI=" + Di.Count + " AO=" + Ao.Count + " DO=" + Do.Count;
            App.Log(msg);
            // 原工程校准系数存在 accdb：[04 软件信息查询总表]/[01 软件配置表] 的 校准K/校准B 覆盖 CSV 的 1/0
            if (loaded) AccdbConfig.ApplyCalibration();
            return loaded;
        }

        // 原始采样值（电压/频率）→ 工程值
        public static double Scale(SignalDef s, double raw)
        {
            if (s == null) return raw;
            double span = s.AiMax - s.AiMin;
            double norm = span == 0 ? 0 : (raw - s.AiMin) / span;
            double eng = s.SensorMin + norm * (s.SensorMax - s.SensorMin);
            return eng * s.CalK + s.CalB;
        }

        // 工程值 → 原始采样值（用于 AO 下发）
        public static double Unscale(SignalDef s, double eng)
        {
            if (s == null) return eng;
            double v = (eng - s.CalB) / (s.CalK == 0 ? 1 : s.CalK);
            double span = s.SensorMax - s.SensorMin;
            double norm = span == 0 ? 0 : (v - s.SensorMin) / span;
            return s.AiMin + norm * (s.AiMax - s.AiMin);
        }

        // 把一次采样写入 VarBus（键 = 信号名 / 参数名），带单位与板卡来源
        public static void Publish(SignalDef s, double raw)
        {
            if (s == null) return;
            double eng = Scale(s, raw);
            VarBus.Set(s.Name, eng, s.Unit, s.Board);
            if (!string.IsNullOrEmpty(s.ParamName)) VarBus.Set(s.ParamName, eng, s.Unit, s.Board);
        }

        // 模拟：为每路 AI 生成正弦采样，DI/DO 给布尔
        public static int Simulate(int tick)
        {
            if (!loaded) return 0;
            int n = 0;
            for (int i = 0; i < Ai.Count; i++)
            {
                SignalDef s = Ai[i];
                double mid = (s.AiMin + s.AiMax) / 2;
                double amp = (s.AiMax - s.AiMin) / 2 * 0.7;
                double raw = mid + amp * Math.Sin((tick + i * 3) / 25.0);
                Publish(s, raw);
                n++;
            }
            for (int i = 0; i < Di.Count; i++)
            {
                SignalDef s = Di[i];
                bool on = ((tick / 20 + i) % 3) == 0;
                VarBus.Set(s.Name, on, "bool", s.Board);
                if (!string.IsNullOrEmpty(s.ParamName)) VarBus.Set(s.ParamName, on, "bool", s.Board);
                n++;
            }
            for (int i = 0; i < Do.Count; i++)
            {
                SignalDef s = Do[i];
                // 原 产品参数监控.vi 等已下发（Action Data APSC 信号类型=5 Write DO）过的通道：
                // 保持命令值，模拟采集不得覆盖（键写链见 MonitorDo.Write）
                if (MonitorDo.HasCommand(s.SignalId)) continue;
                bool on = ((tick / 15 + i) % 4) == 0;
                VarBus.Set(s.Name, on, "bool", s.Board);
                if (!string.IsNullOrEmpty(s.ParamName)) VarBus.Set(s.ParamName, on, "bool", s.Board);
                n++;
            }
            return n;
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
                    string p = Path.Combine(Path.GetFullPath(d), "08_IO配置汇总.csv");
                    if (File.Exists(p)) return p;
                }
                catch { }
            }
            return "";
        }

        private static double N(string[] c, int i)
        {
            if (i < 0 || i >= c.Length) return 0;
            double v;
            if (double.TryParse(c[i].Trim().Trim('"'), NumberStyles.Any, CultureInfo.InvariantCulture, out v)) return v;
            return 0;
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
