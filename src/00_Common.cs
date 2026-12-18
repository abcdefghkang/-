using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Text;

namespace ProductCtrl
{
    // 信号定义：对应 AI/DI/AO/DO Config.csv 一行
    public sealed class SignalDef
    {
        public string Index;
        public string SignalId;
        public string Name;
        public string Unit;
        public string Board;
        public string Channel;
        public double AiMax;
        public double AiMin;
        public double SensorMax;
        public double SensorMin;
        public double CalK;
        public double CalB;
        public double Gk;
        public double Gb;
        public double Kk;
        public double Bb;
        public double FullScale;
        public string ParamName;
        public string Formula;
        public bool Visible;
        public bool Save;

        public override string ToString() { return Name; }
    }

    public sealed class UserInfo
    {
        public int Id;
        public string Name;
        public string Password;
        public string Right;
        public string Created;
    }

    // 全局变量槽：值 + 版本号 + 元信息（单位/来源/类型）。模块靠版本号变化检测，替代队列。
    public sealed class VarSlot
    {
        public object Value;
        public long Version;
        public DateTime Time;
        public string Unit = "";
        public string Source = "";
        public string Kind = "";
    }

    // 全局变量快照（供监视窗口展示，避免持锁读活动对象）
    public sealed class VarInfo
    {
        public string Name;
        public object Value;
        public long Version;
        public DateTime Time;
        public string Unit;
        public string Source;
        public string Kind;
    }

    public static class VarBus
    {
        private static readonly Dictionary<string, VarSlot> Slots = new Dictionary<string, VarSlot>();
        private static readonly object LockObj = new object();
        private static long _totalVersion = 0;

        // 全局版本号：任意全局量变化即自增，供整窗体刷新检测
        public static long TotalVersion { get { lock (LockObj) return _totalVersion; } }

        public static long Set(string name, object value)
        {
            return SetCore(name, value, null, null);
        }

        // 带单位/来源的写入：界面与监视窗口据此显示量纲与出处
        public static long Set(string name, object value, string unit, string source)
        {
            return SetCore(name, value, unit, source);
        }

        private static long SetCore(string name, object value, string unit, string source)
        {
            lock (LockObj)
            {
                VarSlot s;
                if (!Slots.TryGetValue(name, out s))
                {
                    s = new VarSlot();
                    Slots[name] = s;
                }
                s.Value = value;
                s.Version++;
                s.Time = DateTime.Now;
                s.Kind = value == null ? "" : value.GetType().Name;
                if (unit != null) s.Unit = unit;
                if (source != null) s.Source = source;
                _totalVersion++;
                return s.Version;
            }
        }

        // 取变量单位（界面数值框补后缀、监视窗口展示用）
        public static string UnitOf(string name)
        {
            lock (LockObj)
            {
                VarSlot s;
                if (!Slots.TryGetValue(name, out s)) return "";
                return s.Unit == null ? "" : s.Unit;
            }
        }

        // 全部变量的快照（按名称排序），供监视窗口使用
        public static List<VarInfo> Snapshot()
        {
            lock (LockObj)
            {
                List<VarInfo> list = new List<VarInfo>(Slots.Count);
                foreach (KeyValuePair<string, VarSlot> kv in Slots)
                {
                    VarInfo i = new VarInfo();
                    i.Name = kv.Key;
                    i.Value = kv.Value.Value;
                    i.Version = kv.Value.Version;
                    i.Time = kv.Value.Time;
                    i.Unit = kv.Value.Unit;
                    i.Source = kv.Value.Source;
                    i.Kind = kv.Value.Kind;
                    list.Add(i);
                }
                list.Sort(delegate(VarInfo a, VarInfo b) { return string.CompareOrdinal(a.Name, b.Name); });
                return list;
            }
        }

        // 安全取值助手（供界面绑定）
        public static bool TryGet(string name, out string value)
        {
            object v = Get(name);
            value = v == null ? "" : Convert.ToString(v);
            return v != null;
        }
        public static bool TryGetDouble(string name, out double value)
        {
            object v = Get(name);
            if (v == null) { value = 0; return false; }
            try { value = Convert.ToDouble(v); return true; }
            catch { value = 0; return false; }
        }
        public static bool TryGetBool(string name, out bool value)
        {
            object v = Get(name);
            if (v is bool) { value = (bool)v; return true; }
            if (v == null) { value = false; return false; }
            bool r; if (bool.TryParse(Convert.ToString(v), out r)) { value = r; return true; }
            double d; if (double.TryParse(Convert.ToString(v), out d)) { value = d != 0; return true; }
            value = false; return false;
        }

        public static object Get(string name)
        {
            lock (LockObj)
            {
                VarSlot s;
                if (Slots.TryGetValue(name, out s)) return s.Value;
                return null;
            }
        }

        public static T Get<T>(string name, T defaultValue)
        {
            object v = Get(name);
            if (v == null) return defaultValue;
            if (v is T) return (T)v;
            try { return (T)Convert.ChangeType(v, typeof(T)); }
            catch { return defaultValue; }
        }

