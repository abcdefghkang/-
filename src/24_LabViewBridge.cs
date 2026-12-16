using System;
using System.Reflection;

namespace ProductCtrl
{
    /// <summary>
    /// LabVIEW ActiveX 自动化桥：C# 直接调用原有工程的 VI（等同 LabVIEW 共享引擎）。
    /// 前提：本机装有 LabVIEW 开发版，工具→选项→VI 服务器→协议 勾选 ActiveX；
    /// ProgID "LabVIEW.Application" 的 LocalServer32 必须指向现装的 LabVIEW.exe。
    /// 全部走反射晚绑定，不依赖 Interop 程序集，保持 .NET 4.0 / C# 5 可编译。
    /// </summary>
    public static class LabViewBridge
    {
        const BindingFlags GET = BindingFlags.GetProperty;
        const BindingFlags CALL = BindingFlags.InvokeMethod;

        static Type appType;
        static object app;

        /// <summary>已建立连接返回 true</summary>
        public static bool Connected { get { return app != null; } }

        /// <summary>连接 LabVIEW 自动化服务器（进程内单例，可重复调用）</summary>
        public static bool Connect(out string version, out string error)
        {
            version = ""; error = "";
            if (app != null) { version = AppVersion(); return true; }
            try
            {
                appType = Type.GetTypeFromProgID("LabVIEW.Application");
                if (appType == null) { error = "系统未注册 LabVIEW.Application，请安装并注册 LabVIEW"; return false; }
                app = Activator.CreateInstance(appType);
                if (app == null) { error = "LabVIEW 自动化对象创建失败"; return false; }
                version = AppVersion();
                return true;
            }
            catch (Exception ex)
            {
                app = null;
                error = ex.Message + " (0x" + System.Runtime.InteropServices.Marshal.GetHRForException(ex).ToString("X8") + ")";
                return false;
            }
        }

        public static string AppVersion()
        {
            try { return Convert.ToString(appType.InvokeMember("Version", GET, null, app, null)); }
            catch { return ""; }
        }

        /// <summary>打开 VI，返回 VI 引用（失败抛异常，由调用方捕获）</summary>
        public static object OpenVi(string viPath)
        {
            if (app == null) throw new InvalidOperationException("尚未连接 LabVIEW");
            return appType.InvokeMember("GetVIReference", CALL, null, app, new object[] { viPath });
        }

        /// <summary>读取控件/指示器值</summary>
        public static object GetValue(object vi, string controlName)
        {
            return vi.GetType().InvokeMember("GetControlValue", CALL, null, vi, new object[] { controlName });
        }

        /// <summary>写控件值（布尔/数值/字符串/一维数组均可）</summary>
        public static void SetValue(object vi, string controlName, object value)
        {
            vi.GetType().InvokeMember("SetControlValue", CALL, null, vi, new object[] { controlName, value });
        }

        /// <summary>运行 VI，waitUntilDone=true 时阻塞到结束</summary>
        public static void Run(object vi, bool waitUntilDone)
        {
            vi.GetType().InvokeMember("Run", CALL, null, vi, new object[] { waitUntilDone });
        }

        public static string ViName(object vi)
        {
            try { return Convert.ToString(vi.GetType().InvokeMember("Name", GET, null, vi, null)); }
            catch { return ""; }
        }

        /// <summary>释放 VI 引用（LabVIEW 的 VI 引用没有 Close 方法，直接释放 COM 对象即可）</summary>
        public static void ReleaseVi(ref object vi)
        {
            if (vi == null) return;
            try { System.Runtime.InteropServices.Marshal.ReleaseComObject(vi); }
            catch { }
            vi = null;
        }

        /// <summary>退出自动化服务器实例</summary>
        public static void Quit()
        {
            if (app == null) return;
            try { appType.InvokeMember("Quit", CALL, null, app, new object[] { }); }
            catch { }
            try { System.Runtime.InteropServices.Marshal.ReleaseComObject(app); }
            catch { }
            app = null;
        }
    }
}
