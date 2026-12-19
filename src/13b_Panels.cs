using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using System.Drawing;
using System.Windows.Forms;

namespace ProductCtrl
{
    // ============================================================
    // APSC 电源按钮交互（复刻原「电源按钮交互.vi」+「VI_28V程控电源控制_1.vi」链）
    //   原工程依据（aixml: 电源按钮交互.vi / RIU总线_MainVI.vi / VI_28V程控电源控制_1.vi）：
    //     · 按钮双态文字（FPHb multiLabel）：False「APSC上电」/ True「APSC下电」；
    //       参数显示按钮：False「APSC参数列表」/ True「APSC曲线」
    //     · 点击先弹 Two Button Dialog：
    //         当前关 → 「是否打开28V供电？」；当前开 → 「是否给产品下电？」
    //       取消 → 按钮 Value 写回原值 + State bar 写「用户取消控制器上电/下电」(Action=Update_Sys_State)
    //       确认 → 电压电流设置 + 输出开/关（GENser：VOLT/CURR/OUTP；地址 6 / 9600）
    //     · 上电序列：清队列/状态显示 → 创建 TDMS 文件（开始记录）→ 下发 28V → 回读电压电流
    //     · 下电序列：等待队列收尾 → 保存并结束记录（05_QuitSaveData）→ 输出关 → 清状态
    //     · 退出且 APSC电源 仍为开：One Button Dialog「退出系统前请给APSC产品下电！」并阻止退出
    // ============================================================
    internal static class ApscPowerFlow
    {
        public const string AskOn = "是否打开28V供电？";
        public const string AskOff = "是否给产品下电？";
        public const string CancelOn = "用户取消控制器上电";
        public const string CancelOff = "用户取消控制器下电";
        public const string ExitNeedOff = "退出系统前请给APSC产品下电！";
        public const string StatusOn = "APSC上电，28V供电已打开";
        public const string StatusOff = "APSC下电，28V供电已关闭";

        // 原前面板布尔控件双态文字（FPHb multiLabel buf：False 文本 / True 文本）
        public static string PowerCaption(bool on) { return on ? "APSC下电" : "APSC上电"; }
        public static string ParamCaption(bool on) { return on ? "APSC曲线" : "APSC参数列表"; }

        public static bool IsOn { get { return Devices.Power.Output; } }

        // 两按钮确认框（原 LabVIEW Two Button Dialog）
        public static bool Confirm(Control owner, string question)
        {
            IWin32Window w = owner == null ? null : owner.FindForm();
            if (w == null) w = owner;
            return MessageBox.Show(w, question, "APSC电源", MessageBoxButtons.YesNo,
                MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes;
        }

        public static void NotifyStatus(Control source, string msg)
        {
            Form f = source == null ? null : source.FindForm();
            RiuMainWindow w = f as RiuMainWindow;
            if (w != null) { w.SetSystemState(msg); return; }
            FaithfulMainForm fm = f as FaithfulMainForm;
            if (fm != null) fm.SetSystemState(msg);
        }

        // 电源按钮点击：返回是否真正改变了输出状态；取消时不改变状态并回写按钮/状态栏
        public static bool Toggle(Func<string, bool> confirm, Action<string> status, Action onChanged)
        {
            bool cur = Devices.Power.Output;
            string q = cur ? AskOff : AskOn;
            bool ok = confirm == null || confirm(q);
            if (!ok)
            {
                // 原 VI 取消分支：Property Node 把按钮值写回原状态 + State bar 取消文案
                VarBus.Set("APSC电源", cur);
                string cm = cur ? CancelOff : CancelOn;
                App.Log("APSC电源：" + cm);
                if (status != null) status(cm);
                if (onChanged != null) onChanged();
                return false;
            }
            if (cur) PowerOff(status); else PowerOn(status);
            if (onChanged != null) onChanged();
            return true;
        }

        public static bool PowerOn(Action<string> status)
        {
            double v = 28.0;
            double d;
            if (VarBus.TryGetDouble("电压设置", out d) && d >= 0 && d <= 60) v = d;
            TdkPower p = Devices.Power;
            p.SetVoltage = v;
            p.Output = true;
            p.Apply();      // GEN6 + VOLT + CURR + OUTP ON
            p.Poll();       // 回读电压/电流（模拟链路按设定值填充，实时未连接记 0）
            VarBus.Set("APSC电源", true);
            VarBus.Set("APSC上电", true);
            VarBus.Set("电压设置", v, "V", "人工设定");
            // 原上电序列第 1 帧：创建 TDMS 文件（开始数据存储）
            try
            {
                if (!DataRecorder.Recording) DataRecorder.Start();
            }
            catch (Exception ex) { App.CrashLog("APSC上电创建记录文件异常", ex); }
            // 原上电序列第 2 帧：清 APSC 状态字/故障字/模拟量显示
            ClearApscStatus();
            App.Log("APSC上电：28V供电已打开 " + v.ToString("F2") + " V / " +
                    p.SetCurrent.ToString("F2") + " A");
            if (status != null) status(StatusOn);
            return true;
        }

        public static bool PowerOff(Action<string> status)
        {
            TdkPower p = Devices.Power;
            p.Output = false;
            p.Apply();      // OUTP OFF
            p.Poll();
            VarBus.Set("APSC电源", false);
            VarBus.Set("APSC上电", false);
            // 原下电序列：保存并结束数据记录（05_QueueCommand / 05_QuitSaveData）
            try
            {
                if (DataRecorder.Recording)
                {
                    DataRecorder.AddEvent("APSC下电", "APSC电源关闭，结束数据记录");
                    DataRecorder.Stop();
                }
            }
            catch (Exception ex) { App.CrashLog("APSC下电结束记录异常", ex); }
            ClearApscStatus();
            App.Log("APSC下电：28V供电已关闭");
            if (status != null) status(StatusOff);
            return true;
        }

        // 退出收尾：原 Panel Close? / 退出 事件调 VI_28V程控电源控制_1.vi(关闭)
        public static void ShutdownOnExit()
        {
            TdkPower p = Devices.Power;
            if (!p.Output) return;
            p.Output = false;
            p.Apply();
            VarBus.Set("APSC电源", false);
            VarBus.Set("APSC上电", false);
            App.Log("退出收尾：关闭28V供电");
        }

        private static void ClearApscStatus()
        {
            VarBus.Set("APSC供电电压(V)", Devices.Power.MeasVoltage, "V", "TDK电源");
            VarBus.Set("APSC供电电流(A)", Devices.Power.MeasCurrent, "A", "TDK电源");
        }

        // 自检：双态文字 / 确认对话框文案 / 取消回写 / 上电-下电状态链路
        public static string SelfCheck()
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            sb.AppendLine("-- APSC 电源启动流程自检（原 电源按钮交互.vi / VI_28V程控电源控制_1.vi）--");
            int pass = 0, total = 0;
            bool savedOut = Devices.Power.Output;
            double savedV = Devices.Power.SetVoltage;
            bool savedRec = DataRecorder.Recording;

            Action<bool, string> chk = delegate(bool cond, string name)
            {
                total++;
                if (cond) pass++;
                sb.AppendLine("  [" + (cond ? "OK" : "FAIL") + "] " + name);
            };

            // 1) 双态文字（FPHb multiLabel：APSC上电/APSC下电，APSC参数列表/APSC曲线）
            chk(PowerCaption(false) == "APSC上电" && PowerCaption(true) == "APSC下电",
                "按钮双态文字：关=APSC上电 / 开=APSC下电");
            chk(ParamCaption(false) == "APSC参数列表" && ParamCaption(true) == "APSC曲线",
                "参数显示按钮双态文字：关=APSC参数列表 / 开=APSC曲线");
            // 2) 提示/状态文案
            chk(AskOn == "是否打开28V供电？" && AskOff == "是否给产品下电？" &&
                CancelOn == "用户取消控制器上电" && CancelOff == "用户取消控制器下电" &&
                ExitNeedOff == "退出系统前请给APSC产品下电！",
                "确认框/取消状态栏/退出拦截文案与原 VI 一致");

            // 3) 从下电态点按钮但取消：不改变输出，状态栏=用户取消控制器上电
            Devices.Power.Output = false;
            string st = "";
            string asked = "";
            bool r = Toggle(delegate(string q) { asked = q; return false; }, delegate(string m) { st = m; }, null);
            chk(!r && !Devices.Power.Output && asked == AskOn && st == CancelOn &&
                !VarBusBool("APSC电源"), "上电确认取消：保持下电 + 写回按钮 + 状态栏文案");

            // 4) 上电确认：输出开、VarBus/APSC电源置真、开始记录、状态栏=APSC上电
            asked = ""; st = "";
            r = Toggle(delegate(string q) { asked = q; return true; }, delegate(string m) { st = m; }, null);
            bool recAfterOn = DataRecorder.Recording;
            chk(r && Devices.Power.Output && asked == AskOn && st == StatusOn &&
                VarBusBool("APSC电源") && VarBusBool("APSC上电") && recAfterOn,
                "上电确认：打开28V输出 + 创建记录文件 + 状态栏");

            // 5) 从上电态点按钮但取消：保持上电，状态栏=用户取消控制器下电
            asked = ""; st = "";
            r = Toggle(delegate(string q) { asked = q; return false; }, delegate(string m) { st = m; }, null);
            chk(!r && Devices.Power.Output && asked == AskOff && st == CancelOff,
                "下电确认取消：保持上电 + 写回按钮 + 状态栏文案");

            // 6) 下电确认：输出关、VarBus/APSC电源置假、结束记录、状态栏=APSC下电
            asked = ""; st = "";
            r = Toggle(delegate(string q) { asked = q; return true; }, delegate(string m) { st = m; }, null);
            chk(r && !Devices.Power.Output && asked == AskOff && st == StatusOff &&
                !VarBusBool("APSC电源") && !VarBusBool("APSC上电") && !DataRecorder.Recording,
                "下电确认：关闭28V输出 + 保存结束记录 + 状态栏");

            // 还原现场
            Devices.Power.Output = savedOut;
            Devices.Power.SetVoltage = savedV;
            if (savedOut) Devices.Power.Apply();
            if (savedRec && !DataRecorder.Recording) { try { DataRecorder.Start(); } catch { } }
            sb.AppendLine("APSC 电源流程合计 " + pass + "/" + total + " " + (pass == total ? "通过" : "未通过"));
            return sb.ToString();
        }

        private static bool VarBusBool(string key)
        {
            bool b;
            return VarBus.TryGetBool(key, out b) && b;
        }
    }

    // ============================================================
    // 前面板几何数据（逐条来自 LabVIEW *.vi 的 FPHb 提取结果）
    // 格式： class | 名称 | x | y | w | h
    // ============================================================
    internal static class Spec
    {
        // ---------------- RIU 总线主界面 ----------------
        public static readonly string[] RiuTabs = {
            "RIU4B_命令与模拟量","RIU4B_故障字","RIU4B_状态字","RIU4B_HMC码",
            "RIU4C_命令与模拟量","RIU4C_故障字","RIU4C_状态字","RIU4C_HMC码",
            "循环故障码","EVENT数据包","电机控制器参数"
        };

        // 面板按 1920x986 设计（1920x1080 屏 + 任务栏，扣掉菜单/状态栏 46px），运行时 1:1 不缩放
        public const string RiuRoot =
            "stdString|协议版本|1706|50|180|48;" +
            // 右列按内容量分配：状态 5 行、故障 2 行，原来两块都是 392 高、大半空白
            "indArr|状态文本|1700|100|188|220;" +
            "indArr|故障文本|1700|328|188|144;" +
            "indArr|运行日志|1700|480|188|412;" +
            "stdBool|APSC参数显示|1712|900|160|32;" +
            "stdBool|退出|1712|938|160|36;" +
            "stdBool|试 验 状 态|1500|0|140|25;" +
            "stdNum|试验时间|1752|2|150|44";

        // 页内坐标：上方为命令/故障/状态/模拟量区，最下方统一收成一条「时间+附加数据段+供电+确认字」底栏
        public const string RiuP0 =
            "stdNum|左ATS引气伺服阀|1370|776|140|48;" +
            "stdNum|右ATS引气伺服阀|1520|776|140|48;" +
            "stdNum|电压设置|730|854|140|48;" +
            "stdClust|附加数据段<RIU4B>|496|858|160|48;" +
            "stdBool|发送<RIU4B>|662|864|60|32;" +
            "xControl|RIU4B发送报文|20|770|1330|80;" +
            "xControl|APSC通讯故障字|20|512|372|240;" +
            "xControl|APSC飞机状态字|426|512|366|240;" +
            "xControl|APSC运行命令字(1B)|12|120|774|384;" +
            "radioClust|APSC运行命令字4B|179|86|426|30;" +
            "stdBool|通讯状态(RIU4B)|24|34|170|38;" +
            "xControl|读取APS系统及关键LRU|13|124|713|398;" +
            "xControl|设置APS系统及关键LRU|13|127|758|392;" +
            "stdNum|APSC供电电压(V)|876|854|144|48;" +
            "stdNum|APSC供电电流(A)|1026|854|144|48;" +
            "stdBool|APSC电源|1176|864|120|36;" +
            "stdString|数据包确认字|1300|854|180|48;" +
            "xControl|APSC包头信息|832|674|756|84;" +
            "stdClust|年/月/日<RIU4B>|8|852|240|56;" +
            "stdClust|时/分/秒<RIU4B>|254|852|240|56";

        public const string RiuP0Tab1 =   // 选项卡控件 2 的第二页（APSC有效字/控制模拟量）
            "stdRing|在线加载状态(4B)|16|508|150|50;" +
            "stdClust|系统模式和状态字2|586|3|240|265;" +
            "stdClust|系统模式和状态字1|620|276|203|265;" +
            "xControl|APSC有效字1|0|0|280|252;" +
            "xControl|APSC有效字2|284|4|297|250;" +
            "xControl|控制模拟量|5|262|608|246";

        public const string RiuP4 =
            "stdBool|通讯状态(RIU4C)|24|34|170|38;" +
            "xControl|APSC运行命令字(4C)|20|120|772|384;" +
            "xControl|APSC飞机状态字(4C)|430|512|366|240;" +
            "xControl|APSC通讯故障字(4C)|20|512|376|240;" +
            "xControl|RIU4C发送报文|18|770|1330|80;" +
            "stdClust|附加数据段<RIU4C>|8|858|150|48;" +
            "stdBool|发送<RIU4C>|166|864|60|32;" +
            "radioClust|APSC运行命令字4C|187|88|429|30;" +
            "xControl|读取APS系统及关键LRU(4C)|6|123|795|406;" +
            "xControl|设置APS系统及关键LRU(4C)|5|134|799|401;" +
            "stdString|数据包确认字(4C)|240|854|180|48;" +
            "xControl|APSC包头信息(4C)|832|674|756|84";

        public const string RiuP4Tab1 =
            "stdRing|在线加载状态(4C)|16|508|150|50;" +
            "stdClust|系统模式和状态字1|618|269|203|265;" +
            "stdClust|系统模式和状态字2|581|0|240|265;" +
            "xControl|APSC有效字1(4C)|0|0|283|252;" +
            "xControl|APSC有效字2(4C)|284|1|297|250;" +
            "xControl|控制模拟量(4C)|6|262|608|246";

        // ---------------- 产品电接口参数监控 ----------------
        // 左带 1192：产品监测（2 行 × 7 列，名称在上/数值在下）+ 信号回采（4 列 × 24 行 = 96 路 DI）
        // 右带 686 分两个子列（各宽 335）：左子列 ATS/电流/缓存，右子列 协议位/台架软控/动作记录，
        // 最底一行放 ATS 起动时间、计时、试验状态、上电时刻（y 取 874，加 32 偏移后正好落在 950 底边）
        public const string MonRoot =
            "stdClust|产品监测|0|0|1192|120;" +
            "stdClust|信号回采|0|128|1192|790;" +
            "stdClust|ATS阀控制|1204|0|335|140;" +
            "stdClust|ATS力矩马达电流模拟|1204|148|335|120;" +
            "stdClust|转速保护|1204|276|335|100;" +
            "stdClust|电流监测|1204|384|335|150;" +
            "stdClust|缓存参数|1204|542|335|326;" +
            "stdClust|产品协议位监控|1547|0|335|270;" +
            "stdClust|台架产品软控|1547|278|335|232;" +
            "indArr|产品离散量动作记录|1547|518|327|350;" +
            "stdNum|ATS起动时间设置（s）|1204|874|240|44;" +
            "stdNum|计时（s）|1452|874|120|44;" +
            "stdBool|试验状态|1580|874|106|44;" +
            "stdNum|上电时刻|1694|874|140|44";