        public static long Version(string name)
        {
            lock (LockObj)
            {
                VarSlot s;
                if (Slots.TryGetValue(name, out s)) return s.Version;
                return 0;
            }
        }

        // 值改变检测：返回 true 表示自 lastVersion 之后有新值
        public static bool Changed(string name, long lastVersion)
        {
            return Version(name) > lastVersion;
        }

        public static string[] Names
        {
            get
            {
                lock (LockObj)
                {
                    string[] a = new string[Slots.Count];
                    Slots.Keys.CopyTo(a, 0);
                    Array.Sort(a);
                    return a;
                }
            }
        }

        public static int Count
        {
            get { lock (LockObj) { return Slots.Count; } }
        }

        public static void Clear()
        {
            lock (LockObj) { Slots.Clear(); }
        }

        // 清除采集类数据（切到实时采集时调用，避免残留上一次模拟模式填充的假数据）。
        // 只清来源于 RIU 报文/429 总线/PXI/电源/光盾/仿真引擎的槽，保留用户/权限/模式/人工设定值。
        public static void ClearAcquired()
        {
            lock (LockObj)
            {
                System.Collections.Generic.List<string> toDel = new System.Collections.Generic.List<string>();
                foreach (System.Collections.Generic.KeyValuePair<string, VarSlot> kv in Slots)
                {
                    string src = kv.Value.Source == null ? "" : kv.Value.Source;
                    string n = kv.Key;
                    if (src.StartsWith("RIU") || src.StartsWith("429:") || src == "TDK电源" ||
                        src == "PXI" || src == "仿真引擎" || src == "SimEngine" ||
                        n.StartsWith("PXI.") || n.StartsWith("429_") || n.StartsWith("光盾.寄存器") ||
                        n == "状态文本" || n == "故障文本" || n == "系统故障码缓存")
                        toDel.Add(n);
                }
                for (int i = 0; i < toDel.Count; i++)
                {
                    VarSlot s;
                    if (!Slots.TryGetValue(toDel[i], out s)) continue;
                    // 按原类型置 0：数值框显示 0.00、布尔灯灭、文本框清空
                    if (s.Kind == "Boolean") s.Value = false;
                    else if (s.Kind == "Double") s.Value = 0.0;
                    else if (s.Kind == "Int32" || s.Kind == "UInt16" || s.Kind == "Byte") s.Value = 0;
                    else s.Value = "";
                    s.Version++;
                }
                _totalVersion++;
            }
        }
    }

    // 全局配置：启动时一次读全，之后所有模块从此处取，不再回查文件/数据库
    public static class App
    {
        public static string CfgRoot = "";
        public static string MdbPath = "";
        // 429 协议库：工程源码根目录下「协议库\TestData.mdb」是给用户直接用 Access 修改的唯一主副本，
        // 含 429协议信号表/429信号位定义表，程序每次初始化时读取。发布版回退 exe 旁副本。
        public static string ProtocolMdbPath = "";
        // 资源配置库（产品测控数据库.accdb）：原工程串口/校准/板卡/传感器/控件配置来源
        public static string AccdbPath = "";
        public static string IniPath = "";
        public static string ExeDir = "";
        public static bool Initialized = false;
        public static string InitLog = "";
        public static UserInfo CurrentUser = null;

        // 运行模式：Simulate=数据模拟（无硬件也能全界面运行）/ Realtime=实时采集（接 CHR429 板卡）
        // 默认实时采集：登录时可选「数据模拟」覆盖；无硬件时各通道会明确降级并在通讯界面报错
        public static bool SimulateMode = false;
        public static string RunModeText { get { return SimulateMode ? "数据模拟" : "实时采集"; } }
        // 分版 exe：协议在编译期锁定（PROTO_2019 / PROTO_2034）；空 = 普通版（老软件完整复制，保留协议选择）
        public static string LockedProto
        {
            get
            {
#if PROTO_2019
                return "2019";
#elif PROTO_2034
                return "2034";
#else
                return "";
#endif
            }
        }
        // 2019 / 2034 新协议已拆成两个独立 exe；普通版（老软件完整复制）不再兼容新协议与新界面：
        // 只保留老工程 7 个控制器协议版本，协议版本选择里不再出现新协议卡片，界面也不提供 2019/2034。
        public static bool NewProtoEnabled { get { return LockedProto.Length > 0; } }
        // 是否允许产生模拟数据：仅数据模拟模式允许。实时模式下链路连不上时值保持 0，不用假数据冒充实时采集。
        public static bool AllowSimData { get { return SimulateMode; } }
        public static string UserTableSource = "";

        public static Dictionary<string, string> Ini = new Dictionary<string, string>();
        public static Dictionary<string, DataTable> Tables = new Dictionary<string, DataTable>();
        public static Dictionary<string, List<SignalDef>> Signals = new Dictionary<string, List<SignalDef>>();

        public static string IniGet(string section, string key)
        {
            string v;
            if (Ini.TryGetValue(section + "." + key, out v)) return v;
            return "";
        }

