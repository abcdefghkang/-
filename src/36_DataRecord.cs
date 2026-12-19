using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace ProductCtrl
{
    // ============================================================
    // 数据保存（复刻原工程「TDMS 存储」链路）
    //
    // 原工程做法（TMDS存储 子VI，还原归档 AIXML 已逐帧核对，见 40_TdmsStore.cs 头注）：
    //   · 主界面「试验状态」Value Change → 队列 → TCP StartLog / StopLog；
    //   · 01_Create TDMS file.vi 建两个 TDMS 文件（D:\APSC与RIU通信数据 + D:\Event数据包），
    //     02_SaveData.vi 每周期按 mod6 轮转批量写 RIU4B/4C 接收源码·接收值·发送源码·发送值·错误，
    //     06_SaveEventData.vi 记事件（组Data 通道[Event数据包,校验]），05_QuitSaveData.vi 收尾；
    //   · 0 号面板「TDMS存储」灯 + 「上电存储计数」指示当前是否在存、已存多少条。
    //
    // C# 移植（2026-12-19）：保存格式默认 TDMS（Measurement Studio NationalInstruments.Tdms，
    // 与原工程结构逐组逐通道一致，40_TdmsStore.cs）；CSV 为可选预留（保存设置界面勾选），
    // 供本程序自带的「数据回放」窗口读回。
    //   应用程序\data\yyyy_MM_dd_HHhMMmSSs\   记录信息.txt / 事件记录.csv(可选) / 数据记录_*.csv(可选)
    //   D:\APSC与RIU通信数据\[RIU<时间戳>]test.tdms   （主数据文件，原目录/文件名规则）
    //   D:\Event数据包\[RIU<时间戳>]test.tdms         （事件文件）
    // ============================================================
    public static class DataRecorder
    {
        // 采样周期（原工程按采集周期落盘，这里取 5Hz，兼顾曲线平滑与文件体积）
        public const int SamplePeriodMs = 200;

        private static readonly object Sync = new object();
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        private static bool recording;
        private static long sampleCount;
        private static DateTime startedAt;
        private static string folder = "";
        private static string dataFile = "";
        private static string eventFile = "";
        private static StreamWriter dataW, eventW;
        private static List<string> columns = new List<string>();
        private static readonly string[] RawCols = { "RIU4B接收源码", "RIU4B发送源码", "RIU4C接收源码", "RIU4C发送源码" };
        private static long lastSampleMs;
        private static string lastError = "";

        // 保存格式选项（保存界面）：TDMS 默认保存（原工程唯一格式），CSV 可选预留
        private static bool saveTdms = true;
        private static bool saveCsv = false;
        private static bool settingsLoaded;

        public static bool SaveTdms
        {
            get { LoadSettings(); return saveTdms; }
            set { saveTdms = value; SaveSettings(); }
        }
        public static bool SaveCsv
        {
            get { LoadSettings(); return saveCsv; }
            set { saveCsv = value; SaveSettings(); }
        }

        private static void LoadSettings()
        {
            if (settingsLoaded) return;
            settingsLoaded = true;
            try
            {
                string p = Path.Combine(RootDir, "保存设置.ini");
                if (!File.Exists(p)) return;
                string[] lines = File.ReadAllLines(p, Encoding.UTF8);
                for (int i = 0; i < lines.Length; i++)
                {
                    string l = lines[i].Trim();
                    if (l.StartsWith("SaveTdms", StringComparison.OrdinalIgnoreCase))
                        saveTdms = l.Substring(l.IndexOf('=') + 1).Trim() != "0";
                    else if (l.StartsWith("SaveCsv", StringComparison.OrdinalIgnoreCase))
                        saveCsv = l.Substring(l.IndexOf('=') + 1).Trim() == "1";
                }
            }
            catch { }
        }

        private static void SaveSettings()
        {
            try
            {
                Directory.CreateDirectory(RootDir);
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("[记录]");
                sb.AppendLine("SaveTdms=" + (saveTdms ? "1" : "0"));
                sb.AppendLine("SaveCsv=" + (saveCsv ? "1" : "0"));
                File.WriteAllText(Path.Combine(RootDir, "保存设置.ini"), sb.ToString(), new UTF8Encoding(true));
            }
            catch { }
        }

        public static bool Recording { get { lock (Sync) { return recording; } } }
        public static long SampleCount { get { lock (Sync) { return sampleCount; } } }
        public static string CurrentFolder { get { lock (Sync) { return folder; } } }
        public static string CurrentFile { get { lock (Sync) { return dataFile; } } }
        public static string LastError { get { lock (Sync) { return lastError; } } }
        public static double ElapsedSeconds
        {
            get { return recording ? (DateTime.Now - startedAt).TotalSeconds : 0; }
        }

        // 最近一次记录的数据文件（数据 → 打开最近一次记录 用）
        public static string LatestFile()
        {
            try
            {
                string root = RootDir;
                if (!Directory.Exists(root)) return "";
                string[] dirs = Directory.GetDirectories(root);
                Array.Sort(dirs);
                for (int i = dirs.Length - 1; i >= 0; i--)
                {
                    string[] files = Directory.GetFiles(dirs[i], "数据记录_*.csv");
                    if (files.Length > 0) return files[0];
                }
                string[] top = Directory.GetFiles(root, "数据记录_*.csv");
                if (top.Length > 0) return top[0];
            }
            catch { }
            return "";
        }

        // 记录根目录：沿用原工程 Obtain File Path.vi 的常量「应用程序\data\」
        public static string RootDir
        {
            get
            {
                string baseDir = string.IsNullOrEmpty(App.ExeDir) ? "." : App.ExeDir;
                return Path.Combine(Path.Combine(baseDir, "应用程序"), "data");
            }
        }

        // ------------------------------------------------------------
        // 开始记录：建目录/建文件/写表头/登记信息（对应 01_Create TDMS file.vi）
        // ------------------------------------------------------------
        public static bool Start()
        {
            lock (Sync)
            {
                if (recording) return true;
                LoadSettings();
                if (!saveTdms && !saveCsv)
                {
                    lastError = "保存设置里 TDMS 与 CSV 均未勾选，请至少选择一种保存格式";
                    return false;
                }
                try
                {
                    DateTime now = DateTime.Now;
                    // 原工程文件名格式 %Y_%m_%d_%Hh%Mm%Ss
                    string stamp = now.ToString("yyyy_MM_dd_") + now.Hour.ToString("00") + "h" +
                                   now.Minute.ToString("00") + "m" + now.Second.ToString("00") + "s";
                    string root = RootDir;
                    folder = Path.Combine(root, stamp);
                    Directory.CreateDirectory(folder);

                    // TDMS（默认，对应原 01_Create TDMS file.vi：主文件 + Event 文件）
                    if (saveTdms)
                    {
                        if (!TdmsStore.Start())
                        {
                            lastError = "TDMS 建文件失败: " + TdmsStore.LastError;
                            if (!saveCsv) { recording = false; return false; }
                            App.Log(lastError + "（已按设置继续保存 CSV）");
                        }
                    }

                    // CSV（可选预留）
                    if (saveCsv)
                    {
                        dataFile = Path.Combine(folder, "数据记录_" + stamp + ".csv");
                        eventFile = Path.Combine(folder, "事件记录.csv");
                        columns = CollectColumns();

                        UTF8Encoding enc = new UTF8Encoding(true);
                        dataW = new StreamWriter(dataFile, false, enc);
                        StringBuilder h = new StringBuilder();
                        h.Append("时刻(s),时间");
                        for (int i = 0; i < columns.Count; i++) h.Append(',').Append(Csv(columns[i]));
                        for (int i = 0; i < RawCols.Length; i++) h.Append(',').Append(Csv(RawCols[i]));
                        dataW.WriteLine(h.ToString());
                        dataW.Flush();

                        eventW = new StreamWriter(eventFile, false, enc);
                        eventW.WriteLine("时刻(s),时间,类型,内容");
                        eventW.Flush();
                    }
                    else
                    {
                        dataFile = TdmsStore.MainFile;
                        eventFile = TdmsStore.EventFile;
                        columns = CollectColumns();
                    }

                    startedAt = now;
                    sampleCount = 0;
                    lastSampleMs = -SamplePeriodMs;
                    recording = true;
                    lastError = "";
                    WriteInfo(false);
                    WriteEventCore("记录开始", "开始数据记录（" +
                        (saveTdms ? "TDMS " + Path.GetFileName(TdmsStore.MainFile) : "") +
                        (saveTdms && saveCsv ? " + " : "") +
                        (saveCsv ? "CSV " + Path.GetFileName(dataFile) : "") + "）");
                    App.Log("数据记录开始 → " + folder +
                        (saveTdms ? "（TDMS: " + TdmsStore.MainFile + "）" : "") +
                        (saveCsv ? "（CSV: " + dataFile + "）" : ""));
                    return true;
                }
                catch (Exception ex)
                {
                    lastError = ex.Message;
                    recording = false;
                    CloseQuiet();
                    App.CrashLog("数据记录启动异常", ex);
                    return false;
                }
            }
        }

        // ------------------------------------------------------------
        // 周期落盘（对应 02_SaveData.vi）：主界面 UI 定时器每拍调用，内部按 SamplePeriodMs 节流
        // ------------------------------------------------------------
        public static void SampleTick()
        {
            lock (Sync)
            {
                if (!recording) return;
                try
                {
                    // TDMS 逐帧缓冲按原 02_SaveData 节流（每拍轮转一类、攒满 1000 帧整批写），
                    // 不受 CSV 采样周期影响（帧缓冲有上限保护，需每拍取走）
                    if (saveTdms) TdmsStore.Tick();

                    DateTime now = DateTime.Now;
                    double el = (now - startedAt).TotalSeconds;
                    long ms = (long)(el * 1000.0);
                    if (!saveCsv || ms - lastSampleMs < SamplePeriodMs) return;
                    lastSampleMs = ms;

                    StringBuilder sb = new StringBuilder();
                    sb.Append(el.ToString("0.000", Inv));
                    sb.Append(',').Append(now.ToString("yyyy-MM-dd HH:mm:ss.fff"));
                    for (int i = 0; i < columns.Count; i++)
                    {
                        sb.Append(',');
                        object v = VarBus.Get(columns[i]);
                        string s = FormatScalar(v);
                        if (s.Length > 0 && (s.IndexOf(',') >= 0 || s.IndexOf('"') >= 0))
                            s = Csv(s);
                        sb.Append(s);
                    }
                    for (int i = 0; i < RawCols.Length; i++) sb.Append(',').Append(RawHex(i));
                    dataW.WriteLine(sb.ToString());
                    sampleCount++;
                    if (sampleCount % 25 == 0) dataW.Flush();   // 约 5s 刷一次盘，避免每拍 IO 抖动
                }
                catch (Exception ex)
                {
                    StopWithError("数据记录写入异常", ex);
                }
            }
        }

        // ------------------------------------------------------------
        // 停止记录并收尾（对应 05_QuitSaveData.vi）
        // ------------------------------------------------------------
        public static void Stop()
        {
            lock (Sync)
            {
                if (!recording) return;
                try
                {
                    recording = false;
                    WriteEventCore("记录停止", "停止数据记录（共 " + sampleCount + " 条）");
                    if (saveTdms) TdmsStore.Stop();   // 原 05_QuitSaveData（C# 补写未满批的余量）
                    CloseQuiet();
                    WriteInfo(true);
                    App.Log("数据记录停止：共 " + sampleCount + " 条 → " + folder);
                }
                catch (Exception ex)
                {
                    lastError = ex.Message;
                    CloseQuiet();
                    App.CrashLog("数据记录收尾异常", ex);
                }
            }
        }

        private static void StopWithError(string title, Exception ex)
        {
            lastError = ex.Message;
            try { recording = false; CloseQuiet(); WriteInfo(true); } catch { }
            App.CrashLog(title, ex);
        }

        // 事件记录（对应 06_SaveEventData.vi）：只有记录进行中才落盘
        public static void AddEvent(string kind, string text)
        {
            lock (Sync)
            {
                if (!recording) return;
                try { WriteEventCore(kind, text); }
                catch (Exception ex) { StopWithError("数据记录事件写入异常", ex); }
            }
        }

        private static void WriteEventCore(string kind, string text)
        {
            if (saveTdms)
                TdmsStore.AddEvent(kind + (string.IsNullOrEmpty(text) ? "" : "：" + text));   // 原 06_SaveEventData
            if (eventW == null) return;
            DateTime now = DateTime.Now;
            double t = (now - startedAt).TotalSeconds;
            eventW.WriteLine(t.ToString("0.000", Inv) + "," + now.ToString("yyyy-MM-dd HH:mm:ss.fff") +
                "," + Csv(kind) + "," + Csv(text == null ? "" : text));
            eventW.Flush();
        }

        private static void CloseQuiet()
        {
            try { if (dataW != null) { dataW.Flush(); dataW.Close(); } } catch { }
            try { if (eventW != null) { eventW.Flush(); eventW.Close(); } } catch { }
            dataW = null; eventW = null;
        }

        // ------------------------------------------------------------
        // 记录信息.txt（对应原工程「文件头信息存储」：试验名称/时间/人员/说明）
        // ------------------------------------------------------------
        private static void WriteInfo(bool finished)
        {
            if (string.IsNullOrEmpty(folder)) return;
            try
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("产品测控软件 数据记录（复刻原工程 TDMS 存储链）");
                sb.AppendLine("记录开始: " + startedAt.ToString("yyyy-MM-dd HH:mm:ss"));
                if (finished)
                {
                    sb.AppendLine("记录结束: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                    sb.AppendLine("记录条数: " + sampleCount + "（采样周期约 " + SamplePeriodMs + " ms）");
                }
                sb.AppendLine("数据文件: " + Path.GetFileName(dataFile));
                sb.AppendLine("事件文件: " + Path.GetFileName(eventFile));
                sb.AppendLine("协议版本: " + CommHub.ProtocolVersion + "（" + CommHub.ProtocolVersionDisplayName() + "）");
                sb.AppendLine("运行模式: " + App.RunModeText);
                sb.AppendLine("操作用户: " + (App.CurrentUser == null ? "未登录" : App.CurrentUser.Name + "（" + App.CurrentUser.Right + "）"));
                string[] info = TestSession.Info;
                string[] fields = { "试验名称", "试验时间", "操作人员", "试验说明" };
                for (int i = 0; i < fields.Length; i++)
                    sb.AppendLine(fields[i] + ": " + (i < info.Length && info[i] != null ? info[i] : ""));
                sb.AppendLine("数值通道(" + columns.Count + "): " + string.Join(",", columns.ToArray()));
                sb.AppendLine("原始帧通道(" + RawCols.Length + "): " + string.Join(",", RawCols));
                File.WriteAllText(Path.Combine(folder, "记录信息.txt"), sb.ToString(), new UTF8Encoding(true));
            }
            catch { }
        }

        // 参与记录的通道 = 记录开始时 VarBus 里已存在的标量数值/布尔量（配置类前缀剔除）
        private static List<string> CollectColumns()
        {
            List<string> list = new List<string>();
            try
            {
                List<VarInfo> snap = VarBus.Snapshot();
                for (int i = 0; i < snap.Count; i++)
                {
                    string n = snap[i].Name;
                    if (!IsDataName(n)) continue;
                    if (!IsScalar(snap[i].Value)) continue;
                    list.Add(n);
                }
            }
            catch { }
            // 10 路曲线参数是原工程「控制器总线数据缓存」组，始终保留列位（即使当前尚未赋值）
            string[] curve = {
                "APU转速(%)","EPU转速(%)","APU排气温度(℃)","EPU排气温度(℃)","滑油压力(kPa)",
                "滑油温度(℃)","燃油压力(kPa)","EPU管路压力(kPa)","左ATS转速(%)","右ATS转速(%)" };
            for (int i = 0; i < curve.Length; i++)
                if (!list.Contains(curve[i])) list.Add(curve[i]);
            return list;
        }

        private static bool IsDataName(string n)
        {
            if (string.IsNullOrEmpty(n)) return false;
            if (n == "时刻(s)" || n == "时间") return false;
            // 配置/界面状态类，不属于试验数据（原工程 TDMS 也不记这些）
            if (n.StartsWith("SYS.") || n.StartsWith("DB.") || n.StartsWith("CSV.") ||
                n.StartsWith("CALIB.") || n.StartsWith("AI.") || n.StartsWith("AO输出.") ||
                n.StartsWith("校准")) return false;
            return true;
        }

        private static bool IsScalar(object v)
        {
            return v is bool || v is double || v is float || v is int || v is long || v is short ||
                   v is byte || v is uint || v is ushort || v is sbyte || v is decimal;
        }

        private static string FormatScalar(object v)
        {
            if (v == null) return "";
            if (v is bool) return ((bool)v) ? "1" : "0";
            try { return Convert.ToDouble(v).ToString("0.######", Inv); }
            catch { return ""; }
        }

        internal static string RawHex(int i)
        {
            try
            {
                if (i == 0) return CommHub.Riu4B.LastRxHex;
                if (i == 1) return CommHub.Riu4B.LastTxHex;
                if (i == 2) return CommHub.Riu4C.LastRxHex;
                return CommHub.Riu4C.LastTxHex;
            }
            catch { return ""; }
        }

        internal static string Csv(string s)
        {
            if (s == null) return "";
            if (s.IndexOf(',') < 0 && s.IndexOf('"') < 0 && s.IndexOf('\n') < 0 && s.IndexOf('\r') < 0) return s;
            return "\"" + s.Replace("\"", "\"\"") + "\"";
        }
    }

    // ============================================================
    // 保存设置界面（数据 → 保存设置…）：
    //   TDMS 默认保存（原工程唯一格式，结构照原上位机「TMDS存储」链），
    //   CSV 为可选预留项；选择持久化到 应用程序\data\保存设置.ini
    // ============================================================
    public sealed class SaveOptionsForm : Form
    {
        private readonly CheckBox tdms = new CheckBox();
        private readonly CheckBox csv = new CheckBox();

        public SaveOptionsForm()
        {
            Text = "保存设置";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            ClientSize = new Size(460, 190);
            Font = Ui.F;

            Label tip = new Label();
            tip.Text = "TDMS 为默认保存格式（与原工程完全一致：APSC与RIU通信数据 + Event数据包）。\r\nCSV 为可选预留格式，供本软件「数据回放」读取。";
            tip.Left = 24; tip.Top = 12; tip.Size = new Size(412, 44);

            tdms.Text = "保存 TDMS 文件（默认，原工程格式）";
            tdms.Left = 24; tdms.Top = 66; tdms.AutoSize = true;
            tdms.Checked = DataRecorder.SaveTdms;

            csv.Text = "同时保存 CSV 文件（可选预留）";
            csv.Left = 24; csv.Top = 94; csv.AutoSize = true;
            csv.Checked = DataRecorder.SaveCsv;

            Button ok = new Button();
            ok.Text = "确定"; ok.Left = 250; ok.Top = 136; ok.Size = new Size(88, 30);
            ok.Click += delegate
            {
                if (!tdms.Checked && !csv.Checked)
                {
                    MessageBox.Show(this, "TDMS 与 CSV 至少需勾选一种保存格式。", "保存设置");
                    return;
                }
                DataRecorder.SaveTdms = tdms.Checked;
                DataRecorder.SaveCsv = csv.Checked;
                DialogResult = DialogResult.OK;
                Close();
            };
            Button cancel = new Button();
            cancel.Text = "取消"; cancel.Left = 348; cancel.Top = 136; cancel.Size = new Size(88, 30);
            cancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };

            Controls.Add(tip);
            Controls.Add(tdms);
            Controls.Add(csv);
            Controls.Add(ok);
            Controls.Add(cancel);
            AcceptButton = ok;
            CancelButton = cancel;
        }
    }

    // ============================================================
    // 回放用数据模型：读取 DataRecorder 写的「数据记录_*.csv」+「事件记录.csv」+「记录信息.txt」
    // ============================================================
    public sealed class RecordEvent
    {
        public double Time;
        public string At = "";
        public string Kind = "";
        public string Text = "";
    }

    public sealed class RecordData
    {
        public string FilePath = "";
        public string Info = "";
        public readonly List<string> Names = new List<string>();   // 通道名（按 CSV 列顺序）
        public readonly List<double> Times = new List<double>();   // 时刻(s)
        public readonly List<double[]> Rows = new List<double[]>();// 每行各通道值（缺省 NaN）
        public readonly List<RecordEvent> Events = new List<RecordEvent>();

        public int SampleCount { get { return Times.Count; } }

        public double Duration
        {
            get
            {
                if (Times.Count == 0) return 0;
                double d = Times[Times.Count - 1];
                return d < 0 ? 0 : d;
            }
        }

        public static RecordData Load(string path, out string err)
        {
            err = "";
            RecordData d = new RecordData();
            try
            {
                if (string.IsNullOrEmpty(path) || !File.Exists(path))
                {
                    err = "文件不存在：" + path;
                    return null;
                }
                d.FilePath = path;
                string[] lines = File.ReadAllLines(path, Encoding.UTF8);
                if (lines.Length < 2)
                {
                    err = "记录文件为空或缺少表头：" + path;
                    return null;
                }
                List<string> header = SplitCsv(lines[0]);
                // 前两列固定是 时刻(s),时间；其余为数据通道
                int startCol = 2;
                if (header.Count < 3)
                {
                    err = "记录文件表头不完整：" + path;
                    return null;
                }
                for (int i = startCol; i < header.Count; i++) d.Names.Add(header[i].Trim());

                for (int li = 1; li < lines.Length; li++)
                {
                    string line = lines[li];
                    if (line == null || line.Trim().Length == 0) continue;
                    List<string> f = SplitCsv(line);
                    if (f.Count < 2) continue;
                    double t;
                    if (!double.TryParse(f[0], NumberStyles.Float, CultureInfo.InvariantCulture, out t))
                    {
                        // 兼容按本地小数点的写法
                        if (!double.TryParse(f[0], out t)) continue;
                    }
                    d.Times.Add(t);
                    double[] row = new double[d.Names.Count];
                    for (int j = 0; j < d.Names.Count; j++)
                    {
                        string s = (j + startCol < f.Count) ? f[j + startCol].Trim() : "";
                        double v;
                        if (s.Length > 0 && double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v))
                            row[j] = v;
                        else if (s.Length > 0 && double.TryParse(s, out v))
                            row[j] = v;
                        else
                            row[j] = double.NaN;
                    }
                    d.Rows.Add(row);
                }

                // 同目录：事件记录.csv
                string dir = Path.GetDirectoryName(path);
                string ef = Path.Combine(dir, "事件记录.csv");
                if (File.Exists(ef))
                {
                    string[] el = File.ReadAllLines(ef, Encoding.UTF8);
                    for (int li = 1; li < el.Length; li++)
                    {
                        if (el[li].Trim().Length == 0) continue;
                        List<string> f = SplitCsv(el[li]);
                        if (f.Count < 3) continue;
                        RecordEvent ev = new RecordEvent();
                        double t;
                        if (!double.TryParse(f[0], NumberStyles.Float, CultureInfo.InvariantCulture, out t)) t = 0;
                        ev.Time = t;
                        ev.At = f.Count > 1 ? f[1] : "";
                        ev.Kind = f.Count > 2 ? f[2] : "";
                        ev.Text = f.Count > 3 ? f[3] : "";
                        d.Events.Add(ev);
                    }
                }
                string inf = Path.Combine(dir, "记录信息.txt");
                if (File.Exists(inf))
                {
                    try { d.Info = File.ReadAllText(inf, Encoding.UTF8); } catch { }
                }
                return d;
            }
            catch (Exception ex)
            {
                err = ex.Message;
                return null;
            }
        }

        // 按时刻找最近的采样下标（回放游标用）
        public int IndexAt(double t)
        {
            int n = Times.Count;
            if (n == 0) return -1;
            // 时刻单调递增：二分查找
            int lo = 0, hi = n - 1;
            while (lo < hi)
            {
                int mid = (lo + hi) / 2;
                if (Times[mid] < t) lo = mid + 1; else hi = mid;
            }
            if (lo > 0 && Math.Abs(Times[lo - 1] - t) <= Math.Abs(Times[lo] - t)) return lo - 1;
            return lo;
        }

        // 单个通道的取值范围（忽略 NaN）
        public bool RangeOf(int col, out double min, out double max)
        {
            min = double.MaxValue; max = double.MinValue;
            for (int i = 0; i < Rows.Count; i++)
            {
                double v = Rows[i][col];
                if (double.IsNaN(v)) continue;
                if (v < min) min = v;
                if (v > max) max = v;
            }
            return max >= min && !double.IsInfinity(min) && !double.IsInfinity(max);
        }
    	
        // 简单 CSV 解析：支持双引号包裹与 "" 转义
        internal static List<string> SplitCsv(string line)
        {
            List<string> list = new List<string>();
            if (line == null) { list.Add(""); return list; }
            StringBuilder sb = new StringBuilder();
            bool quoted = false;
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (quoted)
                {
                    if (c == '"')
                    {
                        if (i + 1 < line.Length && line[i + 1] == '"') { sb.Append('"'); i++; }
                        else quoted = false;
                    }
                    else sb.Append(c);
                }
                else
                {
                    if (c == '"') quoted = true;
                    else if (c == ',') { list.Add(sb.ToString()); sb.Length = 0; }
                    else sb.Append(c);
                }
            }
            list.Add(sb.ToString());
            return list;
        }
    }
}
