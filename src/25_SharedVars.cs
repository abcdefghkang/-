using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;

namespace ProductCtrl
{
    // ============================================================
    // 共享变量通道（对应原工程 上位机程序\共享变量.lvlib 的 15 个变量
    // 与 下位机程序\共享变量库.lvlib 的 1 个变量）
    //
    // 变量表按 .lvlib 原文录入：名称、PSP 地址、数据类型都由 typeDesc 解码得到
    // （.lvlib 的 Bin 编码为 4 字符 / 3 字节、字符值 = ASCII-33）。
    //
    // 两种通道：
    //   PSP  —— 反射加载 NationalInstruments.NetworkVariable.dll，
    //           与 LabVIEW / PXI 实时端共用 NI 变量引擎（真正的共享变量）；
    //   Local—— 进程内通道，不依赖任何 NI 组件（数据模拟 / 单机交付用）。
    // 该 DLL 不在本机时自动回退 Local，并在状态栏与 --svtest 里注明。
    // ============================================================

    public enum SvType { Bool, Double, String, StringArray, Cluster, UInt8 }

    public sealed class SvDef
    {
        public string Name;      // 变量名（.lvlib 条目名，含 [产品]/[RIU]/[设备] 前缀）
        public string Lib;       // 所属库
        public string Url;       // PSP 地址 \\主机\进程\变量
        public SvType Type;
        public string Unit;
        public string Note;

        public SvDef(string name, string lib, string url, SvType type, string unit, string note)
        {
            Name = name; Lib = lib; Url = url; Type = type; Unit = unit; Note = note;
        }
    }

    public interface ISvTransport
    {
        string Name { get; }
        bool Connected { get; }
        string LastError { get; }
        bool Open(out string error);
        void Close();
        object Read(SvDef def);
        void Write(SvDef def, object value);
    }

    public static class SharedVars
    {
        public const string LibUpper = "上位机程序/共享变量.lvlib";
        public const string LibLower = "下位机程序/共享变量库.lvlib";

        // 上位机 15 个 + 下位机 1 个，顺序与原 .lvlib 一致
        public static readonly List<SvDef> Defs = new List<SvDef>(
            new SvDef[] {
                new SvDef("[APSC]APU转速1",  LibUpper, @"\\sbck-PC\共享变量\[APSC]APU转速1", SvType.Double, "", "产品通道A转速1"),
                new SvDef("[APSC]APU转速2",  LibUpper, @"\\sbck-PC\共享变量\[APSC]APU转速2", SvType.Double, "", "产品通道A转速2"),
                new SvDef("[APSC]TPM转速1",  LibUpper, @"\\sbck-PC\共享变量\[APSC]TPM转速1", SvType.Double, "", "产品通道B转速1"),
                new SvDef("[APSC]TPM转速2",  LibUpper, @"\\sbck-PC\共享变量\[APSC]TPM转速2", SvType.Double, "", "产品通道B转速2"),
                new SvDef("[APSC]启动右ATS", LibUpper, @"\\sbck-PC\共享变量\[APSC]启动右ATS", SvType.Bool, "", "右ATS起动命令"),
                new SvDef("[APSC]启动左ATS", LibUpper, @"\\sbck-PC\共享变量\[APSC]启动左ATS", SvType.Bool, "", "左ATS起动命令"),
                new SvDef("[APSC]右ATS转速", LibUpper, @"\\sbck-PC\共享变量\[APSC]右ATS转速", SvType.Double, "", "右ATS转速"),
                new SvDef("[APSC]左ATS转速", LibUpper, @"\\sbck-PC\共享变量\[APSC]左ATS转速", SvType.Double, "", "左ATS转速"),
                new SvDef("[RIU]打开右ATS",  LibUpper, @"\\sbck-PC\共享变量\[RIU]打开右ATS", SvType.Bool, "", "RIU 右ATS引气关断阀"),
                new SvDef("[RIU]打开左ATS",  LibUpper, @"\\sbck-PC\共享变量\[RIU]打开左ATS", SvType.Bool, "", "RIU 左ATS引气关断阀"),
                new SvDef("[设备]开始试验",  LibUpper, @"\\sbck-PC\共享变量\开始试验", SvType.Bool, "", "试验启动标志"),
                new SvDef("[设备]试验信息",  LibUpper, @"\\sbck-PC\共享变量\试验信息", SvType.Cluster, "", "簇{字符串, 字符串数组}"),
                new SvDef("产品测控状态",     LibUpper, @"\\cpck-PC\共享变量\产品测控状态", SvType.Bool, "", "未绑定 PSP（UseBinding=False）"),
                new SvDef("控制器版本",       LibUpper, "", SvType.UInt8, "", "未绑定 PSP（UseBinding=False）"),
                new SvDef("引气流量",         LibUpper, @"\\sbck-PC\共享变量\引气流量", SvType.Double, "kg/h", "引气流量"),
                new SvDef("是否校准?",        LibLower, "", SvType.Bool, "", "下位机遗留库")
            });