        // ---------------- 系统校准 ----------------
        // 原面板：左侧 4 个「信号量选择」按钮（AI/DI/AO/DO），右侧内容区 1048×504
        public static readonly string[] CalibTabs = { "AI", "DI", "AO", "DO" };
        public static readonly string[] CalibSel = { "模拟量输入", "离散量输入", "模拟量输出", "离散量输出" };

        public const string CalibRoot =
            "stdBool|加载校准系数|816|556|115|42;" +
            "stdBool|返回上一层|816|603|115|42;" +
            "stdBool|退出|946|556|115|42";

        public const string CalibAI =
            "stdClust|AI信号信息|4|2|800|50;" +
            "stdNum|采集值|10|120|140|26;" +
            "stdNum|标定值|196|120|140|26;" +
            "stdNum|实际值|10|200|140|26;" +
            "stdBool|AI添加采集与实际值|250|192|96|40;" +
            "stdString|原系数K|14|325|150|30;" +
            "stdString|原系数B|190|325|150|30;" +
            "stdString|新系数K|14|395|150|30;" +
            "stdString|新系数B|190|395|150|30;" +
            "stdBool|AI删除系数&表格|20|440|96|42;" +
            "stdBool|AI保存系数|128|440|96|42;" +
            "stdBool|AI线性拟合|236|440|96|42;" +
            "tableControl|AI线性拟合表|370|110|236|376;" +
            "stdGraph|AI线性拟合曲线|612|110|214|376";

        public const string CalibDI =
            "stdClust|DI信号信息|4|2|800|50;" +
            "stdBool|DI值|300|120|208|208";

        public const string CalibAO =
            "stdClust|AO信号信息|4|2|800|50;" +
            "stdNum|输出值[校准前]|10|120|130|26;" +
            "stdNum|实际值|176|120|130|26;" +
            "stdNum|输出值[校准后]|10|168|130|26;" +
            "stdBool|AO输出值[校准前]|10|212|100|34;" +
            "stdBool|AO添加输出与实际值|126|212|100|34;" +
            "stdBool|AO输出值[校准后]|242|212|100|34;" +
            "stdString|原系数K|14|325|150|30;" +
            "stdString|原系数B|190|325|150|30;" +
            "stdString|新系数K|14|395|150|30;" +
            "stdString|新系数B|190|395|150|30;" +
            // 三个按钮下移到 440 与 AI 页统一：原 420 会压住 y=395 高 28 的新系数输入框底部(423)，把框挤成细缝
            "stdBool|AO删除系数&表格|20|440|96|42;" +
            "stdBool|AO保存系数|128|440|96|42;" +
            "stdBool|AO线性拟合|236|440|96|42;" +
            "tableControl|AO线性拟合表|370|110|236|376;" +
            "stdGraph|AO线性拟合曲线|612|110|214|376";

        public const string CalibDO =
            "stdClust|DO信号信息|4|2|800|50;" +
            "stdBool|DO值|300|120|208|208";

    }

    // ============================================================
    // xControl 子面板内容填充（名称与原 VI 中 xControl 标题一致）
    // ============================================================
    internal static class Fillers
    {
        public static void FillRiu()
        {
            FillCmd("APSC运行命令字(1B)", "1B");
            FillCmd("APSC运行命令字(4C)", "4C");
            FillFault("APSC通讯故障字");
            FillFault("APSC通讯故障字(4C)");
            FillPlane("APSC飞机状态字");
            FillPlane("APSC飞机状态字(4C)");
            FillHead("APSC包头信息");
            FillHead("APSC包头信息(4C)");
            FillSend("RIU4B发送报文");
            FillSend("RIU4C发送报文");
            FillDateTime("年/月/日<RIU4B>", true);
            FillDateTime("时/分/秒<RIU4B>", false);
            FillAnalog("显示模拟量", 802, 524, false);
            FillAnalog("显示模拟量(4C)", 800, 524, true);
            FillCtrlAnalog("控制模拟量");
            FillCtrlAnalog("控制模拟量(4C)");
            FillValid("APSC有效字1", 8);
            FillValid("APSC有效字2", 16);
            FillValid("APSC有效字1(4C)", 8);
            FillValid("APSC有效字2(4C)", 16);
            HideX("读取APS系统及关键LRU");
            HideX("读取APS系统及关键LRU(4C)");
            HideX("设置APS系统及关键LRU");
            HideX("设置APS系统及关键LRU(4C)");
            FillBitGrid("APSC故障字(1B)", false);
            FillBitGrid("APSC故障字(4C)", false);
            FillBitGrid("APSC状态字(1B)", true);
            FillBitGrid("APSC状态字(4C)", true);
            FillTable("HMC码<4B>", "HMC码0数据包定义", new string[] { "ID", "字节号", "信号名称", "信息编码" });
            FillTable("HMC码<4C>", "HMC码1数据包定义", new string[] { "ID", "字节号", "信号名称", "信息编码" });
            FillTable("循环故障码(1B)<4B>", "循环故障码", new string[] { "ID", "故障编码", "故障索引", "故障名称" });
            FillTable("循环故障码(1B)<4C>", "循环故障码", new string[] { "ID", "故障编码", "故障索引", "故障名称" });
            FillTable("EVETN数据包(1B)<4B>", "EVENT数据包", new string[] { "ID", "信号定义", "值" });
            FillTable("EVETN数据包(1B)<4C>", "EVENT数据包", new string[] { "ID", "信号定义", "值" });
        }

        private static Panel Get(string label)
        {
            return Fp.GetX(label);
        }

        // 与参考图一致：每列 5 条实际命令，其余 7 行为「预留」
        private static readonly string[][] Cmd1B = new string[][] {
            new string[]{"读取APSC软件版本","读取IPU工作时间","读取EPU富油工作计次","读取进气门打开计次","读取左AMAD运行时间"},
            new string[]{"读取APSC硬件版本","读取IPU起动次数","读取右ATS起动计次","读取排气门打开计次","读取进气门标定参数"},
            new string[]{"读取APSC工作计时","读取EPU贫油工作计次","读取左ATS起动计次","读取右AMAD运行时间","读取排气门标定参数"}
        };

        private static void FillCmd(string label, string ver)
        {
            Panel p = Get(label);
            if (p == null) return;
            // 红色「调用状态」条：未下发前是中性灰，下发后用绿/红表示结果
            Label red = Ui.Label("调用状态<" + ver + ">：就绪", 2, 22, 200, 26);
            red.BackColor = Color.FromArgb(226, 232, 238);
            red.ForeColor = Ui.Text;
            red.TextAlign = ContentAlignment.MiddleCenter;
            red.Font = Ui.FB;
            p.Controls.Add(red);
            // 布尔命令位：圆形指示灯（绿=选中、灰=未选中），点击切换
            p.Controls.Add(BoolLamp("系统运行命令", 210, 22, 128, true));
            p.Controls.Add(BoolLamp("读取APS系统及关键LRU", 342, 22, 200, false));
            p.Controls.Add(BoolLamp("设置APS系统及关键LRU", 546, 22, 200, false));
            // 3 列 × 12 行：每列 5 条命令 + 7 条预留（与原界面一致，行内只有图标和文字）
            int rows = 12;
            int bw = (p.Width - 8) / 3 - 4;
            int rh = (p.Height - 56) / rows;
            if (rh > 30) rh = 30;
            for (int c = 0; c < 3; c++)
            {
                for (int r = 0; r < rows; r++)
                {
                    int x = 2 + c * (bw + 4);
                    int y = 56 + r * rh;
                    bool spare = r >= 5;
                    string txt = spare ? "预留" + (r - 4) : Cmd1B[c][r];
                    if (spare)
                    {
                        // 预留项不是可执行命令：灰色文字，不带灯
                        Label gray = Ui.Label(txt, x, y + 3, bw, Ui.LabelH);
                        gray.Font = Ui.FS;
                        gray.ForeColor = Color.FromArgb(150, 150, 150);
                        gray.TextAlign = ContentAlignment.MiddleCenter;
                        p.Controls.Add(gray);
                        continue;
                    }
                    // 命令项是布尔控件：圆形灯 + 完整名称，点击下发（执行时灯亮，0.8s 后熄灭）
                    LedButton lamp = new LedButton();
                    lamp.Round = true;
                    lamp.Location = new Point(x + 2, y + (rh - 18) / 2);
                    lamp.Size = new Size(18, 18);
                    lamp.BackColor = Ui.FpLedOff;
                    lamp.TabStop = false;
                    lamp.Cursor = Cursors.Hand;
                    p.Controls.Add(lamp);

                    Label name = Ui.Label(txt, x + 28, y + 2, bw - 30, Ui.LabelH);
                    name.BackColor = Color.Transparent;
                    name.Cursor = Cursors.Hand;
                    p.Controls.Add(name);

                    string nm = txt;
                    Label bar = red;
                    string ch = ver;
                    LedButton lit = lamp;
                    EventHandler fire = delegate
                    {
                        lit.On = true;
                        lit.BackColor = Ui.FpLedOn;
                        Timer off = new Timer();
                        off.Interval = 800;
                        off.Tick += delegate(object s2, EventArgs e2)
                        {
                            off.Stop();
                            lit.On = false;
                            lit.BackColor = Ui.FpLedOff;
                            off.Dispose();
                        };
                        off.Start();
                        CmdInvoke.Invoke(ch, nm, bar, ch);
                    };
                    lamp.Click += fire;
                    name.Click += fire;
                }
            }
        }

        private static void FillFault(string label)
        {
            Panel p = Get(label);
            if (p == null) return;
            string[] names = { "发送RIU4B数据报警", "发送RIU2B数据报警", "发送数据失败", "预留1", "预留2", "预留3", "预留4", "预留5" };
            FillLedRows(p, names);
        }

        private static void FillPlane(string label)
        {
            Panel p = Get(label);
            if (p == null) return;
            string[] names = { "地面", "发动机起动", "起动失败", "Spare", "Spare", "发动机冷运转", "Spare", "Spare" };
            FillLedRows(p, names);
        }

        // 灯 + 名称成行排布：行距按可用高度均分（16px 字高下不小于 24）
        private static void FillLedRows(Panel p, string[] names)
        {
            int pitch = (p.Height - 32) / Math.Max(1, names.Length);
            if (pitch > 30) pitch = 30;
            if (pitch < 24) pitch = 24;
            for (int i = 0; i < names.Length; i++)
            {
                int y = 24 + i * pitch;
                Button led = Ui.Led("", 6, y + (pitch - 18) / 2, 18, 18);
                led.BackColor = Ui.FpLedOff;
                p.Controls.Add(led);
                Label l = Ui.Label(names[i], 30, y, p.Width - 38, Ui.LabelH);
                p.Controls.Add(l);
            }
        }

        private static void FillHead(string label)
        {
            Panel p = Get(label);
            if (p == null) return;
            string[] names = { "统计数字", "帧长度字", "数据包标识", "帧计数反馈字", "系统工作模式反馈", "控制器工作模式反馈" };
            int cw = (p.Width - 12) / 6;
            for (int i = 0; i < names.Length; i++)
            {
                int x = 6 + i * cw;
                Label l = Ui.Label(names[i], x, 24, cw - 10, Ui.LabelH);
                l.Font = Ui.FS;
                p.Controls.Add(l);
                Label v = Ui.Value(names[i], x + 2, 46, cw - 16, Ui.ValueH, "");
                p.Controls.Add(v);
            }
        }

        // 年/月/日、时/分/秒 两组簇：三个数值框，每秒跟随系统时间
        // 簇标题已写明「年/月/日」「时/分/秒」，框内不再重复三个小标（原先标题与小标重复且数值框溢出簇底）
        private static void FillDateTime(string label, bool date)
        {
            Panel p = Get(label);
            if (p == null) return;
            int cw = (p.Width - 4) / 3;
            List<Label> vals = new List<Label>();
            for (int i = 0; i < 3; i++)
            {
                Label v = new Label();
                v.Location = new Point(2 + i * cw, 2);
                v.Size = new Size(cw - 6, Math.Max(22, p.Height - 6));
                v.Font = Ui.FV;
                v.ForeColor = Ui.Text;
                v.BackColor = Color.White;
                v.BorderStyle = BorderStyle.Fixed3D;
                v.TextAlign = ContentAlignment.MiddleCenter;
                v.UseCompatibleTextRendering = false;
                p.Controls.Add(v);
                vals.Add(v);
            }
            EventHandler tick = delegate
            {
                DateTime n = DateTime.Now;
                vals[0].Text = (date ? n.Year : n.Hour).ToString(date ? "0000" : "00");
                vals[1].Text = (date ? n.Month : n.Minute).ToString("00");
                vals[2].Text = (date ? n.Day : n.Second).ToString("00");
            };
            Timer t = new Timer();
            t.Interval = 1000;
            t.Tick += tick;
            tick(null, EventArgs.Empty);
            t.Start();
            p.Disposed += delegate { t.Stop(); t.Dispose(); };
        }

        // 布尔命令位：圆形灯 + 名称，点一下切换（绿=选中、灰=未选中）
        private static LedButton BoolLamp(string text, int x, int y, int w, bool on)
        {
            LedButton b = new LedButton();
            b.Round = true;
            b.Text = text;
            b.Font = new Font("Microsoft YaHei", 14.5f, FontStyle.Regular, GraphicsUnit.Pixel);
            b.Location = new Point(x, y);
            b.Size = new Size(w, 24);
            b.On = on;
            b.BackColor = Ui.Face;
            b.TabStop = false;
            b.Cursor = Cursors.Hand;
            b.Click += delegate { b.On = !b.On; };
            return b;
        }

        private static void FillSend(string label)
        {
            Panel p = Get(label);
            if (p == null) return;
            // 40 字节报文：表头写字节序号，下面一行显示十六进制内容（原先是「序号当数据行 + 一行 00」）
            DataGridView g = new DataGridView();
            g.Location = new Point(2, 22);
            g.Size = new Size(p.Width - 4, p.Height - 26);
            g.ReadOnly = true;
            g.AllowUserToAddRows = false;
            g.AllowUserToDeleteRows = false;
            g.AllowUserToResizeRows = false;
            g.AllowUserToResizeColumns = false;
            g.RowHeadersVisible = false;
            g.ColumnHeadersVisible = true;
            g.ColumnHeadersHeight = 22;
            g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            g.EnableHeadersVisualStyles = false;
            g.BackgroundColor = Color.White;
            g.BorderStyle = BorderStyle.None;
            g.ScrollBars = ScrollBars.None;
            g.RowTemplate.Height = 30;
            g.Font = Ui.FS;
            g.TabStop = false;
            g.DefaultCellStyle.Font = Ui.FS;
            g.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            g.DefaultCellStyle.BackColor = Color.White;
            g.DefaultCellStyle.ForeColor = Ui.Text;
            g.DefaultCellStyle.SelectionBackColor = Color.White;
            g.DefaultCellStyle.SelectionForeColor = Ui.Text;
            g.ColumnHeadersDefaultCellStyle.Font =
                new Font("Microsoft YaHei", 13f, FontStyle.Regular, GraphicsUnit.Pixel);
            g.ColumnHeadersDefaultCellStyle.BackColor = Ui.Head;
            g.ColumnHeadersDefaultCellStyle.ForeColor = Ui.Sub;
            g.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            g.ColumnHeadersDefaultCellStyle.SelectionBackColor = Ui.Head;
            g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            g.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.None;
            for (int i = 0; i < 40; i++)
            {
                DataGridViewTextBoxColumn col = new DataGridViewTextBoxColumn();
                col.HeaderText = i.ToString();
                col.FillWeight = 1f;
                col.MinimumWidth = 8;
                col.SortMode = DataGridViewColumnSortMode.NotSortable;
                col.Resizable = DataGridViewTriState.False;
                g.Columns.Add(col);
            }
            object[] cells = new object[40];
            for (int i = 0; i < 40; i++) cells[i] = "00";
            g.Rows.Add(cells);
            g.Name = label;
            p.Controls.Add(g);
        }

