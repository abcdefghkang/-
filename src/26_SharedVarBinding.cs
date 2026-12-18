using System;
using System.Collections.Generic;

namespace ProductCtrl
{
    // ============================================================
    // 共享变量 ↔ 界面/采集 的绑定关系
    //
    // 依据：原工程 lvkit 转储（data/digest/lvkit_raw/*.txt）里所有
    //   "Shared Variable `名字` ... read/write" 节点，逐条核对得出：
    //
    //   监控页 monitor.txt  Frame 7：写 [APSC]APU转速1/2、TPM转速1/2、
    //                                左/右ATS转速（取自 AI 采集数组索引）
    //                                写 [APSC]启动左/右ATS（取自 Read DI 状态）
    //   监控页 monitor.txt  Frame "True"：读 [设备]试验信息
    //   RIU 页  riu.txt：写 [APSC]启动左/右ATS（命令状态机 5 处）、
    //                    写 [RIU]打开左/右ATS、写 产品测控状态（程序退出）
    //   校准页  calib.txt：读 是否校准?（3 处）
    //   429 页  m429.txt：读 引气流量
    //
    // 地址以块图为准：\\192.168.0.200\共享变量\…（.lvlib 里写的 sbck-PC/cpck-PC 是建库时的开发机名）
    // ============================================================
    public static class SvBinding
    {
        public const string PspHostInProject = "192.168.0.200";

        // 采集量 → 共享变量：键取自 下位机程序\资源配置\AI Config.csv 的「信号名称 / 参数名」
        //   APU转速1  = math001  名 APU转速1     参数名 Napu1_p   = Napu1*100/9045
        //   APU转速2  = math002  名 APU转速2     参数名 Napu2_p
        //   TPM转速1  = math003  名 TPM转速1     参数名 Ntpm1_p
        //   TPM转速2  = math004  名 TPM转速2     参数名 Ntpm2_p
        //   左ATS转速 = math007  名 左ATS转速(%) 参数名 Natsl_p   = Natsl*100/15747
        //   右ATS转速 = math008  名 右ATS转速(%) 参数名 Natsr_p
        private static readonly Dictionary<string, string[]> Analog = new Dictionary<string, string[]>();

        // 硬件回读 → 共享变量（DI Config.csv：DIled001/002 左右ATS电磁铁控制采集）
        // 原工程 monitor.txt Frame 7 里这两个写入紧挨着「Read DI」，是按 DI 状态回写的
        private static readonly Dictionary<string, string> DiMirror = new Dictionary<string, string>();

        // 命令类：RIU / 产品的 ATS 开关（riu.txt 里命令状态机 Frame "0/3/4" 写）
        private static readonly Dictionary<string, string> Commands = new Dictionary<string, string>();

        static SvBinding()
        {
            Analog["[APSC]APU转速1"] = new string[] { "APU转速1", "Napu1_p" };
            Analog["[APSC]APU转速2"] = new string[] { "APU转速2", "Napu2_p" };
            Analog["[APSC]TPM转速1"] = new string[] { "TPM转速1", "Ntpm1_p" };
            Analog["[APSC]TPM转速2"] = new string[] { "TPM转速2", "Ntpm2_p" };
            Analog["[APSC]左ATS转速"] = new string[] { "左ATS转速(%)", "Natsl_p" };
            Analog["[APSC]右ATS转速"] = new string[] { "右ATS转速(%)", "Natsr_p" };

            DiMirror["[APSC]启动左ATS"] = "左ATS电磁铁控制(+)控制采集";
            DiMirror["[APSC]启动右ATS"] = "右ATS电磁铁控制(+)控制采集";

            Commands["启动左ATS"] = "[APSC]启动左ATS";
            Commands["启动右ATS"] = "[APSC]启动右ATS";
            Commands["打开左ATS"] = "[RIU]打开左ATS";
            Commands["打开右ATS"] = "[RIU]打开右ATS";
        }

        private static int tickCount;
        private static string lastError = "";
        private static readonly Dictionary<string, bool> lastDi = new Dictionary<string, bool>();

        public static string LastError { get { return lastError; } }

        // 采集值回写被测产品：监控页每 100ms 采一拍，这里按拍推算（默认约 1s 一次）
        public static void PushAnalog(int everyTicks)
        {
            tickCount++;
            if (everyTicks < 1) everyTicks = 1;
            if (tickCount % everyTicks != 0) return;
            try
            {
                foreach (KeyValuePair<string, string[]> kv in Analog)
                {
                    double v;
                    if (!TryPick(kv.Value, out v)) continue;
                    SharedVars.Write(kv.Key, v);
                }
                // DI 回读：只在变边沿写一次。原工程里 [APSC]启动左/右ATS 有两个写入口
                // （监控页按 DI 回写、RIU 页按命令写），若每拍都写会把 RIU 下发的命令冲掉
                foreach (KeyValuePair<string, string> kv in DiMirror)
                {
                    bool b;
                    if (!VarBus.TryGetBool(kv.Value, out b)) continue;
                    bool prev;
                    if (lastDi.TryGetValue(kv.Key, out prev) && prev == b) continue;
                    lastDi[kv.Key] = b;
                    SharedVars.Write(kv.Key, b);
                }
            }
            catch (Exception ex) { lastError = ex.Message; }
        }

        // 产品测控状态：原工程只在退出流程里写（riu.txt Frame 8），
        // 这里缩小到「启动置真、退出置假」，不额外发明别的时机
        public static void SetRunState(bool running)
        {
            try { SharedVars.Write("产品测控状态", running); }
            catch (Exception ex) { lastError = ex.Message; }
        }