        // 为空则沿用 .lvlib 里的主机名；填 IP/机器名可整体改写 PSP 主机
        public static string Host = "";
        public static string LastError = "";

        private static ISvTransport transport;
        private static Timer mirror;
        private static readonly object Sync = new object();

        public static ISvTransport Transport { get { return transport; } }
        public static string TransportName
        {
            get { return transport == null ? "未初始化" : transport.Name; }
        }
        public static bool Connected
        {
            get { return transport != null && transport.Connected; }
        }

        // 建立通道：tryPsp=true 时优先 PSP，失败自动回退进程内通道
        public static bool Init(bool tryPsp)
        {
            lock (Sync)
            {
                if (transport != null) return transport.Connected;
                LastError = "";
                if (tryPsp)
                {
                    PspTransport p = new PspTransport();
                    string err;
                    if (p.Open(out err))
                    {
                        transport = p;
                        App.Log("共享变量通道: PSP（" + PspTransport.ApiInfo() + "）");
                        return true;
                    }
                    LastError = err;
                    App.Log("共享变量 PSP 通道不可用，回退进程内通道: " + err);
                }
                transport = new LocalTransport();
                string e2;
                transport.Open(out e2);
                App.Log("共享变量通道: 进程内（" + Defs.Count + " 个变量）");
                return true;
            }
        }

        public static void Close()
        {
            lock (Sync)
            {
                StopMirror();
                if (transport != null) { transport.Close(); transport = null; }
            }
        }

        public static SvDef Find(string name)
        {
            for (int i = 0; i < Defs.Count; i++)
                if (Defs[i].Name == name) return Defs[i];
            return null;
        }

        public static string UrlOf(string name)
        {
            SvDef d = Find(name);
            if (d == null) return "";
            return ApplyHost(d.Url);
        }

        // 主机名改写：Host 非空时把 \\原主机\... 换成 \\Host\...
        internal static string ApplyHost(string url)
        {
            if (string.IsNullOrEmpty(url) || string.IsNullOrEmpty(Host)) return url;
            int i = url.IndexOf(@"\\");
            if (i != 0) return url;
            int j = url.IndexOf('\\', 2);
            if (j < 0) return url;
            return @"\\" + Host + url.Substring(j);
        }

        public static object Read(string name)
        {
            SvDef d = Find(name);
            if (d == null) return VarBus.Get(name);
            if (transport == null || !transport.Connected)
            {
                object v = VarBus.Get(name);
                if (v != null) return v;
                return DefaultOf(d.Type);
            }
            try { return transport.Read(d); }
            catch (Exception ex) { LastError = name + ": " + ex.Message; return VarBus.Get(name); }
        }

        public static void Write(string name, object value)
        {
            SvDef d = Find(name);
            if (d != null && transport != null && transport.Connected)
            {
                try { transport.Write(d, value); }
                catch (Exception ex) { LastError = name + ": " + ex.Message; }
            }
            VarBus.Set(name, value, d == null ? null : d.Unit, "共享变量");
        }