        private static readonly string[] AnalogNames = {
            "供电电压","输出电流","APU转速","进口温度","进口压力","冷却温度","燃油压力","燃油泵电流","排气温度","EPU转速",
            "EPU排压","EPU排温","滑油压力","滑油温度","转速积累","APU振动","右ATS转速","右AMAD振动","左ATS转速","左AMAD振动",
            "排气门控制","进气门位置","排气门位置","进气门%","排气门%","排气门流量","内部温度","左ATS电流","左供气监控","左回油监控",
            "右ATS电流","右回油监控","引气温度","引气压力","左ATS力矩","右ATS力矩","滑油泵电流","燃油泵转速","EPU进口温度","Spare"
        };

        // 模拟量量纲：先按「显示名称 → 协议信号名称」对表，再取数据库
        // 「协议信号解析定义表」的 单位 列；库里没有的才回退到 IO 配置表。
        private static readonly Dictionary<string, string> AnalogDbName = new Dictionary<string, string> {
            {"供电电压","APSC供电电压"}, {"输出电流","功率输出用电电流监测"},
            {"进口温度","APU进口温度"}, {"进口压力","APU进口压力"},
            {"冷却温度","冷端补偿温度"}, {"燃油泵电流","燃油泵电机母线电流"},
            {"排气温度","APU排气温度"}, {"EPU排压","EPU管路压力"}, {"EPU排温","EPU排气温度"},
            {"排气门控制","排气门控制脉宽"}, {"进气门位置","进气门实际位置"},
            {"排气门位置","排气门实际位置"}, {"进气门%","进气门百分比位置"},
            {"排气门%","排气门百分比位置"}, {"内部温度","APSC内部温度"},
            {"左ATS电流","左ATS引气控制阀伺服阀电流"}, {"右ATS电流","右ATS引气控制阀伺服阀电流"},
            {"左ATS力矩","左ATS引气控制伺服阀电流"}, {"右ATS力矩","右ATS引气控制伺服阀电流"},
            {"引气温度","APU引气温度"}, {"引气压力","APU引气压力"},
            {"滑油泵电流","滑油泵电机母线电流"}, {"燃油泵转速","燃油泵电机实际转速"},
            {"EPU进口温度","APGU进口温度"}, {"左供气监控","左ATS引气伺服位置反馈"},
            {"左回油监控","左ATS引气伺服位置反馈"}, {"右回油监控","右ATS引气伺服位置反馈"}
        };

        private static Dictionary<string, string> dbUnits;
        private static readonly Dictionary<string, string> csvUnits = new Dictionary<string, string>();

        private static string DbUnit(string name)
        {
            // 单位优先取用户可在 Access 直接编辑的分表（RiuProtocol 已从分表载入），
            // 分表不可用时才回退到启动时载入的合并表，保证改分表后重启即生效。
            if (dbUnits == null)
            {
                dbUnits = new Dictionary<string, string>();
                if (RiuProtocol.Loaded)
                {
                    foreach (RiuField f in RiuProtocol.Fields)
                    {
                        string n = (f.Name ?? "").Trim();
                        string u = (f.Unit ?? "").Trim();
                        if (n.Length == 0 || u.Length == 0 || dbUnits.ContainsKey(n)) continue;
                        if (string.Equals(u, "Kpa", StringComparison.OrdinalIgnoreCase)) u = "kPa";
                        dbUnits[n] = u;
                    }
                }
                if (dbUnits.Count == 0)
                {
                    DataTable t = App.Table("协议信号解析定义表");
                    if (t != null)
                        foreach (DataRow r in t.Rows)
                        {
                            string n = Convert.ToString(r["信号名称"]).Trim();
                            string u = Convert.ToString(r["单位"]).Trim();
                            if (n.Length == 0 || u.Length == 0 || dbUnits.ContainsKey(n)) continue;
                            if (string.Equals(u, "Kpa", StringComparison.OrdinalIgnoreCase)) u = "kPa";
                            dbUnits[n] = u;
                        }
                }
            }
            string unit;
            return dbUnits.TryGetValue(name, out unit) ? unit : "";
        }

        private static string UnitOf(string name)
        {
            string key;
            string u = DbUnit(AnalogDbName.TryGetValue(name, out key) ? key : name);
            if (u.Length == 0)
            {
                if (csvUnits.Count == 0)
                    foreach (SignalDef d in IoConfig.Ai)
                        if (d.Name != null && !csvUnits.ContainsKey(d.Name)) csvUnits[d.Name] = d.Unit;
                if (!csvUnits.TryGetValue(name, out u)) u = "";
            }
            if (u == null || u == "/" || u == "无") return "";
            return (u.Length > 0 && u[0] < 128 && char.IsLetter(u[0])) ? " " + u : u;
        }

        private static void FillAnalog(string label, int w, int h, bool is4C)
        {
            Panel p = Get(label);
            if (p == null) return;
            // 40 路分 4 列 × 10 行：每格「名称 + 数值框」上下排，格内左右各留 6px，列间留 18px
            int cw = (w - 16) / 4;
            int rh = (h - 26) / 10;
            if (rh > 56) rh = 56;
            for (int c = 0; c < 4; c++)
            {
                for (int r = 0; r < 10; r++)
                {
                    int i = c * 10 + r;
                    if (i >= AnalogNames.Length) break;
                    string nm = AnalogNames[i];
                    int x = 8 + c * cw;
                    int y = 26 + r * rh;
                    Label l = Ui.Label(nm, x + 4, y, cw - 14, Ui.LabelH);
                    l.Font = Ui.F;
                    p.Controls.Add(l);
                    Label v = Ui.Value(nm + (is4C ? "(4C)" : ""), x + 8, y + 25, cw - 26, Ui.ValueH, UnitOf(nm));
                    p.Controls.Add(v);
                }
            }
        }

        private static readonly string[] CtrlNames = {
            "左ATS引气伺服阀指令","右ATS引气伺服阀指令","进气门指令","排气门指令","电压设置","点火器控制","防喘阀控制","燃油电磁阀控制"
        };

        private static void FillCtrlAnalog(string label)
        {
            Panel p = Get(label);
            if (p == null) return;
            int rh = 28;
            for (int i = 0; i < CtrlNames.Length; i++)
            {
                int y = 24 + i * rh;
                if (y + 24 > p.Height) break;
                Label l = Ui.Label(CtrlNames[i], 6, y, p.Width - 130, Ui.LabelH);
                p.Controls.Add(l);
                Label v = Ui.Value(CtrlNames[i], p.Width - 120, y, 108, Ui.ValueH, "");
                p.Controls.Add(v);
            }
        }

        private static void FillValid(string label, int start)
        {
            Panel p = Get(label);
            if (p == null) return;
            for (int i = 0; i < 8; i++)
            {
                int y = 24 + i * 26;
                Button led = Ui.Led("", 6, y + 2, 18, 18);
                led.BackColor = Ui.FpLedOff;
                p.Controls.Add(led);
                Label l = Ui.Label("有效位" + (start + i), 30, y, p.Width - 38, Ui.LabelH);
                p.Controls.Add(l);
            }
        }

        // 原界面中这两个 xControl 只呈现为命令区顶部的复选框，不显示独立面板
        private static void HideX(string label)
        {
            Panel p = Get(label);
            if (p != null) p.Visible = false;
        }

        // 故障字/状态字的位名称：原 XControl 的布尔数组分别是 136 / 96 位，
        // 名称取「协议信号解析定义表」中 MsgID=100（APSC 1B）的同序定义。
        private static string[] BitNames(string device, int expect)
        {
            List<string> l = new List<string>();
            // 优先取用户可编辑分表（RiuProtocol.Loaded 时 Fields 已来自分表），
            // 未加载或为空再回退合并表、CSV。
            if (RiuProtocol.Loaded)
                foreach (RiuField f in RiuProtocol.Fields)
                {
                    if ((f.Device ?? "").Trim() != device || f.MsgId != 100) continue;
                    string n = (f.Name ?? "").Trim();
                    if (n.Length > 0) l.Add(n);
                }
            if (l.Count == 0)
            {
                System.Data.DataTable t = App.Table("协议信号解析定义表");
                if (t != null && t.Columns.Contains("所属设备") && t.Columns.Contains("MsgID"))
                {
                    foreach (System.Data.DataRow r in t.Rows)
                    {
                        if (Convert.ToString(r["所属设备"]).Trim() != device) continue;
                        if (Convert.ToString(r["MsgID"]).Trim() != "100") continue;
                        string n = Convert.ToString(r["信号名称"]).Trim();
                        if (n.Length > 0) l.Add(n);
                    }
                }
            }
            if (l.Count == 0)
            {
                string p = System.IO.Path.Combine(App.ExeDir, "15_协议信号解析定义表_全量.csv");
                if (System.IO.File.Exists(p))
                {
                    string[] lines = System.IO.File.ReadAllLines(p, System.Text.Encoding.UTF8);
                    for (int i = 1; i < lines.Length; i++)
                    {
                        string[] f = CsvUtil.SplitLine(lines[i]);
                        if (f.Length < 12) continue;
                        if (CsvUtil.S(f, 11) != device || CsvUtil.S(f, 3) != "100") continue;
                        string n = CsvUtil.S(f, 4);
                        if (n.Length > 0) l.Add(n);
                    }
                }
            }
            if (l.Count > expect) l.RemoveRange(expect, l.Count - expect);
            return l.ToArray();
        }

        private static string[] Faults()
        {
            string[] names = BitNames("故障字", 136);
            if (names.Length > 0) return names;
            List<string> l = new List<string>();
            System.Data.DataTable t = App.Table("循环故障码");
            if (t != null)
                foreach (System.Data.DataRow r in t.Rows)
                {
                    string n = Convert.ToString(r["故障名称"]);
                    if (n.Length > 0 && n != "备用") l.Add(n);
                }
            if (l.Count == 0)
                for (int i = 0; i < 136; i++) l.Add("故障位" + i);
            return l.ToArray();
        }

        private static string[] States()
        {
            string[] real = BitNames("状态字", 96);
            if (real.Length > 0) return real;
            string[] s = {
                "上电自检通过","APU起动中","进/排气门打开中","燃油泵电机维护测试中","备份","进/排气门关闭中","APU点火器打开","APU防喘阀打开",
                "滑油泵电机起动","燃油泵电机起动","排气门未标定","滑油电机控制模式","辅助动力开关-开","模式选择开关-工作模式","辅助动力自动起动","环控使用APU引气需求",
                "APU假起动","70%混合","收到进/排气装置维护命令","备份","总线-地面","备份","总线-地面","Spare21",
                "APU运行","50%混合运行中","进/排气门维护中","APU停车中","备份","停止系统维护中","APU燃油电磁阀打开","APU起动燃油泄放阀打开",
                "左ATS引气关断阀打开","进气门电机控制","进气门未到关门位置","燃油电机控制模式","辅助动力开关-关","HMC码数据包标识位1","辅助动力自动停车","GMP起动APU",
                "APU冷运转","85%混合运行中","滑油泵电机维护测试中","备份","备份","APU超出工作包线","起动电机起动","环控引气控制阀全关"
            };
            return s;
        }

        private static void FillBitGrid(string label, bool statePage)
        {
            Panel p = Get(label);
            if (p == null) return;
            string[] names = statePage ? States() : Faults();
            // 列数按实际位数算（故障字 136 位 → 5 列，状态字 96 位 → 3 列），整页铺满
            int rows = 32;
            int cols = (names.Length + rows - 1) / rows;
            if (cols < 1) cols = 1;
            int cw = (p.Width - 10) / cols;
            int rh = (p.Height - 30) / rows;
            if (rh > 28) rh = 28;
            if (rh < 22) rh = 22;
            for (int c = 0; c < cols; c++)
            {
                for (int r = 0; r < rows; r++)
                {
                    int idx = c * rows + r;
                    if (idx >= names.Length) continue;
                    int x = 6 + c * cw;
                    int y = 24 + r * rh;
                    if (y + 22 > p.Height) break;
                    Button led = Ui.Led("", x, y + 3, 16, 16);
                    led.BackColor = Ui.FpLedOff;
                    p.Controls.Add(led);
                    Label l = Ui.Label(names[idx], x + 22, y, cw - 26, Ui.LabelH);
                    l.Font = Ui.FS;
                    p.Controls.Add(l);
                }
            }
        }

        private static void FillTable(string label, string tableName, string[] cols)
        {
            Panel p = Get(label);
            if (p == null) return;
            DataGridView g = new DataGridView();
            g.Location = new Point(2, 24);
            g.Size = new Size(p.Width - 4, p.Height - 26);
            g.ReadOnly = true;
            g.AllowUserToAddRows = false;
            g.RowHeadersVisible = false;
            g.Font = Ui.F;
            g.BackgroundColor = Color.White;
            Fp.StyleGrid(g);
            for (int i = 0; i < cols.Length; i++) g.Columns.Add("c" + i, cols[i]);
            System.Data.DataTable t = App.Table(tableName);
            if (t != null)
            {
                foreach (System.Data.DataRow r in t.Rows)
                {
                    object[] vals = new object[cols.Length];
                    for (int i = 0; i < cols.Length; i++)
                        vals[i] = t.Columns.Contains(cols[i]) ? r[cols[i]] : "";
                    g.Rows.Add(vals);
                }
            }
            int total = g.Width - 20;
            // 按列内容分配宽度：索引/字节号窄、名称宽，避免名称被截成「…」
            int[] wts;
            if (cols.Length == 3) wts = new int[] { 8, 64, 28 };
            else if (cols.Length == 4)
            {
                bool hmc = "字节号".Equals(cols[1]);
                wts = hmc ? new int[] { 6, 12, 42, 40 } : new int[] { 6, 24, 12, 58 };
            }
            else wts = new int[] { 10, 60, 30 };
            for (int i = 0; i < cols.Length && i < wts.Length; i++)
                g.Columns[i].Width = total * wts[i] / 100;
            p.Controls.Add(g);
        }
    }

    // ============================================================
    // RIU 总线主界面（11 个页签，坐标与原 VI 完全一致）
    // ============================================================
    public class RiuMainPanel : Panel
    {
        private long lastVersion = 0;
        // 界面核对用：启动时直接切到指定子页（--rtab=页号，--rsub=内层子页号）
        public static int StartTab = 0;
        public static int StartSub = 0;
        private TabControl tabs;
        private TextBox evtBox;
        private int lastEvtLen = -1;

        public RiuMainPanel()
        {
            this.BackColor = Ui.FpBg;
            Fp.ClearRegistries();
            this.Size = new Size(1920, 986);
            this.BackColor = Ui.Face;
            Fp.Title(this, "产品运转测控", 18f, 2, Ui.Nav);
            Build();
            if (StartTab > 0 && StartTab < tabs.TabPages.Count)
                tabs.SelectedIndex = StartTab;
            if (StartSub > 0)
            {
                int pi = (StartTab > 0 && StartTab < tabs.TabPages.Count) ? StartTab : 0;
                foreach (Control c in tabs.TabPages[pi].Controls)
                {
                    TabControl sub = c as TabControl;
                    if (sub != null && StartSub < sub.TabPages.Count) { sub.SelectedIndex = StartSub; break; }
                }
            }
        }