        public static DataTable Table(string name)
        {
            DataTable t;
            if (Tables.TryGetValue(name, out t)) return t;
            return null;
        }

        public static List<SignalDef> SignalList(string kind)
        {
            List<SignalDef> l;
            if (Signals.TryGetValue(kind, out l)) return l;
            return new List<SignalDef>();
        }

        // ---- 运行日志落盘：对应原工程 通用模块\01_系统支持\Write log.vi ----
        // 原 VI 常量：目录「应用程序」、文件名「试验日志」、后缀 .log、时间格式 %H:%M:%S%1u；
        // 写失败走 Clear Errors 吞掉，不阻塞主流程。
        private static readonly object logLock = new object();
        private static bool logBroken = false;

        public static string LogFilePath()
        {
            string dir = Path.Combine(string.IsNullOrEmpty(ExeDir) ? "." : ExeDir, "应用程序");
            return Path.Combine(dir, "试验日志.log");
        }

        public static void Log(string s)
        {
            DateTime now = DateTime.Now;
            InitLog += "[" + now.ToString("HH:mm:ss") + "] " + s + "\r\n";
            lock (logLock)
            {
                if (logBroken) return;
                try
                {
                    string f = LogFilePath();
                    string dir = Path.GetDirectoryName(f);
                    if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                    // %H:%M:%S%1u → 时分秒 + 十分之一秒
                    string line = now.ToString("HH:mm:ss") + "." + (now.Millisecond / 100) + " " + s + "\r\n";
                    File.AppendAllText(f, line, Encoding.Default);
                }
                catch
                {
                    logBroken = true;
                }
            }
        }

        // 未处理异常独立落盘（试验日志写失败时仍可留痕），便于现场定位通讯异常
        public static void CrashLog(string title, Exception ex)
        {
            try
            {
                string dir = Path.Combine(string.IsNullOrEmpty(ExeDir) ? "." : ExeDir, "应用程序");
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                string f = Path.Combine(dir, "异常日志.log");
                string line = "==== " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + " " + title + " ====\r\n" +
                              (ex == null ? "" : ex.ToString()) + "\r\n";
                File.AppendAllText(f, line, Encoding.UTF8);
                Log(title + "：" + (ex == null ? "" : ex.Message));
            }
            catch { }
        }
    }

    public static class PathUtil
    {
        // 从 exe 目录向上找配置根目录：含 TestData.mdb 的文件夹
        public static string FindCfgRoot(string exeDir)
        {
            List<string> candidates = new List<string>();
            string env = Environment.GetEnvironmentVariable("APSC_CFG_ROOT");
            if (!string.IsNullOrEmpty(env)) candidates.Add(env);
            candidates.Add(exeDir);
            candidates.Add(Path.Combine(exeDir, "协议库"));     // 发布版/共享布局：唯一 Access 库在 协议库\TestData.mdb
            candidates.Add(Path.Combine(exeDir, "资源配置"));
            // 2026-12-18 路径迁移：原工程在 <项目总根>\原有工程\临时台产品侧\新建文件夹\产品测控软件 - 副本
            candidates.Add(Path.Combine(exeDir, "..", "..", "..", "原有工程", "临时台产品侧", "新建文件夹", "产品测控软件 - 副本", "上位机程序", "协议控制", "资源配置"));
            candidates.Add(@"D:\资源配置");

            foreach (string c in candidates)
            {
                try
                {
                    string full = Path.GetFullPath(c);
                    if (File.Exists(Path.Combine(full, "TestData.mdb"))) return full;
                }
                catch { }
            }
            return "";
        }

        // 找信号 CSV：优先 INI 指定路径，否则从配置根向上搜
        public static string FindCsv(string iniPath, string fileName, string cfgRoot)
        {
            if (!string.IsNullOrEmpty(iniPath) && File.Exists(iniPath)) return iniPath;
            DirectoryInfo dir = new DirectoryInfo(cfgRoot);
            for (int i = 0; i < 8 && dir != null; i++)
            {
                string p = Path.Combine(dir.FullName, "资源配置", fileName);
                if (File.Exists(p)) return p;
                p = Path.Combine(dir.FullName, fileName);
                if (File.Exists(p)) return p;
                p = Path.Combine(dir.FullName, "下位机程序", "资源配置", fileName);
                if (File.Exists(p)) return p;
                dir = dir.Parent;
            }
            return "";
        }
    }

    public static class CsvUtil
    {
        public static string[] SplitLine(string line)
        {
            return line.Split(',');
        }

        public static double D(string[] a, int idx)
        {
            if (idx < 0 || idx >= a.Length) return 0;
            double v;
            if (double.TryParse(a[idx], NumberStyles.Any, CultureInfo.InvariantCulture, out v)) return v;
            return 0;
        }

        public static string S(string[] a, int idx)
        {
            if (idx < 0 || idx >= a.Length) return "";
            return a[idx].Trim().Trim('"');
        }
    }
}