        // 下位机 → 界面：引气流量、是否校准?、试验信息
        public static void Pull()
        {
            try
            {
                object af = SharedVars.Read("引气流量");
                if (af != null) VarBus.Set("引气流量", af, "kg/h", "共享变量");
                object cal = SharedVars.Read("是否校准?");
                if (cal != null) VarBus.Set("是否校准", cal, null, "共享变量");
            }
            catch (Exception ex) { lastError = ex.Message; }
        }

        // 命令按钮 → 共享变量（RIU 页与监控页共用）
        public static bool SetAts(string key, bool on)
        {
            string name;
            if (!Commands.TryGetValue(key, out name)) return false;
            SharedVars.Write(name, on);
            return true;
        }

        private static bool TryPick(string[] keys, out double v)
        {
            for (int i = 0; i < keys.Length; i++)
            {
                if (VarBus.TryGetDouble(keys[i], out v)) return true;
            }
            v = 0; return false;
        }
    }

    // ============================================================
    // 试验状态机（对应原工程 RIU 主界面「试验状态」的 Value Change 事件）
    //
    // 依据 riu.txt Frame [7] "试验状态": Value Change：
    //   Frame "True"   : 读 `[设备]试验信息` → 组队列入队 → CmdType=5 (StartLog)
    //   Frame "False"  : 组队列入队 → CmdType=6 (StopLog)
    // 试验信息簇的 4 个字段名取自该帧 Bundle By Name 的字符串数组：
    //   试验名称 / 试验时间 / 操作人员 / 试验说明
    //
    // 原工程里「试验时间」是本次试验的计时（界面 00:00:00 起算），
    // 因此这里由试验状态驱动：开始置零、运行中递增、停止后冻结。
    // ============================================================
    public static class TestSession
    {
        private static readonly string[] InfoFields = { "试验名称", "试验时间", "操作人员", "试验说明" };
        private static DateTime startedAt;
        private static double frozen;

        public static bool Running { get; private set; }
        // 最近一次读到的试验信息（顺序同上表）
        public static readonly string[] Info = new string[4];

        public static double ElapsedSeconds
        {
            get { return Running ? (DateTime.Now - startedAt).TotalSeconds : frozen; }
        }

        public static void Toggle() { Set(!Running); }

        public static void Set(bool on)
        {
            if (on == Running) return;
            if (on) { startedAt = DateTime.Now; frozen = 0; }
            else { frozen = ElapsedSeconds; }
            Running = on;
            VarBus.Set("试验状态", on);

            string msg;
            if (on)
            {
                ReadInfo();
                PxiLink.SendCmd(PxiLink.CmdType.StartLog, PxiLink.SysTag.TestManage, PxiLink.MsgStatus.Null, out msg);
                App.Log("试验开始 " + InfoLine() + "；下发 StartLog " + msg);
                // 复刻原工程「TDMS 存储」链：试验开始 → 建文件（01_Create TDMS file）→ 置存储灯
                // 本地记录失败不阻断试验流程（与下位机 StartLog 相互独立）
                if (DataRecorder.Start())
                    DataRecorder.AddEvent("试验开始", InfoLine());
                else
                    App.Log("数据记录启动失败（试验继续）：" + DataRecorder.LastError);
            }
            else
            {
                PxiLink.SendCmd(PxiLink.CmdType.StopLog, PxiLink.SysTag.TestManage, PxiLink.MsgStatus.Null, out msg);
                App.Log("试验停止，试验时间 " + TimeSpan.FromSeconds(ElapsedSeconds).ToString(@"hh\:mm\:ss") +
                    "；下发 StopLog " + msg);
                // 试验停止 → 记停止事件 → 收尾关文件（对应 06_SaveEventData / 05_QuitSaveData）
                if (DataRecorder.Recording)
                {
                    DataRecorder.AddEvent("试验停止", "试验时间 " +
                        TimeSpan.FromSeconds(ElapsedSeconds).ToString(@"hh\:mm\:ss") + "，共 " +
                        DataRecorder.SampleCount + " 条");
                    DataRecorder.Stop();
                }
            }
        }

        // 读 `[设备]试验信息`：簇{试验名称, 试验时间, 操作人员, 试验说明}，4 个字符串
        public static void ReadInfo()
        {
            for (int i = 0; i < Info.Length; i++) Info[i] = "";
            try
            {
                object v = SharedVars.Read("[设备]试验信息");
                TestInfoCluster c = v as TestInfoCluster;
                if (c == null) return;
                Info[0] = c.试验名称;
                Info[1] = c.试验时间;
                Info[2] = c.操作人员;
                Info[3] = c.试验说明;
            }
            catch (Exception ex) { App.Log("读取试验信息失败: " + ex.Message); }
        }

        private static string InfoLine()
        {
            string s = "";
            for (int i = 0; i < Info.Length; i++)
            {
                if (string.IsNullOrEmpty(Info[i])) continue;
                if (s.Length > 0) s += " ";
                s += InfoFields[i] + "=" + Info[i];
            }
            return s.Length == 0 ? "（试验信息为空）" : s;
        }
    }

    // `[设备]试验信息` 的 .NET 侧类型：字段顺序 = 原工程 typedef 的簇元素顺序，
    // NetworkVariableReader<T> 按字段顺序映射 LabVIEW 簇。
    public sealed class TestInfoCluster
    {
        public string 试验名称;
        public string 试验时间;
        public string 操作人员;
        public string 试验说明;
    }
}