        private void Build()
        {
            Fp.Render(this, Spec.RiuRoot);
            // 试验状态灯压在顶栏 24px 内，状态文字直接写在灯上
            Button testLed = Find<Button>(this, "试 验 状 态");
            if (testLed != null)
            {
                // 试验状态灯整个落在顶栏 25px 内（页签条从 y=26 起），不再压住页签上沿
                testLed.Bounds = new Rectangle(1500, 0, 140, 25);
                SetLedCaption(testLed, "未开始试验");
                // 原工程里「试验状态」是布尔控件（Value Change 事件 → StartLog/StopLog），
                // 不是纯指示灯，所以这里可以点击启停试验
                testLed.Cursor = Cursors.Hand;
                testLed.Click += delegate { TestSession.Toggle(); };
            }

            tabs = new TabControl();
            tabs.Location = new Point(8, 26);
            tabs.Size = new Size(1682, 948);
            tabs.Font = Ui.FS;
            // 页签等分整个标签条，避免最后一个页签被挤到滚动箭头里
            int itemW = (tabs.Width - 10) / Spec.RiuTabs.Length - 6;
            if (itemW < 80) itemW = 80;
            this.Controls.Add(tabs);

            for (int i = 0; i < Spec.RiuTabs.Length; i++)
            {
                TabPage pg = new TabPage(Spec.RiuTabs[i]);
                pg.BackColor = Ui.Face;
                pg.Padding = new Padding(0);
                tabs.TabPages.Add(pg);
            }
            // 页签加完后再设固定尺寸，否则 WinForms 会按内容重算宽度导致溢出
            Fp.StyleTabs(tabs, itemW, Ui.TabH);

            Fp.Render(tabs.TabPages[0], Spec.RiuP0);
            // 底栏按「时间 | 附加数据段+发送 | 供电 | 确认字」分组，用细分隔线切开
            Sep(tabs.TabPages[0], 492, 852);
            Sep(tabs.TabPages[0], 726, 852);
            Sep(tabs.TabPages[0], 1292, 852);
            BuildSubTab(tabs.TabPages[0], 806, 78, 861, 592, false);

            FpX(tabs.TabPages[1], "APSC故障字(1B)", 13, 46, 1657, 862);
            FpX(tabs.TabPages[2], "APSC状态字(1B)", 17, 46, 1657, 862);
            FpX(tabs.TabPages[3], "HMC码<4B>", 20, 46, 1657, 862);

            Fp.Render(tabs.TabPages[4], Spec.RiuP4);
            Sep(tabs.TabPages[4], 162, 852);
            Sep(tabs.TabPages[4], 232, 852);
            BuildSubTab(tabs.TabPages[4], 811, 78, 839, 592, true);

            FpX(tabs.TabPages[5], "APSC故障字(4C)", 14, 46, 1656, 862);
            FpX(tabs.TabPages[6], "APSC状态字(4C)", 17, 46, 1656, 862);
            FpX(tabs.TabPages[7], "HMC码<4C>", 17, 46, 1657, 862);

            FpX(tabs.TabPages[8], "循环故障码(1B)<4C>", 861, 46, 769, 862);
            FpX(tabs.TabPages[8], "循环故障码(1B)<4B>", 42, 46, 769, 862);
            FpX(tabs.TabPages[9], "EVETN数据包(1B)<4C>", 861, 46, 769, 862);
            FpX(tabs.TabPages[9], "EVETN数据包(1B)<4B>", 59, 46, 769, 862);

            TabPage pm = tabs.TabPages[10];
            Fp.Render(pm, "stdClust|电机参数显示|60|40|435|470;stdClust|电机参数设置|700|40|367|392");

            Fillers.FillRiu();
            HookButtons();
        }

        private void FpX(Control page, string label, int x, int y, int w, int h)
        {
            Control c = Fp.Make(new FpItem("xControl", label, x, y, w, h));
            page.Controls.Add(c);
        }

        private static void Sep(Control pg, int x, int y)
        {
            Panel p = new Panel();
            p.BackColor = Ui.Sh2;
            p.SetBounds(x, y, 1, 58);
            pg.Controls.Add(p);
        }

        private void BuildSubTab(Control page, int x, int y, int w, int h, bool is4C)
        {
            TabControl sub = new TabControl();
            sub.Location = new Point(x, y);
            sub.Size = new Size(w, h);
            sub.Font = Ui.FS;
            page.Controls.Add(sub);
            TabPage a = new TabPage("APSC上传模拟量");
            a.BackColor = Ui.Face;
            sub.TabPages.Add(a);
            TabPage b = new TabPage("发送参数");
            b.BackColor = Ui.Face;
            sub.TabPages.Add(b);
            Fp.StyleTabs(sub, 140, 28);
            if (is4C)
            {
                a.Controls.Add(Fp.Make(new FpItem("xControl", "显示模拟量(4C)", 5, 36, 800, 520)));
                Fp.Render(b, Spec.RiuP4Tab1);
            }
            else
            {
                a.Controls.Add(Fp.Make(new FpItem("xControl", "显示模拟量", 5, 36, 802, 520)));
                Fp.Render(b, Spec.RiuP0Tab1);
            }
            sub.SendToBack();
        }

        private void HookButtons()
        {
            Button quit = FindLed("退出");
            if (quit != null) quit.Click += delegate { if (this.FindForm() != null) this.FindForm().Close(); };

            Button send4b = FindLed("发送<RIU4B>");
            if (send4b != null) send4b.Click += delegate { SendFrame("1B", "RIU4B发送报文"); };
            Button send4c = FindLed("发送<RIU4C>");
            if (send4c != null) send4c.Click += delegate { SendFrame("4C", "RIU4C发送报文"); };

            HookPower();
            HookParamShow();
        }

        // 发送<RIU4B/4C>：按当前协议发送帧（发报文号来自协议版本规则表）组帧 ->
        //   自动填包头/帧计数/帧长度/时/分/秒/年/月/日/校验和（与原 LabVIEW 下发链一致），
        //   其余字段取 VarBus 当前值（命令按钮/人工设定写入的全局量）-> 填报文表 -> 实时模式走串口
        private void SendFrame(string channel, string gridName)
        {
            Dictionary<string, double> vals = new Dictionary<string, double>();
            int txId = RiuProtocol.TxMsgId();
            if (txId > 0)
            {
                List<RiuField> fl = RiuProtocol.FieldsOf(txId);
                for (int i = 0; i < fl.Count; i++)
                {
                    string n = fl[i].Name;
                    // 自动字段与保留字段不取值（BuildTx 内部自动填）
                    if (n == "校验和1" || n == "校验和2" || n == "保留字") continue;
                    if (n.StartsWith("包头", StringComparison.Ordinal)) continue;
                    if (n.IndexOf("帧计数", StringComparison.Ordinal) >= 0) continue;
                    if (n.IndexOf("帧长度", StringComparison.Ordinal) >= 0) continue;
                    if (n == "日" || n == "日-1" || n == "月" || n == "月-1" || n == "年" || n == "年-1" ||
                        n.StartsWith("年（", StringComparison.Ordinal) || n.StartsWith("年(", StringComparison.Ordinal) ||
                        n == "时/分/秒" || n == "时分秒" || n == "时分秒-1") continue;
                    double v;
                    if ((n == "APSC运行命令1" || n == "APSC运行命令字1") &&
                        VarBus.TryGetDouble("系统运行命令", out v)) { vals[n] = v; continue; }
                    if (VarBus.TryGetDouble(n, out v)) vals[n] = v;
                }
            }
            byte[] frame = RiuProtocol.BuildTx(vals);
            CmdInvoke.ShowFrame(gridName, frame);
            if (frame != null && frame.Length > 0 && txId > 0) RiuProtocol.Decode(txId, frame);
            if (!App.SimulateMode)
            {
                SerialLink link = (channel == "4C") ? Devices.Riu4C : Devices.Riu4B;
                if (link != null) { string m; link.Write(frame, frame == null ? 0 : frame.Length, out m); }
            }
            Label st = FindStatusLabel(channel);
            if (st != null)
            {
                st.Text = "调用状态<" + channel + ">：发送报文 " + (frame == null ? 0 : frame.Length) + " 字节";
                st.BackColor = CmdInvoke.OkGreen;
            }
            App.Log("发送<RIU4B/4C>（" + channel + "）：" + (frame == null ? 0 : frame.Length) + " 字节（发报文号 " + txId + "）");
        }

        private Label FindStatusLabel(string channel)
        {
            return FindLabel(this, "调用状态<" + channel + ">");
        }

        private static Label FindLabel(Control root, string text)
        {
            foreach (Control c in root.Controls)
            {
                Label l = c as Label;
                if (l != null && l.Text == text) return l;
                Label d = FindLabel(c, text);
                if (d != null) return d;
            }
            return null;
        }

        // 「电压设置」在 Fp.Num 里已做成可输入框，这里只保留电源开关。
        // 原工程 RIU 主界面：APSC电源 布尔按钮双态文字「APSC上电/APSC下电」，
        // Value Change → 电源按钮交互.vi（先确认 → 取消回写按钮+状态栏；确认 → 28V 上下电）。
        private Button powerBtn;
        private Button paramLed;
        private Form sideWin;
        private void HookPower()
        {
            Button p = FindLed("APSC电源");
            if (p == null) return;
            powerBtn = p;
            p.Cursor = Cursors.Hand;
            double d;
            if (!VarBus.TryGetDouble("电压设置", out d))
                VarBus.Set("电压设置", Devices.Power.SetVoltage, "V", "人工设定");
            SyncPowerButton();
            p.Click += delegate
            {
                ApscPowerFlow.Toggle(
                    delegate(string q) { return ApscPowerFlow.Confirm(this, q); },
                    delegate(string m) { SetSystemState(m); },
                    delegate { SyncPowerButton(); });
            };
        }

        // APSC 电源按钮：文字/底色与 Devices.Power.Output 同步（True=APSC下电 亮灯）
        private void SyncPowerButton()
        {
            if (powerBtn == null || powerBtn.IsDisposed) return;
            bool on = Devices.Power.Output;
            string cap = ApscPowerFlow.PowerCaption(on);
            if (powerBtn.Text != cap) powerBtn.Text = cap;
            Color bg = on ? Ui.FpLedOn : Ui.FpLedOff;
            if (powerBtn.BackColor != bg) powerBtn.BackColor = bg;
            powerBtn.ForeColor = on ? Color.White : Ui.Text;
        }

        // 原 RIU 主界面「APSC参数显示」按钮：双态文字 APSC参数列表 / APSC曲线，
        // Value Change → 状态栏文案 + 切到副屏窗口（产品参数监控.vi / 产品参数曲线.vi）
        private void HookParamShow()
        {
            paramLed = FindLed("APSC参数显示");
            if (paramLed == null) return;
            paramLed.Cursor = Cursors.Hand;
            SyncParamCaption();
            paramLed.Click += delegate
            {
                bool on;
                VarBus.TryGetBool("APSC参数显示", out on);
                bool next = !on;
                VarBus.Set("APSC参数显示", next);
                SyncParamCaption();
                ShowSidePanel(next);
                string msg = next ? "用户切换副屏至产品参数列表显示界面" : "用户切换至副屏APSC曲线显示界面";
                SetSystemState(msg);
                App.Log("APSC参数显示：" + msg);
            };
        }

        private void SyncParamCaption()
        {
            if (paramLed == null || paramLed.IsDisposed) return;
            bool on;
            VarBus.TryGetBool("APSC参数显示", out on);
            string cap = ApscPowerFlow.ParamCaption(on);
            if (paramLed.Text != cap) paramLed.Text = cap;
        }

        private void ShowSidePanel(bool listMode)
        {
            try
            {
                Control panel = listMode ? (Control)new MonitorPanel() : new CurveFaithfulPanel();
                PanelWindow w = new PanelWindow(listMode ? "产品参数监控" : "产品参数曲线", panel);
                Screen[] ss = Screen.AllScreens;
                Screen sec = ss.Length > 1 ? (ss[0].Primary ? ss[1] : ss[0]) : null;
                if (sec != null)
                {
                    w.StartPosition = FormStartPosition.Manual;
                    w.WindowState = FormWindowState.Normal;
                    w.Bounds = sec.WorkingArea;
                    w.WindowState = FormWindowState.Maximized;
                }
                PanelWindow old = sideWin as PanelWindow;
                w.FormClosed += delegate { if (ReferenceEquals(w, sideWin)) sideWin = null; };
                w.Show(this.FindForm());
                if (old != null && !old.IsDisposed) { try { old.Close(); } catch { } }
                sideWin = w;
            }
            catch (Exception ex) { App.CrashLog("APSC参数显示窗口异常", ex); }
        }

        private void SetSystemState(string msg)
        {
            ApscPowerFlow.NotifyStatus(this, msg);
            App.Log("状态栏：" + msg);
        }

        private Button FindLed(string key)
        {
            return Find<Button>(this, key);
        }

        // LED 按钮文字（Fp.Led 已把名称写在按钮 Text 上）
        private static void SetLedCaption(Button led, string text)
        {
            led.Text = text;
        }

        private static T Find<T>(Control root, string key) where T : Control
        {
            foreach (Control c in root.Controls)
            {
                if (c is T && key.Equals(c.Tag)) return (T)c;
                T r = Find<T>(c, key);
                if (r != null) return r;
            }
            return null;
        }

        public void RefreshValues()
        {
            UpdateEventBox();
            SyncPowerButton();
            SyncParamCaption();
            long v = VarBus.TotalVersion;
            if (v == lastVersion) return;
            lastVersion = v;
            Ui.BindTree(this);

            bool on;
            if (VarBus.TryGetBool("试验状态", out on))
            {
                Button led = Find<Button>(this, "试 验 状 态");
                if (led != null)
                {
                    led.BackColor = on ? Ui.FpLedOn : Ui.FpLedOff;
                    led.ForeColor = on ? Color.White : Ui.Text;
                    SetLedCaption(led, on ? "试验中" : "未开始试验");
                }
            }
        }

        // 运行日志：取运行日志（App.InitLog）末尾若干行，右列三块各自都有内容，不再留大片空白
        private void UpdateEventBox()
        {
            if (evtBox == null || evtBox.IsDisposed) evtBox = FindByName(this, "运行日志") as TextBox;
            if (evtBox == null) return;
            string all = App.InitLog;
            if (all == null || all.Length == lastEvtLen) return;
            lastEvtLen = all.Length;
            string[] lines = all.Replace("\r\n", "\n").Split('\n');
            List<string> keep = new List<string>();
            for (int i = Math.Max(0, lines.Length - 40); i < lines.Length; i++)
                if (lines[i].Trim().Length > 0) keep.Add(lines[i]);
            evtBox.Text = string.Join("\r\n", keep.ToArray());
            evtBox.SelectionStart = evtBox.Text.Length;
            evtBox.ScrollToCaret();
        }

        private static Control FindByName(Control root, string name)
        {
            foreach (Control c in root.Controls)
            {
                if (name.Equals(c.Name)) return c;
                Control r = FindByName(c, name);
                if (r != null) return r;
            }
            return null;
        }
    }