        // 类型默认值
        internal static object DefaultOf(SvType t)
        {
            switch (t)
            {
                case SvType.Bool: return false;
                case SvType.Double: return 0.0;
                case SvType.UInt8: return (byte)0;
                case SvType.StringArray: return new string[0];
                case SvType.Cluster: return "";
                default: return "";
            }
        }

        // 把共享变量值同步进全局变量总线（PSP 通道下由轮询线程驱动）
        public static void MirrorOnce()
        {
            if (transport == null || !transport.Connected) return;
            for (int i = 0; i < Defs.Count; i++)
            {
                SvDef d = Defs[i];
                if (d.Type == SvType.Cluster) continue;   // 簇需类型定义，暂不同步
                try
                {
                    object v = transport.Read(d);
                    if (v != null) VarBus.Set(d.Name, v, d.Unit, "共享变量");
                }
                catch (Exception ex) { LastError = d.Name + ": " + ex.Message; }
            }
        }

        public static void StartMirror(int intervalMs)
        {
            if (transport == null || !transport.Connected) return;
            StopMirror();
            mirror = new Timer(delegate { try { MirrorOnce(); } catch { } }, null, 200, intervalMs);
        }

        public static void StopMirror()
        {
            if (mirror != null) { try { mirror.Dispose(); } catch { } mirror = null; }
        }

        public static string StatusText()
        {
            if (transport == null) return "共享变量: 未初始化";
            if (!transport.Connected) return "共享变量: " + transport.Name + "（未连接 " + LastError + "）";
            return "共享变量: " + transport.Name + " " + Defs.Count + " 个";
        }

        // 读写自检：报告通道、变量表与一次读回
        public static string SelfTest()
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            if (transport == null) Init(false);
            sb.AppendLine("通道: " + TransportName + "  连接: " + (Connected ? "是" : "否"));
            if (LastError.Length > 0) sb.AppendLine("最近错误: " + LastError);
            sb.AppendLine("API: " + PspTransport.ApiInfo());
            if (!string.IsNullOrEmpty(Host)) sb.AppendLine("主机改写: " + Host);
            sb.AppendLine();
            sb.AppendLine("序号  变量名                类型        地址                                            读回值");
            for (int i = 0; i < Defs.Count; i++)
            {
                SvDef d = Defs[i];
                string val = "";
                try { val = Fmt(Read(d.Name)); }
                catch (Exception ex) { val = "读取失败: " + ex.Message; }
                sb.AppendLine(string.Format("{0,-4}  {1,-18}  {2,-9}  {3,-46}  {4}",
                    i + 1, d.Name, TypeName(d.Type), UrlOf(d.Name).Length == 0 ? "（无绑定）" : UrlOf(d.Name), val));
            }
            return sb.ToString();
        }

        public static string TypeName(SvType t)
        {
            switch (t)
            {
                case SvType.Bool: return "Boolean";
                case SvType.Double: return "Double";
                case SvType.String: return "String";
                case SvType.StringArray: return "String[]";
                case SvType.UInt8: return "UInt8";
                default: return "Cluster";
            }
        }

