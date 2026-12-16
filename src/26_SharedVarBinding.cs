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

        // 采集量 → 共享变量：候选 VarBus 键按顺序取第一个有值的
        // （不同版本工程的参数名不完全一致，用候选表避免写死一条）
        private static readonly Dictionary<string, string[]> Analog = new Dictionary<string, string[]>();

        // 命令类：RIU / 产品的 ATS 开关
        private static readonly Dictionary<string, string> Commands = new Dictionary<string, string>();

        static SvBinding()
        {
            Analog["[APSC]APU转速1"] = new string[] { "APU转速1", "APU转速(MAX)", "APU转速(%)" };
            Analog["[APSC]APU转速2"] = new string[] { "APU转速2", "APU转速(MAX)", "APU转速(%)" };
            Analog["[APSC]TPM转速1"] = new string[] { "TPM转速1", "EPU转速(MAX)", "EPU转速(%)" };
            Analog["[APSC]TPM转速2"] = new string[] { "TPM转速2", "EPU转速(MAX)", "EPU转速(%)" };
            Analog["[APSC]左ATS转速"] = new string[] { "左ATS转速(%)", "左ATS转速(R)", "左ATS转速" };
            Analog["[APSC]右ATS转速"] = new string[] { "右ATS转速(%)", "右ATS转速(R)", "右ATS转速" };

            // 命令类：RIU/产品 的 ATS 开关
            Commands["启动左ATS"] = "[APSC]启动左ATS";
            Commands["启动右ATS"] = "[APSC]启动右ATS";
            Commands["打开左ATS"] = "[RIU]打开左ATS";
            Commands["打开右ATS"] = "[RIU]打开右ATS";
        }

        private static int tickCount;
        private static string lastError = "";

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
                // DI 状态：左右 ATS 起动/打开开关
                foreach (KeyValuePair<string, string> kv in Commands)
                {
                    bool b;
                    if (VarBus.TryGetBool(kv.Key, out b)) SharedVars.Write(kv.Value, b);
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
}
