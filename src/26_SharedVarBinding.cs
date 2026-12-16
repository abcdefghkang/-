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
}
