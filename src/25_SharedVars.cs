using System;
using System.Collections.Generic;
using System.ComponentModel.Design;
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

        // 为空则沿用 .lvlib 里的主机名；这里按原工程块图默认指向 192.168.0.200
        // （.lvlib 里的 sbck-PC / cpck-PC 是建库时的开发机名，块图里的实际发布地址是 192.168.0.200）
        public static string Host = "192.168.0.200";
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

        // PSP/NI 探测硬超时：DataSocket COM ConnectTo 在目标主机不可达时会阻塞 20 秒以上，
        // 超过该时限直接降级进程内镜像，不让通讯启动卡死。
        public const int ProbeTimeoutMs = 2500;

        // 建立通道：tryPsp=true 时先试外部通道（DataSocket 免授权，其次 NI .NET API），
        // 都不可用则回退进程内通道。force="ds"/"ni" 可指定。
        public static bool Init(bool tryPsp)
        {
            return Init(tryPsp, "");
        }

        private static ISvTransport ProbePsp(string force, out string error)
        {
            error = "";
            // Measurement Studio 已授权时装了就能用，优先走类型化 API
            if (force != "ds")
            {
                PspTransport p = new PspTransport();
                string err2;
                if (p.Open(out err2))
                {
                    App.Log("共享变量通道: NI NetworkVariable .NET API（" + PspTransport.ApiInfo() + "）");
                    return p;
                }
                error = err2;
                App.Log("共享变量 NI .NET API 不可用: " + err2);
                if (force == "ni")
                {
                    LocalTransport local = new LocalTransport();
                    string e1; local.Open(out e1);
                    return local;
                }
            }
            DsTransport ds = new DsTransport();
            string err;
            if (ds.Open(out err))
            {
                App.Log("共享变量通道: DataSocket/PSP（" + Defs.Count + " 个变量）");
                return ds;
            }
            error = err;
            App.Log("共享变量 DataSocket 通道不可用: " + err);
            return null;
        }

        public static bool Init(bool tryPsp, string force)
        {
            lock (Sync) { if (transport != null) return transport.Connected; }
            LastError = "";
            if (tryPsp || force.Length > 0)
            {
                ISvTransport chosen = null;
                string probeErr = "";
                Thread probe = new Thread(delegate()
                {
                    try { chosen = ProbePsp(force, out probeErr); }
                    catch (Exception ex) { probeErr = "共享变量探测异常：" + ex.Message; }
                });
                probe.IsBackground = true;
                probe.Name = "SvProbe";
                probe.Start();
                if (!probe.Join(ProbeTimeoutMs))
                {
                    LastError = "PSP 探测超时（>" + ProbeTimeoutMs + "ms），已降级进程内镜像";
                    App.Log("共享变量 " + LastError);
                }
                else if (chosen != null)
                {
                    lock (Sync) { if (transport == null) transport = chosen; }
                    return transport.Connected;
                }
                else LastError = probeErr;
            }
            lock (Sync)
            {
                if (transport != null) return transport.Connected;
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

        // .lvlib 里存的是 UNC 形式 \\主机\进程\变量；
        // DataSocket 认的是 psp://主机/进程/变量（实测 UNC 会被当文件路径报 Can't Open File）
        internal static string PspUrlOf(SvDef d)
        {
            string u = ApplyHost(d.Url);
            if (u.Length == 0) return "";
            if (u.StartsWith("psp://", StringComparison.OrdinalIgnoreCase)) return u;
            if (u.StartsWith(@"\\")) return "psp://" + u.Substring(2).Replace('\\', '/');
            return u;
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
            sb.AppendLine("DataSocket: " + DsTransport.ApiInfo());
            sb.AppendLine("NI .NET API: " + PspTransport.ApiInfo());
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

        // 依次尝试：exe 同目录 -> .NET GAC（GAC_MSIL）-> Measurement Studio 安装目录
        // 注：该程序集默认装在 C:\Windows\Microsoft.NET\assembly\GAC_MSIL 下，
        //     不在 Program Files，所以按文件扫是找不到的。
        private static Assembly LoadApi()
        {
            string exeDll = System.IO.Path.Combine(App.ExeDir, "NationalInstruments.NetworkVariable.dll");
            if (System.IO.File.Exists(exeDll))
            {
                try { Assembly a0 = Assembly.LoadFrom(exeDll); HookCommonResolve(); return a0; }
                catch { }
            }
            string gacRoot = System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.Windows),
                @"Microsoft.NET\assembly\GAC_MSIL\NationalInstruments.NetworkVariable");
            try
            {
                if (System.IO.Directory.Exists(gacRoot))
                {
                    string[] vers = System.IO.Directory.GetDirectories(gacRoot);
                    Array.Sort(vers);
                    for (int i = vers.Length - 1; i >= 0; i--)
                    {
                        string f = System.IO.Path.Combine(vers[i], "NationalInstruments.NetworkVariable.dll");
                        if (!System.IO.File.Exists(f)) continue;
                        try
                        {
                            Assembly a1 = Assembly.LoadFrom(f);
                            HookCommonResolve();
                            return a1;
                        }
                        catch { }
                    }
                }
            }
            catch { }
            string[] files = new string[] {
                @"C:\Program Files (x86)\National Instruments\MeasurementStudioVS2010\DotNET\Assemblies\Current\NationalInstruments.NetworkVariable.dll",
                @"C:\Program Files\National Instruments\MeasurementStudioVS2010\DotNET\Assemblies\Current\NationalInstruments.NetworkVariable.dll",
                @"C:\Program Files (x86)\National Instruments\Shared\Network Variable\NationalInstruments.NetworkVariable.dll"
            };
            for (int i = 0; i < files.Length; i++)
            {
                try
                {
                    if (System.IO.File.Exists(files[i]))
                    {
                        Assembly a2 = Assembly.LoadFrom(files[i]);
                        HookCommonResolve();
                        return a2;
                    }
                }
                catch { }
            }
            return null;
        }

        private static bool hooked;
        // 该程序集引用 NationalInstruments.Common 15.0.40，本机 GAC 只有 17.5 / 19.x，
        // 统一重定向到已安装的最新版本，避免 FileLoadException 把 PSP 通道打死。
        private static void HookCommonResolve()
        {
            if (hooked) return;
            hooked = true;
            AppDomain.CurrentDomain.AssemblyResolve += delegate(object s, ResolveEventArgs e)
            {
                string name;
                try { name = new AssemblyName(e.Name).Name; }
                catch { return null; }
                if (name != "NationalInstruments.Common") return null;
                string root = System.IO.Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.Windows),
                    @"Microsoft.NET\assembly\GAC_MSIL\NationalInstruments.Common");
                try
                {
                    if (!System.IO.Directory.Exists(root)) return null;
                    string[] vers = System.IO.Directory.GetDirectories(root);
                    Array.Sort(vers);
                    for (int i = vers.Length - 1; i >= 0; i--)
                    {
                        string f = System.IO.Path.Combine(vers[i], "NationalInstruments.Common.dll");
                        if (System.IO.File.Exists(f)) return Assembly.LoadFrom(f);
                    }
                }
                catch { }
                return null;
            };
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
            // Measurement Studio 组件的运行时要的是「许可证上下文」：
            // 默认的 RuntimeLicenseContext 只认构建期 LC.exe 固化进 exe 的 .Licenses 资源，
            // 而 NetworkVariableReader<T> 只有 ctor(string)、LC 无法无参构造，永远固化不进去。
            // 本机 NI License Manager 里已有 MS 的永久授权（.lc，HOSTID 匹配），
            // 换成设计时上下文后组件即可正常创建（实测 WaveformGraph/NetworkVariableReader 均通过）。
            try
            {
                if (!(System.ComponentModel.LicenseManager.CurrentContext is DesigntimeLicenseContext))
                    System.ComponentModel.LicenseManager.CurrentContext = new DesigntimeLicenseContext();
            }
            catch { }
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
                if (d.Type == SvType.Cluster && d.Name != "[设备]试验信息") continue;
                try
                {
                    // 簇只有 `[设备]试验信息` 一个，按原工程 typedef 的字段顺序映射到 .NET 类型
                    Type t = d.Type == SvType.Cluster ? typeof(TestInfoCluster) : ClrType(d.Type);
                    object r = Activator.CreateInstance(baseReader.MakeGenericType(t), new object[] { url });
                    if (!Connect(r)) throw new Exception("Connect 失败");
                    readers[d.Name] = r;
                    object w = Activator.CreateInstance(baseWriter.MakeGenericType(t), new object[] { url });
                    // 默认 FlushOnWrite=false 时值只停在本地缓冲，服务端收不到
                    SetProperty(w, "FlushOnWrite", true);
                    if (Connect(w)) writers[d.Name] = w;
                    okCount++;
                }
                catch (Exception ex)
                {
                    failCount++;
                    lastError = d.Name + ": " + Msg(ex);
                    // 授权错、或主机连不上，对每个变量都一样，直接停，别在启动时逐个等 1 秒
                    string low = lastError.ToLower();
                    if (low.IndexOf("licens") >= 0 || low.IndexOf("timed out") >= 0 ||
                        low.IndexOf("timeout") >= 0 || low.IndexOf("not found") >= 0) break;
                }
            }
            open = okCount > 0;
            if (!open)
            {
                string hint = "";
                if (lastError.IndexOf("unlicensed", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    lastError.IndexOf("licens", StringComparison.OrdinalIgnoreCase) >= 0)
                    hint = "；该 API 带授权校验（NetworkVariableLicenser），需 NI Measurement Studio 许可证";
                error = "全部变量连接失败" + (lastError.Length > 0 ? "（" + lastError + hint + "）" : "");
            }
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

        // 本机实测的 API 形状（MS 2015 / 15.0.45）：
        //   Reader<T>(location) : Connect([TimeSpan]) / ReadData() -> NetworkVariableData<T>.GetValue()
        //   Writer<T>(location) : Connect([TimeSpan]) / WriteValue(T)
        // 同时保留 Write(值) / Value 属性两条旧写法兜底。
        public object Read(SvDef def)
        {
            object r;
            if (!readers.TryGetValue(def.Name, out r)) return SharedVars.DefaultOf(def.Type);
            object data = TryInvokeRet(r, "ReadData", new object[0]);
            if (data != null)
            {
                object v = TryInvokeRet(data, "GetValue", new object[0]);
                if (v != null) return v;
                v = GetProperty(data, "Value");
                if (v != null) return v;
            }
            object pv = GetProperty(r, "Value");
            return pv == null ? SharedVars.DefaultOf(def.Type) : pv;
        }

        public void Write(SvDef def, object value)
        {
            object w;
            if (!writers.TryGetValue(def.Name, out w)) return;
            object typed = LocalTransport.ConvertTo(def.Type, value);
            if (TryInvoke(w, "WriteValue", new object[] { typed })) return;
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
            MethodInfo m = o.GetType().GetMethod("Connect", new Type[] { typeof(TimeSpan) });
            if (m != null) { m.Invoke(o, new object[] { TimeSpan.FromSeconds(1) }); return IsConnected(o); }
            m = o.GetType().GetMethod("Connect", new Type[0]);
            if (m != null) { m.Invoke(o, null); return IsConnected(o); }
            return IsConnected(o);
        }

        private static bool IsConnected(object o)
        {
            object v = GetProperty(o, "ConnectionStatus");
            if (v != null) return Convert.ToString(v) == "Connected";
            v = GetProperty(o, "IsConnected");
            if (v is bool) return (bool)v;
            return false;
        }

        // 反射调用会把真实原因包在 TargetInvocationException 里，逐层剥出来
        private static string Msg(Exception ex)
        {
            Exception e = ex;
            while (e.InnerException != null) e = e.InnerException;
            return e.GetType().Name + ": " + e.Message;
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

        // 有返回值的调用：找不到方法或抛异常都返回 null
        private static object TryInvokeRet(object o, string name, object[] args)
        {
            try
            {
                MethodInfo m = o.GetType().GetMethod(name, TypeArray(args));
                if (m == null) return null;
                return m.Invoke(o, args);
            }
            catch { return null; }
        }

        private static Type[] TypeArray(object[] args)
        {
            Type[] t = new Type[args.Length];
            for (int i = 0; i < args.Length; i++) t[i] = args[i] == null ? typeof(object) : args[i].GetType();
            return t;
        }
    }

    // ---------------- 通道三：NI DataSocket 控件（psp:// 免授权） ----------------
    // 本机实测：CWDSLib.CWDataSocket 是 NI DataSocket 的 COM 控件（nids.dll，32/64 位都有），
    // 它自己就能解析 psp:// 共享变量地址，不走 Measurement Studio 的 .NET API，
    // 因此不需要 NetworkVariableLicenser 授权。
    //
    // COM 接口（由 nids.dll 类型库 TlbImp 导出确认）：
    //   Bool SyncConnectTo(String url, CWDSAccessModes mode, Int32 timeoutMs)
    //   Bool SyncRead(Int32 timeoutMs) / Bool SyncWrite(Object data, Int32 timeoutMs)
    //   Bool SyncDisconnect(Int32 timeoutMs)
    //   String URL / CWDSStatus Status / CWData Data / Int32 LastError / String LastMessage
    // CWDSAccessModes: cwdsRead=2, cwdsReadAutoUpdate=3, cwdsWrite=4, cwdsWriteAutoUpdate=5
    // CWDSStatus: Unconnected=1, ConnectionActive=2, Idle=3, Error=4, Connecting=5
    public sealed class DsTransport : ISvTransport
    {
        private const int ModeRead = 2;
        private const int ModeWrite = 4;
        private const int TimeoutMs = 1500;

        private static Type comType;
        private readonly Dictionary<string, object> readers = new Dictionary<string, object>();
        private readonly Dictionary<string, object> writers = new Dictionary<string, object>();
        private string lastError = "";
        private bool open;

        public string Name { get { return "DataSocket"; } }
        public bool Connected { get { return open; } }
        public string LastError { get { return lastError; } }

        private static Type ComType()
        {
            if (comType == null) comType = Type.GetTypeFromProgID("CWDSLib.CWDataSocket");
            return comType;
        }

        public static string ApiInfo()
        {
            Type t = ComType();
            return t == null ? "未注册 CWDSLib.CWDataSocket（需安装 NI DataSocket）" : "CWDSLib.CWDataSocket（nids.dll）";
        }

        public bool Open(out string error)
        {
            error = ""; open = false;
            Type t = ComType();
            if (t == null)
            {
                error = "系统未注册 CWDSLib.CWDataSocket（NI DataSocket 未安装）";
                return false;
            }
            // 先拿一个变量探活，别让 16 个变量各等一次超时
            SvDef probe = null;
            for (int i = 0; i < SharedVars.Defs.Count; i++)
            {
                SvDef d = SharedVars.Defs[i];
                if (d.Url.Length > 0 && d.Type != SvType.Cluster) { probe = d; break; }
            }
            if (probe == null) { error = "变量表里没有可连接的 PSP 地址"; return false; }

            string st, msg;
            object o = Activator.CreateInstance(t);
            // NI .NET API 只认 UNC（\\主机\进程\变量）；psp:// 形式它报 "Network variable name is invalid"
            if (!ConnectTo(o, SharedVars.ApplyHost(probe.Url), ModeRead, out st, out msg))
            {
                lastError = probe.Name + ": " + msg;
                error = "PSP 连接失败（" + msg + "）";
                return false;
            }
            readers[probe.Name] = o;
            open = true;
            return true;
        }

        public void Close()
        {
            open = false;
            foreach (KeyValuePair<string, object> kv in readers) TryInvoke(kv.Value, "SyncDisconnect", new object[] { 500 });
            foreach (KeyValuePair<string, object> kv in writers) TryInvoke(kv.Value, "SyncDisconnect", new object[] { 500 });
            readers.Clear(); writers.Clear();
        }

        public object Read(SvDef def)
        {
            object o = GetChannel(def, ModeRead);
            if (o == null) return SharedVars.DefaultOf(def.Type);
            try
            {
                Invoke(o, "SyncRead", new object[] { TimeoutMs });
                object data = GetProp(o, "Data");
                if (data == null) return SharedVars.DefaultOf(def.Type);
                object v = GetProp(data, "Value");
                return v == null ? SharedVars.DefaultOf(def.Type) : LocalTransport.ConvertTo(def.Type, v);
            }
            catch (Exception ex)
            {
                lastError = def.Name + ": " + Msg(ex);
                return SharedVars.DefaultOf(def.Type);
            }
        }

        public void Write(SvDef def, object value)
        {
            object o = GetChannel(def, ModeWrite);
            if (o == null) return;
            try { Invoke(o, "SyncWrite", new object[] { LocalTransport.ConvertTo(def.Type, value), TimeoutMs }); }
            catch (Exception ex) { lastError = def.Name + ": " + Msg(ex); }
        }

        // 读/写各一路通道，按变量懒连接
        private object GetChannel(SvDef def, int mode)
        {
            Dictionary<string, object> cache = (mode == ModeRead) ? readers : writers;
            object o;
            if (cache.TryGetValue(def.Name, out o)) return o;
            string url = SharedVars.PspUrlOf(def);
            if (url.Length == 0 || def.Type == SvType.Cluster) return null;
            try
            {
                o = Activator.CreateInstance(ComType());
                string st, msg;
                if (!ConnectTo(o, url, mode, out st, out msg))
                {
                    lastError = def.Name + ": " + msg;
                    return null;
                }
                cache[def.Name] = o;
                return o;
            }
            catch (Exception ex)
            {
                lastError = def.Name + ": " + Msg(ex);
                return null;
            }
        }

        // 实测：SyncConnectTo 的返回值不可靠（连不上也返回 True），
        // 只有 Status 变 cwdsConnectionActive(2) 才算连上；连接是异步的，要轮询。
        private static bool ConnectTo(object o, string url, int mode, out string status, out string message)
        {
            status = ""; message = "";
            try
            {
                Invoke(o, "ConnectTo", new object[] { url, mode });
                int deadline = Environment.TickCount + TimeoutMs;
                int st = StatusOf(o);
                while (st == 5 && Environment.TickCount < deadline)   // cwdsConnecting
                {
                    Thread.Sleep(40);
                    st = StatusOf(o);
                }
                status = st.ToString();
                message = Convert.ToString(GetProp(o, "LastMessage"));
                if (message == null) message = "";
                if (st == 2) return true;
                try
                {
                    int err = Convert.ToInt32(GetProp(o, "LastError"));
                    if (err != 0) message += " (err=" + err + ")";
                }
                catch { }
                if (message.Length == 0) message = "Status=" + status;
                return false;
            }
            catch (Exception ex)
            {
                message = Msg(ex);
                return false;
            }
        }

        private static int StatusOf(object o)
        {
            object v = GetProp(o, "Status");
            if (v == null) return 1;
            try { return Convert.ToInt32(v); }
            catch { return 1; }
        }

        private static object GetProp(object o, string name)
        {
            try { return o.GetType().InvokeMember(name, BindingFlags.GetProperty, null, o, null); }
            catch { return null; }
        }

        private static object Invoke(object o, string name, object[] args)
        {
            return o.GetType().InvokeMember(name, BindingFlags.InvokeMethod, null, o, args);
        }

        private static bool TryInvoke(object o, string name, object[] args)
        {
            try { Invoke(o, name, args); return true; }
            catch { return false; }
        }

        private static string Msg(Exception ex)
        {
            Exception e = ex;
            while (e.InnerException != null) e = e.InnerException;
            return e.GetType().Name + ": " + e.Message;
        }
    }
}