    // ============================================================
    // 产品电接口参数监控：下发到板卡（DO）链路
    //
    // 原 产品参数监控.vi 逐事件帧核对（data/digest/lvkit_raw/monitor.txt）：
    //   1) 「台架产品软控」Value Change：
    //        台架产品软控.Controls[] 取索引 20 长度 10 的 10 个布尔控件
    //        → Lv2g TestResource → Test Resource SysType Sifts(产品指令软控)
    //        → 逐路 Action Data(APSC).vi(信号类型=5 Write DO)
    //        对应 DOctl017..025（04/01 表产品指令软控 9 条）；第 10 路关线圈-软件
    //        DOctl026 在 00_信号总表归产品指令软控、在 04/01 表归台架信号控制。
    //   2) 「强制关闭-软件」Value Change → DOctl020（独立事件帧，重复写一次）。
    //   3) 「左/右ATS台架控制」「左/右ATS保护切断」Value Change → DOctl027/028/029/030。
    //   4) Timeout 帧：控制器上电 由 True→False 时把 强制关闭-软件 / 右ATS保护切断 /
    //        左ATS保护切断 以 Value (Signaling)=False 写回 → 触发上面事件写 DO=0。
    //   5) Timeout 第 6 拍（每 5 拍一次）：产品协议位状态监控buffer.vi(Action=Get)
    //        → 组合逻辑扩充输出 自动 / 保护性停车 → 控制器上电 为真时 Action Data
    //        (信号类型=5 Write DO) 写 DOctl002（自动）/ DOctl014（保护性停车）。
    //   6) Timeout 帧第 2 拍急停/超限：阈值 math007/math008=107.0（左/右ATS转速%），
    //        上电 5s 后上升沿触发：≥107 → 左/右ATS保护切断=True + 日志；
    //        >107 → 强制关闭-软件=True + 日志「急停触发强制关闭！！」（C# MonitorDo.TickOverspeed）。
    //   原工程未启用（未用）：
    //        · 左/右ATS力矩马达控制电流（mA）→ 光盾 0x10 写 位于 Disable Structure 的
    //          Disabled 分支，原现场未启用（C# 已在 §48 按原帧接通）；
    //        · DOctl015/016/031/032 在 08_IO配置汇总.csv 可见=保存=N（备用 N/C）；
    //        · 产品协议位状态监控buffer 的 扩充输出 只有 DOctl002/DOctl014 两路。
    //
    // C# 落地：原工程 Action Data(APSC) 把 DO 写到板卡输出缓冲；本工程没有独立
    // DO 板卡驱动，这里把 DO 写缓冲落到 VarBus（键 = 信号名称 / 信号ID / DO.<ID>），
    // 并在 IoConfig.Simulate 中跳过已下发的 DO，避免模拟采集把命令覆盖掉。
    // ============================================================
    internal static class MonitorDo
    {
        // 面板「台架产品软控」10 个开关（按 00_信号总表 产品指令软控 10 条 + 08 配置顺序）
        public static readonly string[] SoftNames = {
            "手动-软件","关-软件","地面气源-软件","强制关闭-软件","轮载信号-软件",
            "识别信号0-软件","识别信号1-软件","识别信号2-软件","振动选择-软件","关线圈-软件"
        };
        public static readonly string[] SoftIds = {
            "DOctl017","DOctl018","DOctl019","DOctl020","DOctl021",
            "DOctl022","DOctl023","DOctl024","DOctl025","DOctl026"
        };
        // ATS阀控制 4 个下发布尔：左台架控制 / 右台架控制 / 左保护切断 / 右保护切断
        public static readonly string[] AtsIds = { "DOctl027", "DOctl028", "DOctl029", "DOctl030" };
        public static readonly string[] AtsNames = {
            "左ATS台架控制","右ATS台架控制","左ATS保护切断","右ATS保护切断"
        };

        private static readonly Dictionary<string, bool> State =
            new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
        private static readonly object Sync = new object();
        public static int WriteCount;
        public static string LastWrite = "";

        // 原 上位机程序\采集控制\TCP Send(The).vi「Writing」状态：
        //   Action Data(APSC) Action=<Write DO> → Bundle(AO Out, DO Out) → PackMsg(CmdType=3 CtrlOut)
        //   → 每 100ms 全量下发；下位机 采集控制.vi → DO批量输出.vi（bool[32] → 每 8 路一个 U8 → DAQmx）
        //   下位机 AO Config.csv 只有表头（0 路），故 Data = AO长度(0) + DO长度(32) + 32 字节，共 40 字节。
        private static readonly bool[] DoStates = new bool[32];
        private static bool ctrlOutDirty = true;
        private static DateTime lastCtrlOut = DateTime.MinValue;
        public static int CtrlOutCount;
        public static string LastCtrlOut = "";