        public static string Fmt(object v)
        {
            if (v == null) return "";
            string[] a = v as string[];
            if (a != null) return "[" + string.Join(", ", a) + "]";
            if (v is bool) return ((bool)v) ? "真" : "假";
            if (v is double) return ((double)v).ToString("F3");
            return Convert.ToString(v);
        }
    }

    // ---------------- 通道一：进程内（无外部依赖） ----------------
    public sealed class LocalTransport : ISvTransport
    {
        private readonly Dictionary<string, object> values = new Dictionary<string, object>();
        private bool open;
        public string Name { get { return "进程内"; } }
        public bool Connected { get { return open; } }
        public string LastError { get { return ""; } }

        public bool Open(out string error)
        {
            error = ""; open = true;
            for (int i = 0; i < SharedVars.Defs.Count; i++)
            {
                SvDef d = SharedVars.Defs[i];
                values[d.Name] = SharedVars.DefaultOf(d.Type);
            }
            return true;
        }

        public void Close() { open = false; values.Clear(); }

        public object Read(SvDef def)
        {
            object v;
            if (values.TryGetValue(def.Name, out v)) return v;
            return SharedVars.DefaultOf(def.Type);
        }

        public void Write(SvDef def, object value)
        {
            values[def.Name] = ConvertTo(def.Type, value);
        }

        internal static object ConvertTo(SvType t, object v)
        {
            if (v == null) return SharedVars.DefaultOf(t);
            try
            {
                switch (t)
                {
                    case SvType.Bool:
                        if (v is bool) return v;
                        bool b; if (bool.TryParse(Convert.ToString(v), out b)) return b;
                        return Convert.ToDouble(v) != 0;
                    case SvType.Double: return Convert.ToDouble(v);
                    case SvType.UInt8: return Convert.ToByte(v);
                    case SvType.StringArray:
                        string[] a = v as string[];
                        if (a != null) return a;
                        return new string[] { Convert.ToString(v) };
                    default: return Convert.ToString(v);
                }
            }
            catch { return SharedVars.DefaultOf(t); }
        }
    }

    // ---------------- 通道二：NI 共享变量引擎（PSP） ----------------
    public sealed class PspTransport : ISvTransport
    {
        private Assembly api;
        private readonly Dictionary<string, object> readers = new Dictionary<string, object>();
        private readonly Dictionary<string, object> writers = new Dictionary<string, object>();
        private string lastError = "";
        private bool open;

        public string Name { get { return "PSP"; } }
        public bool Connected
        {
            get
            {
                if (!open) return false;
                foreach (KeyValuePair<string, object> kv in readers) if (!IsConnected(kv.Value)) return false;
                return readers.Count > 0;
            }
        }
        public string LastError { get { return lastError; } }

        public static string ApiInfo()
        {
            Assembly a = LoadApi();
            if (a == null) return "未安装 NationalInstruments.NetworkVariable.dll";
            try { return a.GetName().Name + " " + a.GetName().Version; }
            catch { return a.GetName().Name; }
        }

        // 依次尝试 GAC（Assembly.Load）与常见安装目录
        private static Assembly LoadApi()
        {
            string[] simple = new string[] { "NationalInstruments.NetworkVariable" };
            for (int i = 0; i < simple.Length; i++)
            {
                try { return Assembly.Load(simple[i]); }
                catch { }
            }
            string[] files = new string[] {
                System.IO.Path.Combine(App.ExeDir, "NationalInstruments.NetworkVariable.dll"),
                @"C:\Program Files (x86)\National Instruments\MeasurementStudioVS2010\DotNET\Assemblies\Current\NationalInstruments.NetworkVariable.dll",
                @"C:\Program Files\National Instruments\MeasurementStudioVS2010\DotNET\Assemblies\Current\NationalInstruments.NetworkVariable.dll",
                @"C:\Program Files (x86)\National Instruments\Shared\Network Variable\NationalInstruments.NetworkVariable.dll"
            };
            for (int i = 0; i < files.Length; i++)
            {
                try { if (System.IO.File.Exists(files[i])) return Assembly.LoadFrom(files[i]); }
                catch { }
            }
            return null;
        }

        public bool Open(out string error)
        {
            error = ""; open = false;
            api = LoadApi();
            if (api == null)
            {
                error = "缺少 NationalInstruments.NetworkVariable.dll（需安装 NI Measurement Studio / Network Variable .NET API）";
                return false;
            }
            Type baseReader = api.GetType("NationalInstruments.NetworkVariable.NetworkVariableReader`1", false);
            Type baseWriter = api.GetType("NationalInstruments.NetworkVariable.NetworkVariableWriter`1", false);
            if (baseReader == null || baseWriter == null)
            {
                error = "程序集内未找到 NetworkVariableReader/Writer 泛型类";
                return false;
            }
            int okCount = 0, failCount = 0;
            for (int i = 0; i < SharedVars.Defs.Count; i++)
            {
                SvDef d = SharedVars.Defs[i];
                string url = SharedVars.ApplyHost(d.Url);
                if (url.Length == 0) continue;                  // 未绑定 PSP 的变量只在本地
                if (d.Type == SvType.Cluster) continue;         // 簇需类型定义，暂不接
                try
                {
                    Type t = ClrType(d.Type);
                    object r = Activator.CreateInstance(baseReader.MakeGenericType(t), new object[] { url });
                    if (!Connect(r)) throw new Exception("Connect 失败");
                    readers[d.Name] = r;
                    object w = Activator.CreateInstance(baseWriter.MakeGenericType(t), new object[] { url });
                    if (Connect(w)) writers[d.Name] = w;
                    okCount++;
                }
                catch (Exception ex)
                {
                    failCount++;
                    lastError = d.Name + ": " + ex.Message;
                }
            }
            open = okCount > 0;
            if (!open) error = "全部变量连接失败" + (lastError.Length > 0 ? "（" + lastError + "）" : "");
            else if (failCount > 0) error = failCount + " 个变量连接失败，最后错误 " + lastError;
            return open;
        }

        public void Close()
        {
            open = false;
            foreach (KeyValuePair<string, object> kv in readers) TryInvoke(kv.Value, "Disconnect", new object[0]);
            foreach (KeyValuePair<string, object> kv in writers) TryInvoke(kv.Value, "Disconnect", new object[0]);
            readers.Clear(); writers.Clear();
        }

        public object Read(SvDef def)
        {
            object r;
            if (!readers.TryGetValue(def.Name, out r)) return SharedVars.DefaultOf(def.Type);
            object v = GetProperty(r, "Value");
            return v == null ? SharedVars.DefaultOf(def.Type) : v;
        }

        public void Write(SvDef def, object value)
        {
            object w;
            if (!writers.TryGetValue(def.Name, out w)) return;
            object typed = LocalTransport.ConvertTo(def.Type, value);
            // 不同版本 API 的写法：Write(值) 或 Value 属性赋值
            if (TryInvoke(w, "Write", new object[] { typed })) return;
            SetProperty(w, "Value", typed);
        }

        private static Type ClrType(SvType t)
        {
            switch (t)
            {
                case SvType.Bool: return typeof(bool);
                case SvType.UInt8: return typeof(byte);
                case SvType.String: return typeof(string);
                case SvType.StringArray: return typeof(string[]);
                default: return typeof(double);
            }
        }

        private static bool Connect(object o)
        {
            MethodInfo m = o.GetType().GetMethod("Connect", new Type[0]);
            if (m == null) return IsConnected(o);
            m.Invoke(o, null);
            return true;
        }

        private static bool IsConnected(object o)
        {
            object v = GetProperty(o, "IsConnected");
            if (v == null) v = GetProperty(o, "Connected");
            return v is bool && (bool)v;
        }

        private static object GetProperty(object o, string name)
        {
            try
            {
                PropertyInfo p = o.GetType().GetProperty(name);
                return p == null ? null : p.GetValue(o, null);
            }
            catch { return null; }
        }

        private static void SetProperty(object o, string name, object value)
        {
            try
            {
                PropertyInfo p = o.GetType().GetProperty(name);
                if (p != null && p.CanWrite) p.SetValue(o, value, null);
            }
            catch { }
        }

        private static bool TryInvoke(object o, string name, object[] args)
        {
            try
            {
                MethodInfo m = o.GetType().GetMethod(name, TypeArray(args));
                if (m == null) return false;
                m.Invoke(o, args);
                return true;
            }
            catch { return false; }
        }

        private static Type[] TypeArray(object[] args)
        {
            Type[] t = new Type[args.Length];
            for (int i = 0; i < args.Length; i++) t[i] = args[i] == null ? typeof(object) : args[i].GetType();
            return t;
        }
    }
}