        public static SignalDef Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < IoConfig.Do.Count; i++)
                if (string.Equals(IoConfig.Do[i].SignalId, id, StringComparison.OrdinalIgnoreCase))
                    return IoConfig.Do[i];
            return null;
        }

        public static bool HasCommand(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            lock (Sync) return State.ContainsKey(id);
        }

        public static bool TryState(string id, out bool on)
        {
            on = false;
            if (string.IsNullOrEmpty(id)) return false;
            lock (Sync) return State.TryGetValue(id, out on);
        }

        public static bool Write(string id, bool on, string source, bool quietWhenSame, out string msg)
        {
            SignalDef s = Find(id);
            if (s == null)
            {
                msg = "未找到 DO 通道 " + id + "（08_IO配置汇总.csv）";
                App.Log("DO写失败：" + msg);
                return false;
            }
            string logMsg;
            lock (Sync)
            {
                bool old;
                bool had = State.TryGetValue(id, out old);
                if (had && old == on && quietWhenSame)
                {
                    msg = id + " " + s.Name + "=" + (on ? "1" : "0") + "（未变化）";
                    return true;
                }
                State[id] = on;
                // 同步 32 路 DO 下发镜像（按 08 表信号ID 对应下位机 DO Config.csv 的 32 通道）
                for (int k = 0; k < IoConfig.Do.Count && k < DoStates.Length; k++)
                {
                    if (string.Equals(IoConfig.Do[k].SignalId, id, StringComparison.OrdinalIgnoreCase))
                    {
                        DoStates[k] = on;
                        ctrlOutDirty = true;
                        break;
                    }
                }
                WriteCount++;
                LastWrite = id + " " + s.Name + " = " + (on ? "1" : "0");
                VarBus.Set("DO." + id, on, "bool", "DO输出");
                VarBus.Set(id, on, "bool", "DO输出");
                if (!string.IsNullOrEmpty(s.Name)) VarBus.Set(s.Name, on, "bool", "DO输出");
                if (!string.IsNullOrEmpty(s.ParamName)) VarBus.Set(s.ParamName, on, "bool", "DO输出");
                VarBus.Set("DO.最近写入", LastWrite, "", string.IsNullOrEmpty(source) ? "DO输出" : source);
                msg = "DO写 " + LastWrite + "（" + source + "；对应原 Action Data(APSC) 信号类型=5 Write DO）";
                logMsg = msg;
            }
            App.Log(logMsg);
            try
            {
                if (DataRecorder.Recording) DataRecorder.AddEvent("DO输出", LastWrite + " 来源:" + source);
            }
            catch { }
            return true;
        }

        // 原工程 Global.vi「控制器上电」：C# 由 ApscPowerFlow 在上电/下电时同步写入
        public static bool ControllerPowered
        {
            get
            {
                bool b;
                if (VarBus.TryGetBool("控制器上电", out b)) return b;
                if (VarBus.TryGetBool("APSC上电", out b)) return b;
                return false;
            }
        }

        // 原 Timeout 帧：控制器上电 True→False，三个控件 Value(Signaling)=False → DO 置 0
        public static bool ApplyControllerPowerOff()
        {
            string m;
            bool a = Write("DOctl020", false, "控制器上电下降沿清零(强制关闭-软件)", true, out m);
            bool b = Write("DOctl029", false, "控制器上电下降沿清零(左ATS保护切断)", true, out m);
            bool c = Write("DOctl030", false, "控制器上电下降沿清零(右ATS保护切断)", true, out m);
            return a && b && c;
        }

        // 产品协议位状态监控buffer.vi 组合逻辑扩充输出：
        //   自动     = NOT(辅助动力开关-开 OR 辅助动力开关-关)  （开/关均无 → 自动位置）
        //   保护性停车 = 地面气源起动IPU保护性停车 OR 左ATS保护性停车 OR 右ATS保护性停车
        //               OR APU保护性停车 OR EPU保护性停车
        // 组合逻辑判断信号名（2D 数组，两列分别对照 buffer VI Add 帧的两个 For Loop）：
        //   col0 = [辅助动力开关-开, 辅助动力开关-关] → 两值合并（原 prim 1072 = Not Or = NOR）
        //   col1 = [地面气源起动IPU保护性停车, 地面气源起动IPU保护性停车, 左ATS保护性停车,
        //           右ATS保护性停车, APU保护性停车, EPU保护性停车] → Or Array Elements
        public static bool ComputeAuto(bool switchOn, bool switchOff)
        {
            return !(switchOn || switchOff);
        }

        public static bool ComputeProtection(bool ipu, bool leftAts, bool rightAts, bool apu, bool epu)
        {
            if (ipu || leftAts || rightAts || apu || epu) return true;
            return false;
        }

        public static bool Bit(string name)
        {
            bool b;
            return VarBus.TryGetBool(name, out b) && b;
        }

        public static void EvaluateProtocol(out bool auto, out bool protection)
        {
            auto = ComputeAuto(Bit("辅助动力开关-开"), Bit("辅助动力开关-关"));
            protection = ComputeProtection(
                Bit("地面气源起动IPU保护性停车"),
                Bit("左ATS保护性停车"),
                Bit("右ATS保护性停车"),
                Bit("APU保护性停车"),
                Bit("EPU保护性停车"));
        }

        // 周期写 DOctl002（自动）/ DOctl014（保护性停车）
        public static bool WriteProtocolOutputs(bool auto, bool protection, string source)
        {
            string m;
            bool a = Write("DOctl002", auto, source + "·自动", true, out m);
            bool b = Write("DOctl014", protection, source + "·保护性停车", true, out m);
            return a && b;
        }

        // 原 TCP Send(The).vi「Writing」帧：Data = Bundle(AO Out, DO Out) 展平。
        // LabVIEW Flatten To String 为大端：AO 数组长度 I32(0) + DO 数组长度 I32(32) + 每路 bool 1 字节。
        public static byte[] BuildCtrlOutData()
        {
            byte[] data = new byte[8 + DoStates.Length];
            int ao = 0, n = DoStates.Length;
            data[0] = (byte)(ao >> 24); data[1] = (byte)(ao >> 16);
            data[2] = (byte)(ao >> 8); data[3] = (byte)ao;
            data[4] = (byte)(n >> 24); data[5] = (byte)(n >> 16);
            data[6] = (byte)(n >> 8); data[7] = (byte)n;
            for (int i = 0; i < DoStates.Length; i++) data[8 + i] = DoStates[i] ? (byte)1 : (byte)0;
            return data;
        }

        // 发送一次 CtrlOut（CmdType=3，SysTag=DevCtrl）：把 32 路 DO 全量下发给下位机。
        public static bool SendCtrlOut(out string msg)
        {
            byte[] data = BuildCtrlOutData();
            bool ok = PxiLink.SendOriginal((byte)PxiLink.SysTag.DevCtrl,
                (byte)PxiLink.CmdType.CtrlOut, data, out msg);
            lock (Sync)
            {
                if (ok)
                {
                    CtrlOutCount++;
                    ctrlOutDirty = false;
                    lastCtrlOut = DateTime.Now;
                    System.Text.StringBuilder sb = new System.Text.StringBuilder();
                    sb.Append("CtrlOut DO 全量下发 ");
                    for (int i = 0; i < DoStates.Length; i++) if (DoStates[i]) sb.Append((i + 1)).Append(",");
                    LastCtrlOut = sb.ToString().TrimEnd(',') + "（" + msg + "）";
                    VarBus.Set("PXI.DO下发帧", LastCtrlOut, "", "PXI CtrlOut");
                    VarBus.Set("PXI.DO下发次数", (double)CtrlOutCount, "", "PXI CtrlOut");
                    VarBus.Set("PXI.DO最近下发", LastCtrlOut, "", "PXI CtrlOut");
                }
            }
            return ok;
        }

        // 由下位机 TCP 通道每拍调用：原 TCP Send(The).vi「Writing」状态每 100ms 全量下发；
        // 有变化时立即发一次（同样受 100ms 节流），避免高频抖动刷屏。
        public static bool TickCtrlOut(bool allowSend)
        {
            if (!allowSend) return false;
            bool dirty;
            lock (Sync) dirty = ctrlOutDirty;
            if (!dirty && (DateTime.Now - lastCtrlOut).TotalMilliseconds < 100) return false;
            string m;
            bool ok = SendCtrlOut(out m);
            if (!ok) App.Log("PXI CtrlOut DO 下发失败：" + m);
            return ok;
        }

        // 原 产品参数监控.vi Timeout 帧第 2 拍「急停 / 超限」（反向核对 monitor.txt）：
        //   阈值常量 math007=107.0 / math008=107.0 → 08 表 AI 左ATS转速(%) / 右ATS转速(%)
        //   上电后 5s 才允许触发（原 VI 注释：上电后5s，完成自检才可触发急停，减少自检中误判）
        //   左ATS转速(%) >= 107 → 左ATS保护切断=True + 日志「左ATS保护切断」
        //   右ATS转速(%) >= 107 → 右ATS保护切断=True + 日志「右ATS保护切断」
        //   左或右 > 107（严格大于）→ 强制关闭-软件=True + 日志「急停触发强制关闭！！」
        //   均为门控后布尔量的上升沿触发（原 VI Feedback Node + Not Equal 边沿检测）。
        public const double AtsOverspeedPct = 107.0;
        public const int EmergencyDelayMs = 5000;
        private static bool ovPowered, ovAny, ovLeft, ovRight;
        private static DateTime ovPowerOnAt = DateTime.MinValue;

        public static void ResetOverspeed()
        {
            ovPowered = false; ovAny = false; ovLeft = false; ovRight = false;
            ovPowerOnAt = DateTime.MinValue;
        }

        public static bool TickOverspeed(bool powered, DateTime now, double leftPct, double rightPct, out string msg)
        {
            msg = "";
            if (!powered) { ResetOverspeed(); return false; }
            if (!ovPowered)
            {
                ovPowered = true;
                ovPowerOnAt = now;
                ovAny = false; ovLeft = false; ovRight = false;
            }
            bool gate = (now - ovPowerOnAt).TotalMilliseconds > EmergencyDelayMs;
            bool leftOver = gate && leftPct >= AtsOverspeedPct;
            bool rightOver = gate && rightPct >= AtsOverspeedPct;
            bool anyOver = gate && (leftPct > AtsOverspeedPct || rightPct > AtsOverspeedPct);
            bool fired = false;
            if (anyOver && !ovAny)
            {
                string m;
                Write("DOctl020", true, "急停触发强制关闭！！", true, out m);
                App.Log("急停触发强制关闭！！");
                msg += "急停触发强制关闭！！;";
                fired = true;
            }
            if (leftOver && !ovLeft)
            {
                string m;
                Write("DOctl029", true, "左ATS保护切断", true, out m);
                App.Log("左ATS保护切断");
                msg += "左ATS保护切断;";
                fired = true;
            }
            if (rightOver && !ovRight)
            {
                string m;
                Write("DOctl030", true, "右ATS保护切断", true, out m);
                App.Log("右ATS保护切断");
                msg += "右ATS保护切断;";
                fired = true;
            }
            ovAny = anyOver; ovLeft = leftOver; ovRight = rightOver;
            return fired;
        }

        // 自检：映射 / 写链 / 模拟不覆盖 / 下电清零 / 协议位组合逻辑
        public static string SelfCheck()
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            sb.AppendLine("-- 产品参数监控 DO 下发自检（原 产品参数监控.vi 事件帧 / 产品协议位状态监控buffer.vi）--");
            int pass = 0, total = 0;
            Action<bool, string> chk = delegate(bool cond, string name)
            {
                total++;
                if (cond) pass++;
                sb.AppendLine("  [" + (cond ? "OK" : "FAIL") + "] " + name);
            };

            if (!IoConfig.Loaded)
            {
                string lm;
                IoConfig.Load(out lm);
            }

            Dictionary<string, bool> saved = new Dictionary<string, bool>();
            lock (Sync)
            {
                foreach (KeyValuePair<string, bool> kv in State) saved[kv.Key] = kv.Value;
            }
            int savedCount = WriteCount;
            string savedLast = LastWrite;

            // 1) 08 配置：DO 32 路；备用 015/016/031/032 可见/保存=N
            chk(IoConfig.Do.Count == 32, "08_IO配置汇总.csv DO 通道 32 路（当前 " + IoConfig.Do.Count + "）");
            SignalDef d015 = Find("DOctl015"), d016 = Find("DOctl016"),
                      d031 = Find("DOctl031"), d032 = Find("DOctl032");
            chk(d015 != null && d016 != null && d031 != null && d032 != null &&
                !d015.Visible && !d015.Save && !d016.Visible && !d016.Save &&
                !d031.Visible && !d031.Save && !d032.Visible && !d032.Save,
                "备用 DO 015/016/031/032 可见=保存=N（原工程未用）");

            // 2) 台架产品软控 10 路映射（名称按 08/00 表核对）
            bool softOk = true;
            for (int i = 0; i < SoftIds.Length; i++)
            {
                SignalDef sd = Find(SoftIds[i]);
                if (sd == null || sd.Name != SoftNames[i]) softOk = false;
            }
            chk(softOk && SoftIds.Length == 10, "台架产品软控 10 个开关 → DOctl017~026 名称逐项一致");
            chk(Find("DOctl020") != null && Find("DOctl020").Name == "强制关闭-软件",
                "强制关闭-软件独立事件 → DOctl020");

            // 3) ATS阀控制 4 路映射
            bool atsOk = true;
            for (int i = 0; i < AtsIds.Length; i++)
            {
                SignalDef sd = Find(AtsIds[i]);
                if (sd == null) { atsOk = false; continue; }
            }
            chk(atsOk &&
                Find("DOctl027").Name == "左ATS控制器/操作台切换" &&
                Find("DOctl028").Name == "右ATS控制器/操作台切换" &&
                Find("DOctl029").Name == "左ATS保护切断" &&
                Find("DOctl030").Name == "右ATS保护切断",
                "ATS阀控制 4 个控件 → DOctl027/028/029/030 通道一致");

            // 4) Write DO 写链：VarBus 镜像 + 最近写入 + 状态
            string m;
            bool w1 = Write("DOctl020", true, "自检", false, out m);
            bool s1; bool v1;
            chk(w1 && TryState("DOctl020", out s1) && s1 &&
                VarBus.TryGetBool("强制关闭-软件", out v1) && v1 &&
                VarBus.TryGetBool("DO.DOctl020", out v1) && v1 &&
                LastWrite == "DOctl020 强制关闭-软件 = 1",
                "Write DO 写链：DOctl020=1 → VarBus 强制关闭-软件/DO.DOctl020=1，最近写入一致");
            Write("DOctl020", false, "自检", false, out m);
            chk(TryState("DOctl020", out s1) && !s1 &&
                VarBus.TryGetBool("强制关闭-软件", out v1) && !v1,
                "Write DO 写链：DOctl020=0 → VarBus 强制关闭-软件=0");

            // 5) 模拟采集不覆盖已下发的 DO
            Write("DOctl020", true, "自检", false, out m);
            IoConfig.Simulate(1);
            chk(VarBus.TryGetBool("强制关闭-软件", out v1) && v1,
                "已下发的 DO 不被模拟采集覆盖（IoConfig.Simulate 跳过已命令通道）");

            // 6) 协议位组合逻辑：自动=NOR(开,关)，保护性停车=OR(5 路保护)
            chk(ComputeAuto(false, false) && !ComputeAuto(true, false) &&
                !ComputeAuto(false, true) && !ComputeAuto(true, true),
                "组合逻辑 自动 = NOT(辅助动力开关-开 OR 辅助动力开关-关)");
            chk(!ComputeProtection(false, false, false, false, false) &&
                ComputeProtection(true, false, false, false, false) &&
                ComputeProtection(false, true, false, false, false) &&
                ComputeProtection(false, false, true, false, false) &&
                ComputeProtection(false, false, false, true, false) &&
                ComputeProtection(false, false, false, false, true) &&
                !ComputeProtection(false, false, false, false, false),
                "组合逻辑 保护性停车 = OR(地面气源起动IPU/左ATS/右ATS/APU/EPU保护性停车)");
            bool okA = WriteProtocolOutputs(true, false, "自检");
            bool ps1, ps2;
            chk(okA && TryState("DOctl002", out ps1) && ps1 &&
                TryState("DOctl014", out ps2) && !ps2 &&
                VarBus.TryGetBool("自动-灯", out v1) && v1 &&
                VarBus.TryGetBool("保护性停车-灯", out v1) && !v1,
                "协议位周期输出：DOctl002=自动 / DOctl014=保护性停车 写入对应通道");
            WriteProtocolOutputs(false, true, "自检");
            chk(TryState("DOctl002", out ps1) && !ps1 &&
                TryState("DOctl014", out ps2) && ps2,
                "协议位周期输出：自动=0 / 保护性停车=1 → DOctl002=0 / DOctl014=1");

            // 7) 控制器上电下降沿：强制关闭-软件 + 左/右 ATS 保护切断 写 0
            Write("DOctl020", true, "自检", false, out m);
            Write("DOctl029", true, "自检", false, out m);
            Write("DOctl030", true, "自检", false, out m);
            bool offOk = ApplyControllerPowerOff();
            bool z20, z29, z30;
            chk(offOk &&
                TryState("DOctl020", out z20) && !z20 &&
                TryState("DOctl029", out z29) && !z29 &&
                TryState("DOctl030", out z30) && !z30 &&
                VarBus.TryGetBool("强制关闭-软件", out v1) && !v1 &&
                VarBus.TryGetBool("左ATS保护切断", out v1) && !v1 &&
                VarBus.TryGetBool("右ATS保护切断", out v1) && !v1,
                "控制器上电下降沿：强制关闭-软件 / 左·右ATS保护切断 → DOctl020/029/030 置 0");

            // 8) 急停/超限（原 Timeout 帧第 2 拍：math007/math008 阈值 107.0，上电 5s 后生效）
            ResetOverspeed();
            DateTime t0 = new DateTime(2026, 1, 1, 12, 0, 0);
            Write("DOctl020", false, "自检", false, out m);
            Write("DOctl029", false, "自检", false, out m);
            Write("DOctl030", false, "自检", false, out m);
            string om;
            // 上电时刻首拍（门控计时起点）
            TickOverspeed(true, t0, 0, 0, out om);
            bool early = TickOverspeed(true, t0.AddMilliseconds(1000), 120.0, 120.0, out om);
            bool y1, y2;
            chk(!early && TryState("DOctl020", out y1) && !y1 &&
                TryState("DOctl029", out y1) && !y1 &&
                TryState("DOctl030", out y1) && !y1,
                "急停/超限：上电未满 5s 不触发（原 VI 注释：上电后5s完成自检才可触发急停）");
            bool fireL = TickOverspeed(true, t0.AddMilliseconds(5200), 107.5, 0, out om);
            chk(fireL && om.Contains("急停触发强制关闭") && om.Contains("左ATS保护切断") &&
                TryState("DOctl020", out y1) && y1 && TryState("DOctl029", out y2) && y2 &&
                VarBus.TryGetBool("强制关闭-软件", out v1) && v1 &&
                VarBus.TryGetBool("左ATS保护切断", out v1) && v1,
                "急停/超限：左ATS转速 107.5% > 107 → 强制关闭-软件 / 左ATS保护切断 DO=1 并记日志");
            bool fireR = TickOverspeed(true, t0.AddMilliseconds(5400), 107.5, 107.5, out om);
            chk(fireR && om.Contains("右ATS保护切断") && !om.Contains("急停触发强制关闭") &&
                TryState("DOctl030", out y1) && y1,
                "急停/超限：右ATS转速 107.5% → 右ATS保护切断 DO=1（同侧已触发不重复）");
            bool exact = TickOverspeed(true, t0.AddMilliseconds(5600), 107.0, 107.0, out om);
            chk(!exact && TryState("DOctl029", out y1) && y1,
                "急停/超限：恰为 107.0% 时保护切断保持已置位不重复、急停（严格大于）不触发");
            TickOverspeed(false, t0.AddMilliseconds(5800), 0, 0, out om);
            bool reEarly = TickOverspeed(true, t0.AddMilliseconds(6000), 107.5, 107.5, out om);
            chk(!reEarly, "急停/超限：重新上电未满 5s 不触发（边沿状态随下电复位）");
            ResetOverspeed();

            // 9) DO 经 TCP 下发（原 TCP Send(The).vi「Writing」状态 / CmdType=3 CtrlOut）
            byte[] cdata = BuildCtrlOutData();
            chk(cdata.Length == 40 && cdata[3] == 0 && cdata[4] == 0 && cdata[5] == 0 &&
                cdata[6] == 0 && cdata[7] == 32,
                "CtrlOut Data 布局：AO长度I32=0 + DO长度I32=32 + 32 路 bool = 40 字节");
            byte[] cframe = PxiLink.BuildOriginalFrame((byte)PxiLink.SysTag.DevCtrl,
                (byte)PxiLink.CmdType.CtrlOut, cdata);
            chk(PxiLink.VerifyOriginalFrame(cframe) && cframe.Length == 60 &&
                cframe[12] == (byte)PxiLink.SysTag.DevCtrl &&
                cframe[13] == (byte)PxiLink.CmdType.CtrlOut,
                "CtrlOut 原协议帧：SysTag=DevCtrl / CmdType=3 / 帧长60 / 校验通过");
            long txBefore = PxiLink.TxFrames;
            int cntBefore = CtrlOutCount;
            string cm;
            bool sentOk = SendCtrlOut(out cm);
            chk(sentOk && PxiLink.TxFrames > txBefore && CtrlOutCount == cntBefore + 1 &&
                !string.IsNullOrEmpty(LastCtrlOut),
                "Write DO 触发 CtrlOut 全量下发：TxFrames+1 / 下发计数+1 / 最近下发已记录");

            // 还原自检前状态（不写日志的静默还原）
            lock (Sync)
            {
                State.Clear();
                foreach (KeyValuePair<string, bool> kv in saved) State[kv.Key] = kv.Value;
                WriteCount = savedCount;
                LastWrite = savedLast;
            }
            string[] restoreIds = { "DOctl002", "DOctl014", "DOctl020", "DOctl029", "DOctl030" };
            for (int i = 0; i < restoreIds.Length; i++)
            {
                bool sv; bool had = saved.TryGetValue(restoreIds[i], out sv);
                SignalDef sd = Find(restoreIds[i]);
                if (sd == null) continue;
                // 同步还原 32 路下发镜像，自检后不留下假 DO 状态
                for (int k = 0; k < IoConfig.Do.Count && k < DoStates.Length; k++)
                    if (string.Equals(IoConfig.Do[k].SignalId, restoreIds[i], StringComparison.OrdinalIgnoreCase))
                        DoStates[k] = had && sv;
                ctrlOutDirty = true;
                if (had)
                {
                    VarBus.Set(sd.Name, sv, "bool", "自检还原");
                    VarBus.Set("DO." + restoreIds[i], sv, "bool", "自检还原");
                    VarBus.Set(restoreIds[i], sv, "bool", "自检还原");
                }
                else
                {
                    VarBus.Set(sd.Name, false, "bool", "自检还原");
                    VarBus.Set("DO." + restoreIds[i], false, "bool", "自检还原");
                    VarBus.Set(restoreIds[i], false, "bool", "自检还原");
                }
            }

            sb.AppendLine("产品参数监控 DO 下发合计 " + pass + "/" + total + " " + (pass == total ? "通过" : "未通过"));
            return sb.ToString();
        }
    }

    // ============================================================
    // 产品电接口参数监控（坐标 = 原 VI 位置整体右移 284 / 下移 94）
    // ============================================================
    public class MonitorPanel : Panel
    {
        private long lastVersion = 0;
        // 信号回采：名称 / LED / 回采值 三列一组，直接从 IO 的 DI 信号取真值
        private readonly List<Label> fbVals = new List<Label>();
        private readonly List<SignalDef> fbSigs = new List<SignalDef>();
        // 产品协议位监控：14 个协议位只读显示
        private readonly List<Label> bitVals = new List<Label>();
        private readonly List<string> bitKeys = new List<string>();
        private readonly List<Button> bitLeds = new List<Button>();
        // 产品离散量动作记录
        private TextBox actLog;
        // 原 产品参数监控.vi 的两个 ATS 力矩马达电流输入：Value Change → 光盾 0x10 写寄存器 1
        private TextBox atsLeftBox, atsRightBox;
        private bool atsSync;
        private bool[] lastDi;
        private readonly List<string> actLines = new List<string>();
        private DateTime lastActFlush = DateTime.MinValue;

        // 台架产品软控 10 个可下发开关（DOctl017~026）
        private readonly bool[] softStates = new bool[10];
        private readonly Button[] softLeds = new Button[10];
        private readonly Label[] softVals = new Label[10];
        // ATS阀控制 4 个下发控件：0 左台架控制 / 1 右台架控制 / 2 左保护切断 / 3 右保护切断
        private readonly bool[] atsStates = new bool[4];
        private readonly Button[] atsBtns = new Button[4];
        private readonly DateTime[] atsPulseUntil = new DateTime[4];
        // 4 个回采指示灯（DIled001~004：左/右 指令采集、左/右 输出采集）
        private readonly Button[] atsDiLeds = new Button[4];
        private readonly SignalDef[] atsDiSigs = new SignalDef[4];
        private static readonly string[] AtsDiIds = { "DIled001", "DIled002", "DIled003", "DIled004" };

        private bool lastPowered;
        private DateTime lastProtoWrite = DateTime.MinValue;
        private ToolTip tip;

        public MonitorPanel()
        {
            this.BackColor = Ui.FpBg;
            Fp.ClearRegistries();
            this.Size = new Size(1890, 950);
            this.BackColor = Ui.Face;
            Fp.Title(this, "产品电接口参数监控", 18f, 4, Ui.Nav);
            Build();
        }

        private void Build()
        {
            Fp.Render(this, 0, 32, Spec.MonRoot);
            tip = new ToolTip();
            FillGroup("产品监测");
            FillGroup("电流监测");
            FillGroup("缓存参数");
            FillGroup("产品协议位监控");
            FillGroup("台架产品软控");
            FillGroup("信号回采");
            FillGroup("转速保护");
            FillGroup("ATS阀控制");
            FillGroup("ATS力矩马达电流模拟");
            actLog = FindTextBox(this, "产品离散量动作记录");

            for (int i = 0; i < softStates.Length; i++)
            {
                bool on;
                softStates[i] = MonitorDo.TryState(MonitorDo.SoftIds[i], out on) ? on : false;
                SyncSoftVisual(i);
            }
            for (int i = 0; i < atsStates.Length; i++)
            {
                bool on;
                atsStates[i] = MonitorDo.TryState(MonitorDo.AtsIds[i], out on) ? on : false;
                atsPulseUntil[i] = DateTime.MinValue;
                SyncAtsVisual(i);
            }
            lastPowered = MonitorDo.ControllerPowered;
            HookTestStateButton();
        }

        // 底部「试验状态」：原 VI 是布尔控件，Value Change → StartLog/StopLog（C# TestSession）
        private void HookTestStateButton()
        {
            Button b = FindButtonByTag(this, "试验状态");
            if (b == null) return;
            b.Cursor = Cursors.Hand;
            b.Click += delegate { TestSession.Toggle(); };
        }

        private static Button FindButtonByTag(Control root, string tag)
        {
            foreach (Control c in root.Controls)
            {
                Button b = c as Button;
                if (b != null && string.Equals(b.Tag as string, tag, StringComparison.Ordinal)) return b;
                Button deep = FindButtonByTag(c, tag);
                if (deep != null) return deep;
            }
            return null;
        }

        private static SignalDef FindDi(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < IoConfig.Di.Count; i++)
                if (string.Equals(IoConfig.Di[i].SignalId, id, StringComparison.OrdinalIgnoreCase))
                    return IoConfig.Di[i];
            return null;
        }

        // 递归找到指定 Name 的多行文本框（Fp.TextArr 生成）
        private static TextBox FindTextBox(Control root, string name)
        {
            foreach (Control c in root.Controls)
            {
                TextBox tb = c as TextBox;
                if (tb != null && tb.Name == name) return tb;
                TextBox deep = FindTextBox(c, name);
                if (deep != null) return deep;
            }
            return null;
        }

        // 产品离散量动作记录：DI 状态每变化一次追加一行「时间 信号名 动作/复位」
        private void TrackDiscreteActions()
        {
            if (actLog == null) return;
            List<SignalDef> di = IoConfig.Di;
            if (lastDi == null || lastDi.Length != di.Count)
            {
                lastDi = new bool[di.Count];
                for (int i = 0; i < di.Count; i++)
                {
                    bool on;
                    VarBus.TryGetBool(di[i].Name, out on);
                    lastDi[i] = on;
                }
                return;
            }

            bool changed = false;
            for (int i = 0; i < di.Count; i++)
            {
                bool on;
                if (!VarBus.TryGetBool(di[i].Name, out on)) continue;
                if (on == lastDi[i]) continue;
                lastDi[i] = on;
                actLines.Add(DateTime.Now.ToString("HH:mm:ss.fff") + "  " + di[i].Name + (on ? "  动作" : "  复位"));
                changed = true;
            }
            if (!changed) return;

            while (actLines.Count > 500) actLines.RemoveAt(0);
            // 刷新节流 500ms，避免仿真时每个采集周期都重排整个文本框
            if ((DateTime.Now - lastActFlush).TotalMilliseconds < 500) return;
            lastActFlush = DateTime.Now;
            actLog.Text = string.Join("\r\n", actLines.ToArray());
            actLog.SelectionStart = actLog.Text.Length;
            actLog.ScrollToCaret();
        }

        private void FillGroup(string label)
        {
            Panel g = Fp.GetX(label);
            if (g == null) return;
            if (label == "产品监测")
            {
                // 2 行 × 7 列：每格名称在上（22 高）、数值框在下（24 高），列宽 168、行高 46
                string[][] row0 = {
                    new string[]{"APSC供电电流","A"}, new string[]{"APU转速1","%"}, new string[]{"EPU转速1","%"},
                    new string[]{"APU转速(MAX)","%"}, new string[]{"左ATS转速(%)","%"}, new string[]{"左ATS转速(R)","r/min"}, new string[]{"备用math","%"}
                };
                string[][] row1 = {
                    new string[]{"APSC供电电压","V"}, new string[]{"APU转速2","%"}, new string[]{"EPU转速2","%"},
                    new string[]{"EPU转速(MAX)","%"}, new string[]{"右ATS转速(%)","%"}, new string[]{"右ATS转速(R)","r/min"}, new string[]{"备用math2","%"}
                };
                for (int i = 0; i < row0.Length; i++)
                    CtlV(g, row0[i][0], row0[i][1], 6 + i * 168, 2, 160, 150);
                for (int i = 0; i < row1.Length; i++)
                    CtlV(g, row1[i][0], row1[i][1], 6 + i * 168, 48, 160, 150);
                return;
            }
            if (label == "电流监测")
            {
                // 3 列 × 2 行（名称在上、数值在下）：335 宽放不下「名称+数值」横排两列
                string[] cur = { "备用XSAI04", "备用XSAI05", "备用XSAI13", "备用XSAI12", "备用XSAI14", "备用XSAI15" };
                for (int i = 0; i < cur.Length; i++)
                    CtlV(g, cur[i], " mA", 6 + (i % 3) * 110, 6 + (i / 3) * 52, 106, 106);
                return;
            }
            if (label == "缓存参数")
            {
                // 335 宽放不下「名称+数值」两列（名称 95px + 数值框 75px），改为单列 10 行；转速用 Hz、备用模拟量用 V
                string[][] cache = {
                    new string[]{"EPU转速1"," Hz"}, new string[]{"EPU转速2"," Hz"},
                    new string[]{"APU转速1"," Hz"}, new string[]{"APU转速2"," Hz"},
                    new string[]{"备用X5AI16"," V"}, new string[]{"备用X5AI17"," V"},
                    new string[]{"左ATS转速"," Hz"}, new string[]{"右ATS转速"," Hz"},
                    new string[]{"备用X2AI20"," Hz"}, new string[]{"备用X2AI21"," Hz"}
                };
                for (int i = 0; i < cache.Length; i++)
                    Ctl(g, cache[i][0], cache[i][1], 6, 8 + i * 30, 160, 130);
                return;
            }
            if (label == "产品协议位监控")
            {
                // 原 VI 指示簇 14 个协议位（2 列 × 7 行）；只读显示协议解析结果
                string[] bits = {
                    "辅助动力开关-开", "自动",
                    "辅助动力开关-关", "辅助动力维护开关-地面气源",
                    "辅助动力维护开关-强制关闭", "发电机可加载",
                    "齿轮箱滑油油量高", "齿轮箱滑油油量低",
                    "上电自检通过", "总线-地面",
                    "APU起动中", "APU运行",
                    "APU停车中", "布尔 9"
                };
                for (int i = 0; i < bits.Length; i++)
                {
                    int c = i % 2, r = i / 2;
                    BitRow(g, bits[i], bits[i], 4 + c * 166, 4 + r * 33);
                }
                return;
            }
            if (label == "台架产品软控")
            {
                // 原 VI：10 个布尔开关（2 列 × 5 行），Value Change → Action Data(APSC) Write DO
                for (int i = 0; i < MonitorDo.SoftNames.Length; i++)
                {
                    int c = i % 2, r = i / 2;
                    int x = 4 + c * 164, y = 4 + r * 38;
                    string nm = MonitorDo.SoftNames[i];
                    Label nl = Ui.Label(Ellipsis(nm, 100, Ui.FS), x, y, 102, Ui.LabelH);
                    nl.Font = Ui.FS;
                    nl.BackColor = Color.Transparent;
                    g.Controls.Add(nl);
                    if (tip != null) tip.SetToolTip(nl, nm);

                    LedButton sw = new LedButton();
                    sw.Location = new Point(x + 104, y);
                    sw.Size = new Size(22, 22);
                    sw.Round = false;
                    sw.On = false;
                    sw.Cursor = Cursors.Hand;
                    sw.TabStop = false;
                    sw.UseVisualStyleBackColor = false;
                    sw.BackColor = Ui.FpLedOff;
                    sw.Tag = null;
                    int idx = i;
                    sw.Click += delegate { OnSoftClick(idx); };
                    g.Controls.Add(sw);
                    softLeds[i] = sw;

                    Label v = new Label();
                    v.Location = new Point(x + 130, y);
                    v.Size = new Size(28, Ui.LabelH);
                    v.Text = "0";
                    v.Font = Ui.FV;
                    v.BackColor = Color.White;
                    v.ForeColor = Ui.Text;
                    v.BorderStyle = BorderStyle.Fixed3D;
                    v.TextAlign = ContentAlignment.MiddleRight;
                    v.UseCompatibleTextRendering = false;
                    g.Controls.Add(v);
                    softVals[i] = v;
                }
                return;
            }
            if (label == "信号回采")
            {
                // 每行＝名称框 + 指示灯 + 数值框；4 列 × 24 行正好覆盖 96 路 DI，行距 30 不再贴行
                List<SignalDef> di = IoConfig.Di;
                const int rows = 24;
                for (int r = 0; r < rows; r++)
                {
                    for (int c = 0; c < 4; c++)
                    {
                        int i = c * rows + r;
                        if (i >= di.Count) continue;
                        SignalDef s = di[i];
                        int x = 8 + c * 292, y = 2 + r * 30;

                        string nm = s.Name == null ? "" : s.Name;
                        nm = Ellipsis(nm, 228, Ui.FS);
                        Label name = new Label();
                        name.Text = nm;
                        name.Font = Ui.FS;
                        name.Location = new Point(x, y);
                        name.Size = new Size(232, Ui.LabelH);
                        name.ForeColor = Ui.Text;
                        name.BackColor = Color.Transparent;
                        name.TextAlign = ContentAlignment.MiddleLeft;
                        name.Padding = new Padding(2, 0, 0, 0);
                        name.UseCompatibleTextRendering = false;
                        g.Controls.Add(name);

                        Button led = Ui.Led("", x + 234, y + 3, 16, 16);
                        led.Tag = s.Name;
                        led.BackColor = Ui.FpLedOff;
                        g.Controls.Add(led);

                        Label v = new Label();
                        v.Location = new Point(x + 252, y + 2);
                        v.Size = new Size(32, 18);
                        v.BackColor = Color.White;
                        v.ForeColor = Ui.Text;
                        v.BorderStyle = BorderStyle.Fixed3D;
                        v.Font = Ui.FS;
                        v.TextAlign = ContentAlignment.MiddleRight;
                        v.Padding = new Padding(0, 0, 2, 0);
                        v.UseCompatibleTextRendering = false;
                        v.Text = "0";
                        g.Controls.Add(v);

                        fbVals.Add(v);
                        fbSigs.Add(s);
                    }
                }
                return;
            }
            if (label == "转速保护")
            {
                Ctl(g, "转速保护下限", "%", 6, 8, 110, 80);
                Ctl(g, "转速保护上限", "%", 6, 36, 110, 80);
                return;
            }
            if (label == "ATS阀控制")
            {
                // 原 VI：左/右各一行 = 台架控制开关 + 指令/输出 两个回采灯 + 切断开关（4 个下发 DO）
                string[] side = { "左", "右" };
                for (int i = 0; i < 2; i++)
                {
                    int y = 8 + i * 42;
                    Button bench = Ui.Btn(side[i] + "ATS台架控制", 3, y, 134, 28);
                    bench.Font = Ui.FS;
                    int bi = i;
                    bench.Click += delegate { OnAtsClick(bi); };
                    g.Controls.Add(bench);
                    atsBtns[i] = bench;

                    Label l2 = Ui.Label("指令", 142, y + 3, 30, 20);
                    l2.Font = Ui.FS;
                    g.Controls.Add(l2);
                    LedButton d1 = MakeRoundLed(174, y + 4);
                    g.Controls.Add(d1);
                    atsDiLeds[i] = d1;
                    atsDiSigs[i] = FindDi(AtsDiIds[i]);

                    Label l3 = Ui.Label("输出", 198, y + 3, 30, 20);
                    l3.Font = Ui.FS;
                    g.Controls.Add(l3);
                    LedButton d2 = MakeRoundLed(230, y + 4);
                    g.Controls.Add(d2);
                    atsDiLeds[2 + i] = d2;
                    atsDiSigs[2 + i] = FindDi(AtsDiIds[2 + i]);

                    Button cut = Ui.Btn("切断", 254, y + 1, 76, 26);
                    cut.Font = Ui.FS;
                    int ci = 2 + i;
                    cut.Click += delegate { OnAtsClick(ci); };
                    g.Controls.Add(cut);
                    atsBtns[ci] = cut;
                }
                return;
            }
            if (label == "ATS力矩马达电流模拟")
            {
                // 原 VI：左/右力矩马达电流 Value Change → 光盾控制组包（mA×100 → 寄存器 1）→ VISA Write
                atsLeftBox = AtsCurrentRow(g, "左ATS力矩马达控制电流（mA）", 8);
                atsRightBox = AtsCurrentRow(g, "右ATS力矩马达控制电流（mA）", 46);
                return;
            }
        }

        private static LedButton MakeRoundLed(int x, int y)
        {
            LedButton b = new LedButton();
            b.Location = new Point(x, y);
            b.Size = new Size(20, 20);
            b.Round = true;
            b.On = false;
            b.TabStop = false;
            b.UseVisualStyleBackColor = false;
            b.BackColor = Ui.FpLedOff;
            b.Tag = null;
            return b;
        }

        // ---- 台架产品软控 10 个开关：原 VI 事件帧「台架产品软控」Value Change ----
        private void OnSoftClick(int idx)
        {
            if (idx < 0 || idx >= softStates.Length) return;
            softStates[idx] = !softStates[idx];
            SyncSoftVisual(idx);
            // 原 VI 会读取簇内全部 10 个控件当前值并逐路写 DO（04 表 9 条 + 00 表第 10 条）
            string m;
            for (int i = 0; i < MonitorDo.SoftIds.Length; i++)
                MonitorDo.Write(MonitorDo.SoftIds[i], softStates[i], "台架产品软控", true, out m);
            // 原 VI 另有独立的「强制关闭-软件」Value Change 帧 → 再写一次 DOctl020
            if (MonitorDo.SoftIds[idx] == "DOctl020")
                MonitorDo.Write("DOctl020", softStates[idx], "强制关闭-软件", true, out m);
        }

        private void SyncSoftVisual(int i)
        {
            if (i < 0 || i >= softStates.Length) return;
            if (softLeds[i] != null) Ui.SetLed(softLeds[i], softStates[i]);
            if (softVals[i] != null) softVals[i].Text = softStates[i] ? "1" : "0";
        }

        private void SyncSoftFromDo()
        {
            for (int i = 0; i < softStates.Length; i++)
            {
                bool on;
                if (!MonitorDo.TryState(MonitorDo.SoftIds[i], out on)) continue;
                if (on == softStates[i]) continue;
                softStates[i] = on;
                SyncSoftVisual(i);
            }
        }

        // ---- ATS阀控制 4 个下发控件 ----
        private void OnAtsClick(int idx)
        {
            if (idx < 0 || idx >= atsStates.Length) return;
            bool newVal = !atsStates[idx];
            atsStates[idx] = newVal;
            string m;
            MonitorDo.Write(MonitorDo.AtsIds[idx], newVal, MonitorDo.AtsNames[idx], false, out m);
            if (idx < 2)
                atsPulseUntil[idx] = newVal ? DateTime.Now.AddMilliseconds(1000) : DateTime.MinValue;
            SyncAtsVisual(idx);
        }

        private void SyncAtsVisual(int i)
        {
            if (i < 0 || i >= atsStates.Length) return;
            Button b = atsBtns[i];
            if (b == null) return;
            b.BackColor = atsStates[i] ? Color.FromArgb(0, 138, 0) : Color.FromArgb(233, 233, 233);
            b.ForeColor = atsStates[i] ? Color.White : Ui.Text;
            b.FlatAppearance.BorderColor = atsStates[i] ? Color.FromArgb(0, 90, 0) : Ui.Sh;
        }

        private void SyncAtsFromDo()
        {
            for (int i = 0; i < atsStates.Length; i++)
            {
                bool on;
                if (!MonitorDo.TryState(MonitorDo.AtsIds[i], out on)) continue;
                if (on == atsStates[i]) continue;
                atsStates[i] = on;
                if (i < 2) atsPulseUntil[i] = DateTime.MinValue;
                SyncAtsVisual(i);
            }
        }

        private void RefreshAtsDi()
        {
            for (int i = 0; i < atsDiLeds.Length; i++)
            {
                if (atsDiSigs[i] == null) atsDiSigs[i] = FindDi(AtsDiIds[i]);
                bool on = false;
                SignalDef s = atsDiSigs[i];
                if (s != null)
                {
                    bool v;
                    if (VarBus.TryGetBool(s.Name, out v)) on = v;
                    else if (!string.IsNullOrEmpty(s.ParamName) && VarBus.TryGetBool(s.ParamName, out v)) on = v;
                }
                if (atsDiLeds[i] != null) Ui.SetLed(atsDiLeds[i], on);
            }
        }

        // 时间驱动的原 VI Timeout 帧行为
        private void TickMonitorAutomation()
        {
            // 1) 控制器上电 True→False：原 VI 把 3 个控件 Value(Signaling)=False → DO 写 0
            bool nowPowered = MonitorDo.ControllerPowered;
            if (lastPowered && !nowPowered)
            {
                MonitorDo.ApplyControllerPowerOff();
                for (int i = 0; i < softStates.Length; i++)
                {
                    if (MonitorDo.SoftIds[i] == "DOctl020")
                    {
                        softStates[i] = false;
                        SyncSoftVisual(i);
                    }
                }
                atsStates[2] = false;
                atsStates[3] = false;
                atsPulseUntil[2] = DateTime.MinValue;
                atsPulseUntil[3] = DateTime.MinValue;
                SyncAtsVisual(2);
                SyncAtsVisual(3);
                App.Log("控制器下电：强制关闭-软件 / 左ATS保护切断 / 右ATS保护切断 已复位并写 DO");
            }
            lastPowered = nowPowered;

            // 2) 原 VI Timeout 第 2 拍：急停 / ATS 超限（阈值 107%，上电 5s 后生效，上升沿触发）
            DateTime now = DateTime.Now;
            if (nowPowered)
            {
                double lp, rp;
                if (!VarBus.TryGetDouble("左ATS转速(%)", out lp)) VarBus.TryGetDouble("Natsl_p", out lp);
                if (!VarBus.TryGetDouble("右ATS转速(%)", out rp)) VarBus.TryGetDouble("Natsr_p", out rp);
                string om;
                if (MonitorDo.TickOverspeed(true, now, lp, rp, out om))
                {
                    bool st;
                    if (MonitorDo.TryState("DOctl020", out st) && st && !softStates[3])
                    {
                        softStates[3] = true;
                        SyncSoftVisual(3);
                    }
                    if (MonitorDo.TryState("DOctl029", out st) && st && !atsStates[2])
                    {
                        atsStates[2] = true;
                        SyncAtsVisual(2);
                    }
                    if (MonitorDo.TryState("DOctl030", out st) && st && !atsStates[3])
                    {
                        atsStates[3] = true;
                        SyncAtsVisual(3);
                    }
                }
            }
            else MonitorDo.ResetOverspeed();

            // 3) 原 VI 主循环：左/右ATS台架控制 置 True 后 1000ms 自动复位为 False
            for (int i = 0; i < 2; i++)
            {
                if (!atsStates[i]) continue;
                if (now < atsPulseUntil[i]) continue;
                atsStates[i] = false;
                atsPulseUntil[i] = DateTime.MinValue;
                string m;
                MonitorDo.Write(MonitorDo.AtsIds[i], false, MonitorDo.AtsNames[i] + " 1s自动复位", true, out m);
                SyncAtsVisual(i);
            }

            // 3) 原 VI Timeout 第 6 拍：控制器上电为真时，每 5 拍把 自动 / 保护性停车 写 DO
            if (nowPowered && (now - lastProtoWrite).TotalMilliseconds >= 480)
            {
                lastProtoWrite = now;
                bool auto, prot;
                MonitorDo.EvaluateProtocol(out auto, out prot);
                MonitorDo.WriteProtocolOutputs(auto, prot, "产品协议位监控");
            }
        }

        // 协议位 / 台架离散量的一行：名称 + 指示灯 + 0/1 白框（总宽 160，335 的组正好放两列）
        private void BitRow(Panel g, string key, string name, int x, int y)
        {
            string shown = Ellipsis(name, 94, Ui.FS);
            Label nl = Ui.Label(shown, x, y, 96, Ui.LabelH);
            nl.Font = Ui.FS;
            nl.BackColor = Color.Transparent;
            g.Controls.Add(nl);
            if (tip != null) tip.SetToolTip(nl, name);

            LedButton led = new LedButton();
            led.Location = new Point(x + 98, y);
            led.Size = new Size(20, 20);
            led.Round = true;
            led.On = false;
            led.BackColor = Ui.FpLedOff;
            led.TabStop = false;
            led.UseVisualStyleBackColor = false;
            led.Tag = null;
            g.Controls.Add(led);

            Label v = new Label();
            v.Location = new Point(x + 120, y);
            v.Size = new Size(38, Ui.LabelH);
            v.Text = "0";
            v.Font = Ui.FV;
            v.BackColor = Color.White;
            v.ForeColor = Ui.Text;
            v.BorderStyle = BorderStyle.Fixed3D;
            v.TextAlign = ContentAlignment.MiddleRight;
            v.Padding = new Padding(0, 0, 6, 0);
            v.UseCompatibleTextRendering = false;
            g.Controls.Add(v);

            bitVals.Add(v);
            bitKeys.Add(key);
            bitLeds.Add(led);
        }

        // 按像素宽度截断并加省略号（比按字数截断更贴合实际列宽）
        private static string Ellipsis(string s, int maxW, Font f)
        {
            if (string.IsNullOrEmpty(s)) return s;
            if (TextRenderer.MeasureText(s, f).Width <= maxW) return s;
            for (int n = s.Length - 1; n > 0; n--)
            {
                string t = s.Substring(0, n) + "…";
                if (TextRenderer.MeasureText(t, f).Width <= maxW) return t;
            }
            return "…";
        }

        // 横排：左侧名称直接压在灰底上，右侧数值为凹陷白框（名称与框之间留 6px）
        private static void Ctl(Panel g, string key, string unit, int x, int y, int lw, int vw)
        {
            Label l = Ui.Label(key, x, y, lw, Ui.LabelH);
            l.BackColor = Color.Transparent;
            l.ForeColor = Ui.Text;
            l.TextAlign = ContentAlignment.MiddleCenter;
            l.Padding = new Padding(2, 0, 2, 0);
            g.Controls.Add(l);
            Label v = Ui.Value(key, x + lw + 6, y, vw, Ui.ValueH, unit == null ? "" : unit);
            g.Controls.Add(v);
        }

        // 竖排：名称在上、数值框在下（窄组里比横排更省宽）
        private static void CtlV(Panel g, string key, string unit, int x, int y, int nw, int vw)
        {
            Label l = Ui.Label(key, x, y, nw, Ui.LabelH);
            l.BackColor = Color.Transparent;
            l.ForeColor = Ui.Text;
            l.TextAlign = ContentAlignment.MiddleCenter;
            l.Padding = new Padding(2, 0, 2, 0);
            g.Controls.Add(l);
            Label v = Ui.Value(key, x, y + Ui.LabelH, vw, Ui.ValueH, unit == null ? "" : unit);
            g.Controls.Add(v);
        }

        // ATS 力矩马达电流：原图中是可编辑数值控件，做成同尺寸的白底凹陷输入框；
        // 编辑完成（回车/失焦）即按原工程链路写光盾寄存器 1（mA×100）。
        private TextBox AtsCurrentRow(Panel g, string key, int y)
        {
            Label l = Ui.Label(key, 6, y, 250, Ui.LabelH);
            l.BackColor = Color.Transparent;
            l.ForeColor = Ui.Text;
            l.TextAlign = ContentAlignment.MiddleCenter;
            l.Padding = new Padding(2, 0, 2, 0);
            l.UseCompatibleTextRendering = false;
            g.Controls.Add(l);
            TextBox t = new TextBox();
            t.Location = new Point(262, y);
            t.Size = new Size(68, Ui.ValueH);
            t.Font = Ui.FV;
            t.BackColor = Color.White;
            t.ForeColor = Ui.Text;
            t.BorderStyle = BorderStyle.Fixed3D;
            t.TextAlign = HorizontalAlignment.Right;
            t.Text = "0.00";
            // 不设 Tag/Name：Ui.BindTree 不碰它，避免边打字边被采集值覆盖
            t.Leave += delegate { ApplyAtsCurrent(key, t.Text); };
            t.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter) { ApplyAtsCurrent(key, t.Text); e.SuppressKeyPress = true; }
            };
            g.Controls.Add(t);
            return t;
        }

        private void ApplyAtsCurrent(string key, string text)
        {
            if (atsSync) return;
            double ma;
            if (!double.TryParse((text ?? "").Trim(), out ma)) return;
            VarBus.Set(key, ma, "mA", "人工设定");
            string msg;
            CommHub.Shield.WriteCurrent(ma, key, out msg);
        }

        private void SyncAtsBox(TextBox box, string key)
        {
            if (box == null || atsSync || box.Focused) return;
            double v;
            string text = VarBus.TryGetDouble(key, out v) ? v.ToString("0.00") : "0.00";
            if (box.Text != text) box.Text = text;
        }

        public void RefreshValues()
        {
            // 时间驱动的下发/复位/协议位周期写（即使 VarBus 版本没变也要跑）
            TickMonitorAutomation();

            long ver = VarBus.TotalVersion;
            if (ver == lastVersion) return;
            lastVersion = ver;
            Ui.BindTree(this);
            atsSync = true;
            try
            {
                SyncAtsBox(atsLeftBox, "左ATS力矩马达控制电流（mA）");
                SyncAtsBox(atsRightBox, "右ATS力矩马达控制电流（mA）");
            }
            finally { atsSync = false; }
            for (int i = 0; i < fbVals.Count; i++)
            {
                bool on;
                if (VarBus.TryGetBool(fbSigs[i].Name, out on)) fbVals[i].Text = on ? "1" : "0";
            }
            bool autoBit, protBit;
            MonitorDo.EvaluateProtocol(out autoBit, out protBit);
            for (int i = 0; i < bitVals.Count; i++)
            {
                string key = bitKeys[i];
                bool on = key == "自动" ? autoBit : MonitorDo.Bit(key);
                bitVals[i].Text = on ? "1" : "0";
                if (i < bitLeds.Count && bitLeds[i] != null) Ui.SetLed(bitLeds[i], on);
            }
            SyncSoftFromDo();
            SyncAtsFromDo();
            RefreshAtsDi();
            TrackDiscreteActions();
        }
    }

    // ============================================================
    // 校准系数落盘：优先写 TestData.mdb 的「校准系数」表（ACE 12.0，32 位已装），
    // 同时镜像 exe 目录下的「校准系数.csv」；驱动/库不可用时只读写 CSV。
    // ============================================================
    internal static class CalibStore
    {
        private const string Table = "校准系数";

        private static string FilePath()
        {
            return System.IO.Path.Combine(App.ExeDir, "校准系数.csv");
        }

        private static string ConnStr()
        {
            return "Provider=Microsoft.ACE.OLEDB.12.0;Data Source=" + App.MdbPath +
                ";Persist Security Info=False;";
        }

        public static void Load()
        {
            // 原工程校准系数主存于 accdb（04 软件信息查询总表 为实际校准值）；
            // accdb 有校准值即采用，否则回退 TestData.mdb「校准系数」表 / CSV。
            if (AccdbConfig.ApplyCalibration() > 0)
            {
                App.Log("校准系数: 已从 accdb 载入");
                return;
            }
            if (!LoadDb()) LoadCsv();
        }

        // ---------------- 数据库 ----------------
        private static bool LoadDb()
        {
            if (string.IsNullOrEmpty(App.MdbPath) || !System.IO.File.Exists(App.MdbPath)) return false;
            try
            {
                using (OleDbConnection c = new OleDbConnection(ConnStr()))
                {
                    c.Open();
                    using (OleDbCommand q = new OleDbCommand(
                        "SELECT 类型,信号ID,校准K,校准B FROM [" + Table + "]", c))
                    using (OleDbDataReader r = q.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            string kind = r.IsDBNull(0) ? "" : Convert.ToString(r.GetValue(0));
                            string id = r.IsDBNull(1) ? "" : Convert.ToString(r.GetValue(1));
                            double k = r.IsDBNull(2) ? 0 : Convert.ToDouble(r.GetValue(2));
                            double b = r.IsDBNull(3) ? 0 : Convert.ToDouble(r.GetValue(3));
                            SignalDef s = Find(kind, id);
                            if (s == null) continue;
                            s.CalK = k == 0 ? 1 : k;
                            s.CalB = b;
                        }
                    }
                }
                App.Log("校准系数: 已从 TestData.mdb 读取");
                return true;
            }
            catch (Exception ex)
            {
                App.Log("校准系数读取（数据库）不可用，改用 CSV: " + ex.Message);
                return false;
            }
        }

        // 老库没有这张表，首次保存时按五列建表（不改动任何已有表）
        private static void EnsureTable(OleDbConnection c)
        {
            try
            {
                using (OleDbCommand q = new OleDbCommand("SELECT TOP 1 类型 FROM [" + Table + "]", c))
                    q.ExecuteScalar();
            }
            catch
            {
                using (OleDbCommand d = new OleDbCommand(
                    "CREATE TABLE [" + Table + "] (类型 TEXT(10), 信号ID TEXT(60), 信号名称 TEXT(120), " +
                    "校准K DOUBLE, 校准B DOUBLE)", c))
                    d.ExecuteNonQuery();
            }
        }

        private static void SaveDb(string kind, SignalDef s)
        {
            if (string.IsNullOrEmpty(App.MdbPath) || !System.IO.File.Exists(App.MdbPath)) return;
            try
            {
                using (OleDbConnection c = new OleDbConnection(ConnStr()))
                {
                    c.Open();
                    EnsureTable(c);
                    int n;
                    using (OleDbCommand u = new OleDbCommand(
                        "UPDATE [" + Table + "] SET 信号名称=?, 校准K=?, 校准B=? WHERE 类型=? AND 信号ID=?", c))
                    {
                        u.Parameters.AddWithValue("p1", s.Name);
                        u.Parameters.AddWithValue("p2", s.CalK);
                        u.Parameters.AddWithValue("p3", s.CalB);
                        u.Parameters.AddWithValue("p4", kind);
                        u.Parameters.AddWithValue("p5", s.SignalId);
                        n = u.ExecuteNonQuery();
                    }
                    if (n == 0)
                    {
                        using (OleDbCommand i = new OleDbCommand(
                            "INSERT INTO [" + Table + "] (类型,信号ID,信号名称,校准K,校准B) VALUES (?,?,?,?,?)", c))
                        {
                            i.Parameters.AddWithValue("p1", kind);
                            i.Parameters.AddWithValue("p2", s.SignalId);
                            i.Parameters.AddWithValue("p3", s.Name);
                            i.Parameters.AddWithValue("p4", s.CalK);
                            i.Parameters.AddWithValue("p5", s.CalB);
                            i.ExecuteNonQuery();
                        }
                    }
                }
                App.Log("校准系数已写入 TestData.mdb: " + kind + "/" + s.SignalId);
            }
            catch (Exception ex)
            {
                App.Log("校准系数写入数据库失败（CSV 已保留）: " + ex.Message);
            }
        }

        // ---------------- CSV（镜像 / 兜底） ----------------
        private static void LoadCsv()
        {
            try
            {
                string f = FilePath();
                if (!System.IO.File.Exists(f)) return;
                string[] lines = System.IO.File.ReadAllLines(f);
                for (int i = 1; i < lines.Length; i++)
                {
                    if (lines[i].Trim().Length == 0) continue;
                    string[] c = lines[i].Split(',');
                    if (c.Length < 5) continue;
                    SignalDef s = Find(c[0].Trim(), c[1].Trim());
                    if (s == null) continue;
                    double k, b;
                    if (!double.TryParse(c[3].Trim(), out k)) continue;
                    if (!double.TryParse(c[4].Trim(), out b)) continue;
                    s.CalK = k == 0 ? 1 : k;
                    s.CalB = b;
                }
            }
            catch (Exception ex) { App.Log("校准系数读取失败: " + ex.Message); }
        }

        public static void Save(string kind, SignalDef s)
        {
            if (s == null) return;
            SaveCsv(kind, s);
            SaveDb(kind, s);
            // 同步写回原工程 accdb 的 [01 软件配置表] 与 [04 软件信息查询总表]
            AccdbConfig.SaveCalibration(s);
        }

        private static void SaveCsv(string kind, SignalDef s)
        {
            try
            {
                string f = FilePath();
                List<string> lines = new List<string>();
                lines.Add("类型,信号ID,信号名称,校准K,校准B");
                if (System.IO.File.Exists(f))
                {
                    string[] old = System.IO.File.ReadAllLines(f);
                    for (int i = 1; i < old.Length; i++)
                    {
                        string ln = old[i];
                        if (ln.Trim().Length == 0) continue;
                        string[] c = ln.Split(',');
                        if (c.Length >= 5 && c[0].Trim() == kind && c[1].Trim() == s.SignalId) continue;
                        lines.Add(ln);
                    }
                }
                lines.Add(kind + "," + s.SignalId + "," + s.Name + "," +
                    s.CalK.ToString("R") + "," + s.CalB.ToString("R"));
                System.IO.File.WriteAllLines(f, lines.ToArray(), System.Text.Encoding.UTF8);
            }
            catch (Exception ex) { App.Log("校准系数保存失败: " + ex.Message); }
        }

        private static SignalDef Find(string kind, string id)
        {
            List<SignalDef> list = IoConfig.Of(kind);
            for (int i = 0; i < list.Count; i++)
                if (list[i].SignalId == id) return list[i];
            return null;
        }
    }
}
