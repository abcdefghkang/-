using System;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace ProductCtrl
{
    // ============================================================
    // 主窗体：按原软件界面组织，菜单/工具栏切换 6 大功能界面
    // ============================================================
    public class FaithfulMainForm : Form
    {
        private Panel content;
        private StatusStrip status;
        private ToolStripStatusLabel lblUser, lblRight, lblVar, lbl429, lblClock, lblMode, lblSv, lblSys;
        private volatile bool running = true;
        private Thread acqThread;
        private Chr429Card card429;
        private RiuMainPanel riuPanel;
        private MonitorPanel monitorPanel;
        private CurveFaithfulPanel curvePanel;
        private CalibFaithfulPanel calibPanel;
        private Comm429FaithfulPanel commPanel;
        private Control current;
        private readonly System.Collections.Generic.List<Control> fitted = new System.Collections.Generic.List<Control>();
        // 标题栏协议版本：取当前实际载入版本的显示名称（原为硬编码 "2019 / 2034"）。
        public string ProtocolVersion = InitVersionText();

        private static string InitVersionText()
        {
            try { return CommHub.ProtocolVersionDisplayName(); }
            catch { return "全"; }
        }
        public static string StartPanel = "riu";

        public FaithfulMainForm()
        {
            this.Text = "APS起动系统产品测控软件  [" + ProtocolVersion + "]  [" + App.RunModeText + "]";
            // 100% 缩放：禁止 DPI/字体自动缩放布局，保证 1920×1080 基准一致
            this.AutoScaleMode = AutoScaleMode.None;
            // 按 1920×1080 开发，贴屏幕工作区左上角，最大化后自动避让任务栏
            this.StartPosition = FormStartPosition.Manual;
            this.Location = Screen.PrimaryScreen.WorkingArea.Location;
            this.ClientSize = new Size(Ui.DESIGN_W, Ui.CONTENT_H);
            this.BackColor = Ui.Bg;

            // 菜单
            MenuStrip menu = new MenuStrip();
            ToolStripMenuItem mView = new ToolStripMenuItem("界面");
            mView.DropDownItems.Add("RIU总线（主界面）", null, delegate { ShowPanel("riu"); });
            mView.DropDownItems.Add("产品电接口参数监控", null, delegate { ShowPanel("monitor"); });
            mView.DropDownItems.Add("产品参数曲线", null, delegate { ShowPanel("curve"); });
            mView.DropDownItems.Add("系统校准", null, delegate { ShowPanel("calib"); });
            mView.DropDownItems.Add(new ToolStripSeparator());
            mView.DropDownItems.Add("通讯界面（上下位机 / 429）…", null, delegate { new CommCenterForm().Show(this); });
            menu.Items.Add(mView);
            ToolStripMenuItem mSys = new ToolStripMenuItem("系统");
            mSys.DropDownItems.Add("切换用户（重新登录）", null, delegate { M_Relogin(); });
            mSys.DropDownItems.Add(new ToolStripSeparator());
            mSys.DropDownItems.Add("用户管理", null, delegate { UserAdminForm f = new UserAdminForm(); f.ShowDialog(this); });
            mSys.DropDownItems.Add("用户管理设置", null, delegate { UserSettingForm f = new UserSettingForm(); f.ShowDialog(this); });
            mSys.DropDownItems.Add("板卡自检", null, delegate { BoardSelfTestForm f = new BoardSelfTestForm(); f.ShowDialog(this); });
            mSys.DropDownItems.Add("协议版本选择", null, delegate { M_Version(); });
            mSys.DropDownItems.Add("重新初始化", null, delegate { M_Reinit(); });
            mSys.DropDownItems.Add("全局变量监视", null, delegate { VarMonitorForm.ShowWindow(this); });
            mSys.DropDownItems.Add("查看初始化日志", null, delegate { MessageBox.Show(App.InitLog, "初始化日志"); });
            mSys.DropDownItems.Add("设置APSC供电电压…", null, delegate { M_SetVoltage(); });
            mSys.DropDownItems.Add("切换运行模式（数据模拟 / 实时采集）", null, delegate { M_ToggleMode(); });
            mSys.DropDownItems.Add("退出", null, delegate { this.Close(); });
            menu.Items.Add(mSys);
            ToolStripMenuItem mAbout = new ToolStripMenuItem("关于");
            mAbout.Click += delegate { AboutForm f = new AboutForm(); f.ShowDialog(this); };
            menu.Items.Add(mAbout);
            this.MainMenuStrip = menu;

            // 工具栏（快捷切换）
            ToolStrip bar = new ToolStrip();
            bar.Items.Add(new ToolStripButton("RIU总线", null, delegate { ShowPanel("riu"); }));
            bar.Items.Add(new ToolStripButton("参数监控", null, delegate { ShowPanel("monitor"); }));
            bar.Items.Add(new ToolStripButton("参数曲线", null, delegate { ShowPanel("curve"); }));
            bar.Items.Add(new ToolStripButton("系统校准", null, delegate { ShowPanel("calib"); }));

            // 各功能界面
            riuPanel = new RiuMainPanel();
            monitorPanel = new MonitorPanel();
            curvePanel = new CurveFaithfulPanel();
            calibPanel = new CalibFaithfulPanel();
            commPanel = new Comm429FaithfulPanel();

            content = new Panel(); content.Dock = DockStyle.Fill; content.BackColor = Ui.Bg;
            // 面板都是按内容区等比缩放后铺满的，不需要滚动；
            // 开 AutoScroll 反而会在切换面板时留下错位的重绘区域（切页后控件不显示）
            content.AutoScroll = false;
            this.Controls.Add(content);

            status = new StatusStrip();
            lblUser = new ToolStripStatusLabel("用户: " + (App.CurrentUser == null ? "未登录" : App.CurrentUser.Name));
            lblRight = new ToolStripStatusLabel("权限: " + (App.CurrentUser == null ? "-" : App.CurrentUser.Right));
            lblVar = new ToolStripStatusLabel("全局变量: " + VarBus.Count);
            lbl429 = new ToolStripStatusLabel("429信号: " + ProtocolRepo.Signals.Count);
            lblClock = new ToolStripStatusLabel("");
            lblMode = new ToolStripStatusLabel("模式: " + App.RunModeText);
            lblSv = new ToolStripStatusLabel(SharedVars.StatusText());
            lblSys = new ToolStripStatusLabel("");
            lblSys.ForeColor = Ui.Nav;
            status.Items.Add(lblUser); status.Items.Add(lblRight);
            status.Items.Add(lblMode);
            status.Items.Add(lblSys);
            status.Items.Add(lblSv);
            status.Items.Add(lblVar);
            status.Items.Add(lbl429); status.Items.Add(new ToolStripStatusLabel("     ")); status.Items.Add(lblClock);
            this.Controls.Add(status);
            this.Controls.Add(bar);
            this.Controls.Add(menu);

            ShowPanel(StartPanel);

            // 采集/刷新定时器：值变化检测驱动，无队列
            System.Windows.Forms.Timer t = new System.Windows.Forms.Timer(); t.Interval = 120;
            t.Tick += delegate { Tick(); }; t.Start();

            StartAcq();

            // 共享变量：实时采集优先接 NI 变量引擎（PSP），模拟模式走进程内通道
            SharedVars.Init(!App.SimulateMode);
            SharedVars.StartMirror(200);
            SvBinding.SetRunState(true);
            lblSv.Text = SharedVars.StatusText();

            this.FormClosing += delegate
            {
                running = false;
                SvBinding.SetRunState(false);
                SharedVars.Close();
                if (card429 != null) card429.Dispose();
            };
        }

        public void ShowPanel(string k)
        {
            Control target = null;
            if (k == "riu") target = riuPanel;
            else if (k == "monitor") target = monitorPanel;
            else if (k == "curve") target = curvePanel;
            else if (k == "calib") target = calibPanel;
            else if (k == "comm") target = commPanel;
            if (target == null) return;
            if (current != null) current.Visible = false;
            if (!content.Controls.Contains(target)) content.Controls.Add(target);
            if (!fitted.Contains(target))
            {
                fitted.Add(target);
                // 曲线页内部按尺寸自适应（1:1 不缩放），直接铺满内容区
                if (target is CurveFaithfulPanel) target.Dock = DockStyle.Fill;
                else FitPanel(target);
            }
            target.Visible = true; target.BringToFront(); current = target;
            content.Invalidate(true);
            content.Update();
        }

        // 原前面板尺寸与原软件不同，等比缩放到当前窗口内容区
        private void FitPanel(Control p)
        {
            int aw = content.ClientSize.Width;
            int ah = content.ClientSize.Height;
            if (aw < 300) aw = 1900;
            if (ah < 300) ah = 950;
            double fs = Math.Min((double)aw / p.Width, (double)ah / p.Height);
            if (fs > 1.5) fs = 1.5;   // 小面板允许等比放大填充窗口，避免右侧/下方大片空白
            // 与内容区尺寸基本一致时保持 1:1：分数缩放（如 0.995）会让文字发虚、控件位置错开
            if (Math.Abs(fs - 1.0) <= 0.02) return;
            if (Math.Abs(fs - 1.0) > 0.001)
            {
                Ui.Scale(p, fs);
                p.Size = new Size((int)(p.Width * fs), (int)(p.Height * fs));
            }
        }

        // 切换用户：登录窗默认在启动后自动关闭，只有这里主动打开才会再出现
        private void M_Relogin()
        {
            LoginForm f = new LoginForm();
            if (f.ShowDialog(this) != DialogResult.OK) return;
            lblUser.Text = "用户: " + (App.CurrentUser == null ? "未登录" : App.CurrentUser.Name);
            lblRight.Text = "权限: " + (App.CurrentUser == null ? "-" : App.CurrentUser.Right);
            MessageBox.Show(this, "已切换为「" + App.CurrentUser.Name + "」（" + App.CurrentUser.Right + "）。",
                "切换用户", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void M_Version()
        {
            VersionSelectForm f = new VersionSelectForm();
            if (f.ShowDialog() == DialogResult.OK)
            {
                string msg;
                if (f.SelectedNew)
                {
                    // 真切换：激活新协议（2019/2034）+ 写协议库状态表，进主界面后直接显示对应新界面
                    if (!ProtocolState.SwitchToNew(f.SelectedVersion, true, out msg))
                    {
                        MessageBox.Show(this, msg + "，协议版本未改变。", "协议版本",
                            MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    RiuMainWindow.NewUiStartProto = ProtocolState.NewKey;
                    MessageBox.Show(this, "已切换协议版本：" + ProtocolState.NewName + "（429 协议 " +
                        ProtocolState.Proto429 + "）\n" + msg + "\n进入主界面时自动切到对应新界面。", "协议版本");
                    return;
                }
                // 与原工程版本选择 VI 一致：写回数据库「协议版本加载」表 + 停用 429 新协议（原逻辑），
                // 通讯层按新版本重取报文号/帧长；旧入口同步本窗体标题字段。
                if (!ProtocolState.SwitchToOld(f.SelectedVersion, true, out msg))
                {
                    MessageBox.Show(this, msg + "，协议版本未改变。", "协议版本",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                ProtocolVersion = CommHub.ProtocolVersion;
                this.Text = "APS起动系统产品测控软件  [" + ProtocolState.CurrentDisplayName() + "]";
                CommHub.BeginReconnect(null);
                MessageBox.Show(this, "已切换协议版本：" + f.SelectedText + "（" + ProtocolVersion + "）\n" + msg, "协议版本");
            }
        }
        private void M_Reinit()
        {
            string msg; bool ok = InitModule.Run(out msg);
            lblVar.Text = "全局变量: " + VarBus.Count;
            MessageBox.Show((ok ? "重新初始化完成\n" : "初始化部分失败\n") + msg, "初始化");
        }

        // 数据模拟 / 实时采集 切换（原软件在登录前选择，此处并入系统菜单）
        private void M_ToggleMode()
        {
            App.SimulateMode = !App.SimulateMode;
            if (!App.SimulateMode)
                VarBus.ClearAcquired();   // 切到实时：清掉模拟模式填充的假数据，未采到的显示 0
            lblMode.Text = "模式: " + App.RunModeText;
            this.Text = "APS起动系统产品测控软件  [" + ProtocolVersion + "]  [" + App.RunModeText + "]";
            // 切模式要换共享变量通道：实时->PSP，模拟->进程内
            SharedVars.Close();
            SharedVars.Init(!App.SimulateMode);
            SharedVars.StartMirror(200);
            lblSv.Text = SharedVars.StatusText();
            App.Log("运行模式切换为 " + App.RunModeText);
        }

        // 原工程 State bar操作.vi（Action=Update_Sys_State）：状态栏系统状态文案
        public void SetSystemState(string msg)
        {
            if (lblSys != null && !lblSys.IsDisposed) lblSys.Text = msg == null ? "" : "系统状态: " + msg;
        }

        // APSC 供电电压设定：下发到 TDK 程控电源并写全局量
        private void M_SetVoltage()
        {
            string s = Prompt.Show(this, "APSC供电电压", "电压设定值（V）：",
                Devices.Power.SetVoltage.ToString("F2"));
            if (string.IsNullOrEmpty(s)) return;
            double v;
            if (!double.TryParse(s, out v)) { MessageBox.Show(this, "数值无效", "APSC供电电压"); return; }
            Devices.Power.SetVoltage = v;
            if (Devices.Power.Output) Devices.Power.Apply();
            VarBus.Set("电压设置", v, "V", "人工设定");
            App.Log("电压设置 " + v.ToString("F2") + " V" + (Devices.Power.Output ? "（已下发）" : "（待上电下发）"));
        }

        private void Tick()
        {
            riuPanel.RefreshValues();
            monitorPanel.RefreshValues();
            curvePanel.RefreshValues();
            commPanel.RefreshValues();
            if (calibPanel != null) calibPanel.RefreshValues();
            // 共享变量：采集量回写被测产品（每 10 拍≈1.2s），并取下位机发布的量
            SvBinding.PushAnalog(10);
            SvBinding.Pull();
            lblClock.Text = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        }

        // 采集线程：模拟模式跑全字段仿真；实时采集模式读 CHR429 板卡
        private void StartAcq()
        {
            if (App.SimulateMode)
            {
                lbl429.Text = "429信号: " + ProtocolRepo.Signals.Count + " [数据模拟]";
            }
            else
            {
                card429 = new Chr429Card(App.ExeDir);
                lbl429.Text = "429信号: " + ProtocolRepo.Signals.Count +
                    (card429.Simulated ? " [未检测到板卡，暂用仿真]" : " [CHR429实测]");
                // 实时模式才真正打开串口与 PXI 通道；无硬件时自动降级为模拟
                string devMsg = Devices.ConnectAll();
                string pxiMsg;
                PxiLink.Connect(out pxiMsg);
                App.Log(devMsg);
                App.Log(pxiMsg);
            }
            acqThread = new Thread(new ThreadStart(AcqLoop));
            acqThread.IsBackground = true; acqThread.Start();
        }
        private void AcqLoop()
        {
            int k = 0;
            const int intervalMs = 120;
            while (running)
            {
                k++;
                if (App.SimulateMode)
                {
                    // 数据模拟：全字段仿真，界面不留空白
                    SimEngine.Tick(k, intervalMs / 1000.0);
                    ProtocolRepo.Simulate(k);
                    RiuProtocol.Simulate(k);          // 422 报文：组帧 -> 解码 -> 写 VarBus
                    PxiLink.Poll(k);                  // 172 路 IO 采样（模拟模式内部仿真）
                    if (k % 5 == 0) Devices.Poll();   // 串口设备轮询（降频，避免占用）
                }
                else
                {
                    // 实时采集：读板卡真值；未接板卡时保持空值不动
                    if (card429 != null && !card429.Simulated)
                    {
                        card429.Poll();
                    }
                    PxiLink.Poll(k);
                    if (k % 5 == 0) Devices.Poll();
                    VarBus.Set("试验时间", TestSession.ElapsedSeconds);
                    VarBus.Set("计时（s）", k * intervalMs / 1000.0);
                }
                Thread.Sleep(intervalMs);
            }
        }
    }

    // 新版程序入口（由 build 脚本指定 --main FaithfulProgram 使用；默认仍走旧 Program）
    public static class FaithfulProgram
    {
        private static bool handlersInstalled;

        // 全局异常兜底：通讯 DLL / 串口 / 网络 / 界面刷新任何未捕获异常都落盘并提示，
        // 不再让 WinForms 未处理异常直接结束进程或留下“无响应”的假象。
        public static void InstallExceptionHandlers(bool ui)
        {
            if (handlersInstalled) return;
            handlersInstalled = true;
            AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e)
            {
                App.CrashLog("未处理异常(IsTerminating=" + e.IsTerminating + ")", e.ExceptionObject as Exception);
            };
            if (!ui) return;
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += delegate(object s, ThreadExceptionEventArgs e)
            {
                App.CrashLog("界面线程异常（已捕获，程序继续运行）", e.Exception);
                try
                {
                    MessageBox.Show("操作发生异常，已记录到 应用程序\\异常日志.log，软件继续运行：\r\n\r\n" +
                        (e.Exception == null ? "" : e.Exception.Message),
                        "通讯/界面异常", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                catch { }
            };
        }

        [STAThread]
        public static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            InstallExceptionHandlers(true);

            string msg; bool ok = InitModule.Run(out msg);
            string pmsg; ProtocolRepo.Load(out pmsg);
            VersionRules.Load();   // 协议版本规则表（名称/版本键/收发报文号/帧长）
            if (App.NewProtoEnabled) NewProtocolVersions.Ensure();   // 新协议版本表（仅分版 exe 使用）
            ProtocolState.Load();           // 当前生效协议：老版只认老协议，分版 exe 才识别新协议状态

            // 分版 exe：协议版本在编译期锁定（条件编译符号 PROTO_2019 / PROTO_2034），
            // 不依赖 exe 文件名——用户可随意改名，锁定依然有效。persist=false 不写库，
            // 因此两个分版 exe 共用一个 Access 库且互不干扰。
            // 普通版（无符号）行为不变，仍按库里「协议版本状态」决定当前协议。
#if PROTO_2019
            string lockKey = "2019";
#elif PROTO_2034
            string lockKey = "2034";
#else
            string lockKey = "";
#endif
            if (lockKey.Length > 0)
            {
                try
                {
                    string lockMsg;
                    bool lok = ProtocolState.SwitchToNew(lockKey, false, out lockMsg); // persist=false：不改库
                    if (lok) RiuMainWindow.NewUiStartProto = lockKey;   // 启动直接进入该版本新界面
                    App.Log("分版 exe 编译期锁定协议 " + lockKey + "：" + lockMsg + "（成功=" + lok + "）");
                }
                catch { } // 锁定失败时退回库状态，不影响主流程
            }

            string rmsg, iomsg;
            RiuProtocol.Load(out rmsg);
            IoConfig.Load(out iomsg);

            // TDMS 首次初始化预热：NI USI 首次建文件偶发 Out of memory（时序问题，
            // 初始化完成一次后即稳定）。进程早期先建+删临时文件，确保在任何通道
            // 打开之前完成初始化。
            TdmsStore.Warmup();

            // --setproto=<版本键|协议名|old>：命令行真实切换当前协议（写协议库状态表，运维/验证用）
            //   --setproto=2019 / 2034 / J4900-2019-A / 2034全电台 → 切到新协议
            //   --setproto=old → 停用新协议，回到「协议版本加载」表里的老协议
            for (int i = 0; i < args.Length; i++)
            {
                if (!args[i].StartsWith("--setproto=")) continue;
                string sv = args[i].Substring(11).Trim();
                string sm2;
                bool sok;
                if (sv == "old" || sv == "老协议")
                    sok = ProtocolState.SwitchToOld("", true, out sm2);
                else if (!App.NewProtoEnabled)
                {
                    sm2 = "老版软件不兼容 2019/2034 新协议，--setproto 仅支持 old";
                    sok = false;
                }
                else
                    sok = ProtocolState.SwitchToNew(sv, true, out sm2);
                Console.WriteLine(sm2);
                Environment.Exit(sok ? 0 : 2);
            }

            // --tdmscheck=<tdms文件>：只读浏览 TDMS 结构（组/通道/属性/条数/首末值），TDMS 落盘验收用
            for (int i = 0; i < args.Length; i++)
            {
                if (!args[i].StartsWith("--tdmscheck=")) continue;
                Console.WriteLine(TdmsStore.Verify(args[i].Substring(12).Trim('"')));
                Environment.Exit(0);
            }
            if (args.Length > 0 && args[0] == "--tdmsdiag")
            {
                Console.WriteLine(TdmsStore.Diag());
                Environment.Exit(0);
            }

            for (int i = 0; i < args.Length; i++)
            {
                if (args[i].StartsWith("--panel="))
                    FaithfulMainForm.StartPanel = args[i].Substring(8);
                else if (args[i].StartsWith("--ctab="))
                {
                    int t;
                    if (int.TryParse(args[i].Substring(7), out t)) CalibFaithfulPanel.StartTab = t;
                }
                else if (args[i].StartsWith("--rtab="))
                {
                    int t;
                    if (int.TryParse(args[i].Substring(7), out t)) RiuMainPanel.StartTab = t;
                }
                else if (args[i].StartsWith("--rsub="))
                {
                    int t;
                    if (int.TryParse(args[i].Substring(7), out t)) RiuMainPanel.StartSub = t;
                }
                else if (args[i].StartsWith("--nsub="))
                {
                    int t;
                    if (int.TryParse(args[i].Substring(7), out t)) NewRiuPanel.StartSub = t;
                }
                else if (args[i].StartsWith("--shotdelay="))
                {
                    int d;
                    if (int.TryParse(args[i].Substring(12), out d) && d > 0) shotDelayMs = d;
                }
            }

            // 单独打开某个界面/弹窗（用于界面核对）
            string dlg = "";
            for (int i = 0; i < args.Length; i++)
                if (args[i].StartsWith("--dialog=")) dlg = args[i].Substring(9);
            if (dlg.Length > 0)
            {
                // 新版布局（试作）：仅分版 exe 可用（老版软件不兼容 2019/2034）
                // --proto=2019/2034 临时切到对应协议（不写库）、--tab=N 指定页
                if (App.NewProtoEnabled && (dlg == "newlayout" || dlg == "unshown"))
                {
                    for (int i = 0; i < args.Length; i++)
                    {
                        if (args[i].StartsWith("--proto="))
                        {
                            string pm;
                            ProtocolState.SwitchToNew(args[i].Substring(8).Trim(), false, out pm);
                        }
                        else if (args[i].StartsWith("--tab="))
                        {
                            int t;
                            if (int.TryParse(args[i].Substring(6), out t)) NewLayoutForm.StartTab = t;
                        }
                    }
                }
                // 数据类界面：先跑几十拍仿真，便于核对满量变量时的显示效果
                bool withData = dlg == "glovar" || dlg == "monitor" || dlg == "curve"
                                || dlg == "comm429" || dlg == "calib" || dlg == "newlayout";
                if (withData)
                {
                    for (int k = 0; k < 40; k++)
                    {
                        SimEngine.Tick(k, 0.12);
                        if (Old429.IsActive) Old429State.Simulate(k); else ProtocolRepo.Simulate(k);
                        RiuProtocol.Simulate(k);
                        PxiLink.Poll(k);
                        if (k % 5 == 0) Devices.Poll();
                    }
                }
                Form f = null;
                if (dlg == "login") f = new LoginForm();
                else if (dlg == "ver") f = new VersionSelectForm();
                else if (dlg == "user") f = new UserAdminForm();
                else if (dlg == "check") f = new BoardSelfTestForm();
                else if (dlg == "about") f = new AboutForm();
                else if (dlg == "glovar") f = new UserSettingForm();
                else if (dlg == "varmon") f = new VarMonitorForm();
                else if (dlg == "commdebug") f = new CommDebugForm();
                else if (dlg == "commcenter")
                {
                    CommCenterForm cf = new CommCenterForm();
                    for (int i = 0; i < args.Length; i++)
                        if (args[i].StartsWith("--tab="))
                        {
                            int t;
                            if (int.TryParse(args[i].Substring(6), out t)) cf.StartTab = t;
                        }
                    f = cf;
                }
                else if (dlg == "monitor") f = new PanelWindow("产品电接口参数监控", new MonitorPanel());
                else if (dlg == "curve") f = new PanelWindow("产品参数曲线", new CurveFaithfulPanel());
                else if (dlg == "calib") f = new PanelWindow("系统校准", new CalibFaithfulPanel());
                else if (dlg == "comm429") f = new PanelWindow("429通信", new Comm429FaithfulPanel());
                else if (dlg == "replay")
                {
                    DataReplayForm rf = new DataReplayForm();
                    // --file=<数据记录_*.csv> 或 --file=<记录目录> 直接载入（界面核对用）
                    for (int i = 0; i < args.Length; i++)
                    {
                        if (args[i].StartsWith("--file=")) DataReplayForm.StartFile = args[i].Substring(7).Trim('"');
                        else if (args[i] == "--play") DataReplayForm.AutoPlay = true;
                    }
                    if (DataReplayForm.StartFile.Length > 0 && System.IO.Directory.Exists(DataReplayForm.StartFile))
                    {
                        string dir0 = DataReplayForm.StartFile;
                        string[] cs = System.IO.Directory.GetFiles(dir0, "数据记录_*.csv");
                        if (cs.Length == 0) cs = System.IO.Directory.GetFiles(dir0, "*.csv");
                        if (cs.Length > 0) DataReplayForm.StartFile = cs[0];
                    }
                    f = rf;
                }
                else if (dlg == "voltage") f = new PromptForm("程控电源",
                    "设置 APSC 供电电压（V），当前设定 " + Devices.Power.SetVoltage.ToString("0.0") + " V",
                    Devices.Power.SetVoltage.ToString("0.0"));
                else if (dlg == "splash") f = new SplashForm();
                else if (dlg == "newlayout" && App.NewProtoEnabled) f = new NewLayoutForm();
                else if (dlg == "unshown" && App.NewProtoEnabled) { NewLayoutForm nlf = new NewLayoutForm(); f = nlf.CreateUnshownForm(); }
                if (f != null)
                {
                    string shot = "";
                    for (int i = 0; i < args.Length; i++)
                        if (args[i].StartsWith("--shot=")) shot = args[i].Substring(7);
                    if (shot.Length > 0)
                    {
                        // 界面核对：再跑一段仿真并刷新面板，让曲线/列表里有历史数据可看
                        PanelWindow pw = f as PanelWindow;
                        if (withData && pw != null && pw.Content != null)
                        {
                            for (int k = 40; k < 220; k++)
                            {
                                SimEngine.Tick(k, 0.12);
                                if (Old429.IsActive) Old429State.Simulate(k); else ProtocolRepo.Simulate(k);
                                RiuProtocol.Simulate(k);
                                PxiLink.Poll(k);
                                PanelWindow.RefreshPanel(pw.Content);
                            }
                        }
                        ShotForm(f, shot);
                        return;
                    }
                    Application.Run(f); return;
                }
            }

            // 主界面外壳（RIU 总线 + 菜单栏弹窗）：--shell [--shot=路径]
            if (args.Length > 0 && args[0] == "--shell")
            {
                string shot = "";
                for (int i = 0; i < args.Length; i++)
                    if (args[i].StartsWith("--shot=")) shot = args[i].Substring(7);
                RiuMainWindow sw = new RiuMainWindow();
                if (shot.Length > 0) { ShotForm(sw, shot); return; }
                Application.Run(sw);
                return;
            }

            // 核心功能窗口：--core [--shot=路径]
            if (args.Length > 0 && args[0] == "--core")
            {
                string shot = "";
                CoreWindow w = new CoreWindow();
                for (int i = 0; i < args.Length; i++)
                {
                    if (args[i].StartsWith("--shot=")) shot = args[i].Substring(7);
                    else if (args[i].StartsWith("--coretab="))
                    {
                        int t;
                        if (int.TryParse(args[i].Substring(10), out t)) w.StartTab = t;
                    }
                }
                if (shot.Length > 0) { ShotForm(w, shot); return; }
                Application.Run(w);
                return;
            }

            // 数据记录自检：--rectest[=秒数]，跑一段仿真并录盘，打印记录目录供数据回放核对
            if (args.Length > 0 && args[0].StartsWith("--rectest"))
            {
                int sec = 4;
                int req = args[0].IndexOf('=');
                if (req > 0) int.TryParse(args[0].Substring(req + 1), out sec);
                if (sec < 1) sec = 4;
                if (sec > 60) sec = 60;
                // 走真实触发链：试验状态 → TestSession.Set(true) → StartLog 下发 + DataRecorder.Start()
                TestSession.Set(true);
                if (!DataRecorder.Recording)
                {
                    Console.WriteLine("数据记录启动失败：" + DataRecorder.LastError);
                    Environment.Exit(1);
                }
                DataRecorder.AddEvent("自检开始", "rectest 无人值守录制");
                int total = sec * 50;
                for (int k = 0; k < total; k++)
                {
                    SimEngine.Tick(k, 0.12);
                    ProtocolRepo.Simulate(k);
                    RiuProtocol.Simulate(k);
                    PxiLink.Poll(k);
                    if (k % 5 == 0) Devices.Poll();
                    DataRecorder.SampleTick();
                    if (k == total / 2) DataRecorder.AddEvent("手动标记", "中段标记");
                    System.Threading.Thread.Sleep(20);
                }
                DataRecorder.AddEvent("自检结束", "rectest 录制完成");
                TestSession.Set(false);      // 走真实停止链：StopLog 下发 + 事件 + 关文件
                if (DataRecorder.Recording) DataRecorder.Stop();
                Console.WriteLine("记录目录: " + DataRecorder.CurrentFolder);
                Console.WriteLine("数据文件: " + DataRecorder.CurrentFile);
                Console.WriteLine("采样条数: " + DataRecorder.SampleCount);
                CommHub.CloseAll();
                Environment.Exit(0);
            }

            // 核心通讯自检：--selftest[=轮询次数]，把每条通道的收发计数写到 selftest.txt
            if (args.Length > 0 && args[0].StartsWith("--selftest"))
            {
                int rounds = 20;
                int eq = args[0].IndexOf('=');
                if (eq > 0) int.TryParse(args[0].Substring(eq + 1), out rounds);
                if (rounds <= 0) rounds = 20;
                // 可选：--setversion=XX 走与 UI 版本选择相同的写库路径，便于验证版本切换后报文随之变化
                for (int a = 1; a < args.Length; a++)
                {
                    if (args[a].StartsWith("--setversion="))
                    {
                        string sv = args[a].Substring(13).Trim();
                        string smsg;
                        bool sok = CommHub.SetProtocolVersion(sv, out smsg);
                        Console.WriteLine("[版本切换] " + smsg + "（成功=" + sok + "）");
                        App.Log("[selftest 版本切换] " + smsg + " 成功=" + sok);
                    }
                }
                string report = CommHub.Selftest(rounds);
                string path = System.IO.Path.Combine(App.ExeDir, "selftest.txt");
                System.IO.File.WriteAllText(path, report, System.Text.Encoding.UTF8);
                Console.WriteLine(report);
                App.Log("核心通讯自检完成：" + path);
                CommHub.CloseAll();
                Environment.Exit(0);
            }

            // 版面自检：扫描各面板同级控件是否有部分重叠（压字/压框）
            if (args.Length > 0 && args[0] == "--audit")
            {
                Panel[] ps = { new RiuMainPanel(), new MonitorPanel(), new CurveFaithfulPanel(),
                               new CalibFaithfulPanel(), new Comm429FaithfulPanel(),
                               new NewLayoutPanel("2019"), new NewLayoutPanel("2034"), new NewRiuPanel("2019"), new NewRiuPanel("2034") };
                string[] names = { "RIU主界面", "参数监控", "产品参数曲线", "系统校准", "429通信",
                                   "新版2019界面", "新版2034界面", "旧2019界面", "旧2034界面" };
                System.Text.StringBuilder sb = new System.Text.StringBuilder();
                for (int i = 0; i < ps.Length; i++)
                {
                    sb.AppendLine("== " + names[i] + " ==");
                    ScanOverlap(ps[i], names[i], sb);
                    // 选项卡只显示当前页，逐页切过去再扫，避免漏查其它分页
                    System.Collections.Generic.List<TabControl> tcs = new System.Collections.Generic.List<TabControl>();
                    CollectTabs(ps[i], tcs);
                    foreach (TabControl tc in tcs)
                    {
                        for (int t = 0; t < tc.TabPages.Count; t++)
                        {
                            tc.SelectedIndex = t;
                            sb.AppendLine("-- " + names[i] + " / " + tc.TabPages[t].Text + " --");
                            ScanOverlap(tc.TabPages[t], names[i] + "/" + tc.TabPages[t].Text, sb);
                        }
                    }
                    ps[i].Dispose();
                }
                System.IO.File.WriteAllText(System.IO.Path.Combine(App.ExeDir, "audit.txt"),
                    sb.ToString(), System.Text.Encoding.UTF8);
                Console.WriteLine(sb.ToString());
                return;
            }

            // LabVIEW 共享引擎联调：--lvtest=<vi路径> [--lvset=控件=值;...] [--lvget=控件1,控件2]
            if (args.Length > 0 && args[0].StartsWith("--lvtest"))
            {
                string viPath = "";
                string setSpec = "", getSpec = "";
                bool onlyRun = false;
                for (int i = 0; i < args.Length; i++)
                {
                    if (args[i].StartsWith("--lvtest=")) viPath = args[i].Substring(9).Trim('"');
                    else if (args[i].StartsWith("--lvset=")) setSpec = args[i].Substring(8);
                    else if (args[i].StartsWith("--lvget=")) getSpec = args[i].Substring(8);
                    else if (args[i] == "--lvrun") onlyRun = true;
                }
                System.Text.StringBuilder lb = new System.Text.StringBuilder();
                string ver, err;
                if (!LabViewBridge.Connect(out ver, out err))
                {
                    lb.AppendLine("连接失败: " + err);
                }
                else
                {
                    lb.AppendLine("已连接 LabVIEW 自动化服务器, 版本=" + ver);
                    object vi = null;
                    try
                    {
                        if (viPath.Length > 0)
                        {
                            vi = LabViewBridge.OpenVi(viPath);
                            lb.AppendLine("已打开 VI: " + LabViewBridge.ViName(vi) + "  <-  " + viPath);
                            if (setSpec.Length > 0)
                            {
                                foreach (string kv in setSpec.Split(';'))
                                {
                                    if (kv.Trim().Length == 0) continue;
                                    int eq = kv.IndexOf('=');
                                    if (eq <= 0) continue;
                                    string n = kv.Substring(0, eq).Trim();
                                    string v = kv.Substring(eq + 1).Trim();
                                    object val = v;
                                    double d; bool b;
                                    if (v == "真" || v.Equals("true", StringComparison.OrdinalIgnoreCase)) val = true;
                                    else if (v == "假" || v.Equals("false", StringComparison.OrdinalIgnoreCase)) val = false;
                                    else if (double.TryParse(v, out d)) val = d;
                                    LabViewBridge.SetValue(vi, n, val);
                                    lb.AppendLine("  写入 " + n + " = " + val);
                                }
                            }
                            if (setSpec.Length > 0) LabViewBridge.Run(vi, true);
                            else if (onlyRun) LabViewBridge.Run(vi, true);
                            if (setSpec.Length > 0 || onlyRun) lb.AppendLine("VI 运行结束");
                            if (getSpec.Length > 0)
                            {
                                foreach (string n in getSpec.Split(','))
                                {
                                    if (n.Trim().Length == 0) continue;
                                    try { lb.AppendLine("  读取 " + n.Trim() + " = " + LabViewBridge.GetValue(vi, n.Trim())); }
                                    catch (Exception gex) { lb.AppendLine("  读取 " + n.Trim() + " 失败: " + gex.Message); }
                                }
                            }
                        }
                        else lb.AppendLine("未指定 VI 路径，仅验证连接");
                    }
                    catch (Exception ex)
                    {
                        lb.AppendLine("VI 调用异常: " + ex.Message + " (0x" + System.Runtime.InteropServices.Marshal.GetHRForException(ex).ToString("X8") + ")");
                    }
                    finally
                    {
                        LabViewBridge.ReleaseVi(ref vi);
                    }
                }
                System.IO.File.WriteAllText(System.IO.Path.Combine(App.ExeDir, "lvtest.txt"),
                    lb.ToString(), System.Text.Encoding.UTF8);
                Console.WriteLine(lb.ToString());
                return;
            }

            // 共享变量通道自检：--svtest [--psp] [--host=IP] [--svset=变量=值;...]
            if (args.Length > 0 && args[0].StartsWith("--svtest"))
            {
                bool usePsp = false;
                string host = "", setSpec = "", force = "";
                for (int i = 0; i < args.Length; i++)
                {
                    if (args[i] == "--psp") usePsp = true;
                    else if (args[i] == "--ds") { usePsp = true; force = "ds"; }
                    else if (args[i] == "--ni") { usePsp = true; force = "ni"; }
                    else if (args[i].StartsWith("--host=")) host = args[i].Substring(7);
                    else if (args[i].StartsWith("--svset=")) setSpec = args[i].Substring(8);
                }
                SharedVars.Host = host;
                SharedVars.Init(usePsp, force);
                System.Text.StringBuilder vb = new System.Text.StringBuilder();
                vb.AppendLine(SharedVars.SelfTest());
                if (setSpec.Length > 0)
                {
                    vb.AppendLine("-- 写入并读回 --");
                    foreach (string kv in setSpec.Split(';'))
                    {
                        if (kv.Trim().Length == 0) continue;
                        int eq = kv.IndexOf('=');
                        if (eq <= 0) continue;
                        string n = kv.Substring(0, eq).Trim();
                        string s = kv.Substring(eq + 1).Trim();
                        SvDef d = SharedVars.Find(n);
                        if (d == null) { vb.AppendLine("  " + n + ": 变量不存在"); continue; }
                        object val;
                        if (d.Type == SvType.Bool) val = (s == "真" || s.Equals("true", StringComparison.OrdinalIgnoreCase));
                        else if (d.Type == SvType.Double) { double dd = 0; double.TryParse(s, out dd); val = dd; }
                        else if (d.Type == SvType.UInt8) { byte bb = 0; byte.TryParse(s, out bb); val = bb; }
                        else val = s;
                        SharedVars.Write(n, val);
                        vb.AppendLine("  " + n + " 写入 " + SharedVars.Fmt(val) + " -> 读回 " + SharedVars.Fmt(SharedVars.Read(n)));
                    }
                }
                SharedVars.Close();
                System.IO.File.WriteAllText(System.IO.Path.Combine(App.ExeDir, "svtest.txt"), vb.ToString(), System.Text.Encoding.UTF8);
                Console.WriteLine(vb.ToString());
                return;
            }

            if (args.Length > 0 && args[0] == "--check")
            {
                Console.WriteLine(msg); Console.WriteLine(pmsg); Console.WriteLine(App.InitLog);
                Console.WriteLine("初始化: " + ok + " / 全局: " + VarBus.Count + " / 429信号: " + ProtocolRepo.Signals.Count);
                return;
            }
            for (int i = 0; i < args.Length; i++)
            {
                if (!args[i].StartsWith("--log=")) continue;
                System.IO.File.WriteAllText(args[i].Substring(6), App.InitLog, System.Text.Encoding.UTF8);
                return;
            }

            SplashForm splash = new SplashForm();
            splash.Show(); Application.DoEvents();
            Thread.Sleep(1200); splash.Close();

            // 自动登录（界面核对/无人值守）：--auto [--user=admin] [--pass=123456] [--shot=file]
            bool auto = false;
            bool uiNew = false;
            string au = "admin", ap = "123456";
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "--auto") auto = true;
                else if (args[i] == "--ui=new") uiNew = true;
                else if (args[i].StartsWith("--user=")) au = args[i].Substring(7);
                else if (args[i].StartsWith("--pass=")) ap = args[i].Substring(7);
            }
            if (auto)
            {
                UserInfo info; string lm;
                LoginModule.Check(au, ap, out info, out lm);
                App.CurrentUser = info;
                UserStats.Record(au);
                // --proto=<版本键|协议名>：新界面预选新协议（验证/无人值守用）——须在 ActivateNewUi 前设置
                for (int i = 0; i < args.Length; i++)
                {
                    if (args[i].StartsWith("--proto="))
                    {
                        // 分版 exe 协议编译期锁定；老版软件不含 2019/2034 —— --proto 一律忽略
                    }
                    else if (args[i] == "--sim")
                        App.SimulateMode = true;   // 验证/截图用：强制数据模拟模式（有模拟数据）
                    else if (args[i].StartsWith("--ntab="))
                    {
                        int t;
                        if (int.TryParse(args[i].Substring(7), out t)) { NewRiuPanel.StartTab = t; NewLayoutPanel.StartTab = t; }
                    }
                    else if (args[i].StartsWith("--nsub="))
                    {
                        int t;
                        if (int.TryParse(args[i].Substring(7), out t)) NewRiuPanel.StartSub = t;
                    }
                }
                RiuMainWindow m = new RiuMainWindow();
                // 只有 2019/2034 分版 exe 进入新界面；老版软件 --ui=new 也留在老界面
                if (App.LockedProto.Length > 0) m.ActivateNewUi();
                string sm = "";
                for (int i = 0; i < args.Length; i++)
                    if (args[i].StartsWith("--shot=")) sm = args[i].Substring(7);
                if (sm.Length > 0) { ShotForm(m, sm); Environment.Exit(0); }
                Application.Run(m);
                return;
            }

            // 正式流程：登录 → 协议版本选择 → 板卡自检 → 主界面（RIU 总线）
            // 与原工程启动序列一致：登录.vi 内部即调用板卡自检，版本选择在进入主界面前载入协议
            LoginForm login = new LoginForm();
            if (login.ShowDialog() != DialogResult.OK) return;

            // 1) 协议版本选择：普通版（老软件完整复制）走原流程「登录 → 协议版本选择 → 板卡自检 → 主界面」；
            //    2019 / 2034 分版 exe 协议在编译期锁定，不出现协议选择，登录后直接进入对应新界面。
            string lockedProto = App.LockedProto;
            if (lockedProto.Length > 0)
            {
                RiuMainWindow.NewUiStartProto = lockedProto;
                App.Log("启动-分版 exe 固定协议 " + lockedProto + "：跳过协议版本选择，直接进入对应新界面");
            }
            else
            {
                try
                {
                    VersionSelectForm vf = new VersionSelectForm();
                    if (vf.ShowDialog() == DialogResult.OK && !string.IsNullOrEmpty(vf.SelectedVersion))
                    {
                        string vm;
                        if (vf.SelectedNew)
                        {
                            // 新协议版本（2019 / 2034）：真切换后进主界面直接切到对应新界面
                            if (ProtocolState.SwitchToNew(vf.SelectedVersion, true, out vm))
                            {
                                RiuMainWindow.NewUiStartProto = ProtocolState.NewKey;
                                App.Log("启动-协议版本选择：" + vm);
                            }
                            else App.Log("启动-协议版本切换失败：" + vm);
                        }
                        else
                        {
                            if (ProtocolState.SwitchToOld(vf.SelectedVersion, true, out vm))
                                App.Log("启动-协议版本选择：" + vm);
                            else App.Log("启动-协议版本切换失败：" + vm + "（沿用当前版本）");
                        }
                    }
                }
                catch (Exception ex) { App.CrashLog("启动-协议版本选择异常", ex); }
            }

            // 2) 板卡自检：登录后、进主界面前执行（原工程顺序）
            try
            {
                BoardSelfTestForm bf = new BoardSelfTestForm();
                bf.ShowDialog();
            }
            catch (Exception ex) { App.CrashLog("启动-板卡自检异常", ex); }

            RiuMainWindow main = new RiuMainWindow();
            if (!string.IsNullOrEmpty(RiuMainWindow.NewUiStartProto)) main.ActivateNewUi();
            string shotMain = "";
            for (int i = 0; i < args.Length; i++)
                if (args[i].StartsWith("--shot=")) shotMain = args[i].Substring(7);
            if (shotMain.Length > 0) { ShotForm(main, shotMain); return; }
            Application.Run(main);
        }

        // 递归扫描：同一容器内两个可见子控件「部分相交」（既非包含、也不是包住）才算压字
        private static void CollectTabs(Control root, System.Collections.Generic.List<TabControl> outList)
        {
            foreach (Control c in root.Controls)
            {
                TabControl tc = c as TabControl;
                if (tc != null) outList.Add(tc);
                CollectTabs(c, outList);
            }
        }

        private static void ScanOverlap(Control parent, string path, System.Text.StringBuilder sb)
        {
            System.Collections.Generic.List<Control> kids = new System.Collections.Generic.List<Control>();
            foreach (Control c in parent.Controls)
                if (c.Visible && c.Width > 1 && c.Height > 1) kids.Add(c);

            for (int i = 0; i < kids.Count; i++)
            {
                for (int j = i + 1; j < kids.Count; j++)
                {
                    Rectangle ra = kids[i].Bounds, rb = kids[j].Bounds;
                    Rectangle r = Rectangle.Intersect(ra, rb);
                    if (r.Width <= 1 || r.Height <= 1) continue;
                    if (ra.Contains(rb) || rb.Contains(ra)) continue;   // 背景框包住内容属正常
                    // 原面板上有控件（如「试验状态」灯）有意压在选项卡标签条上，只遮住标签条不算压字
                    TabControl tca = kids[i] as TabControl, tcb = kids[j] as TabControl;
                    if (tca != null && InHeader(tca, ra, r)) continue;
                    if (tcb != null && InHeader(tcb, rb, r)) continue;
                    int area = r.Width * r.Height;
                    int minArea = Math.Min(ra.Width * ra.Height, rb.Width * rb.Height);
                    if (area * 100 / Math.Max(1, minArea) < 25) continue;
                    sb.AppendLine(path + " | " + Desc(kids[i]) + "  ∩  " + Desc(kids[j]) +
                                  "  = " + r.Width + "x" + r.Height);
                }
            }
            foreach (Control c in kids)
            {
                // 文字超出控件宽度/高度 → 报「文本截断」/「文字压高」。
                // 阈值放到 2px，覆盖用户实际看到的轻微遮挡；只查单行文本控件（Label/Button），
                // TextBox/DataGridView 多行内容由自身滚动/换行处理，不算遮挡。
                string txt = c.Text == null ? "" : c.Text.Trim();
                bool singleLine = (c is Label) || (c is Button);
                if (txt.Length > 0 && !c.AutoSize && singleLine)
                {
                    Size need = TextRenderer.MeasureText(txt, c.Font);
                    if (need.Width > c.Width + 2)
                        sb.AppendLine(path + " | 文本截断 " + Desc(c) + " 需宽 " + need.Width);
                    if (need.Height > c.Height + 2)
                        sb.AppendLine(path + " | 文字压高 " + Desc(c) + " 需高 " + need.Height);
                }
                // 数据表格：逐列核对表头与单元格文字是否被列宽截断
                DataGridView dg = c as DataGridView;
                if (dg != null) CheckGrid(dg, path, sb);
                // 控件超出父容器可视区
                if (c.Left + c.Width > parent.ClientSize.Width + 2 ||
                    c.Top + c.Height > parent.ClientSize.Height + 2)
                    sb.AppendLine(path + " | 超出父容器 " + Desc(c) + " 父=" +
                                  parent.ClientSize.Width + "x" + parent.ClientSize.Height);
            }
            foreach (Control c in kids) ScanOverlap(c, path + "/" + Desc(c), sb);
        }

        // 表格列宽自检：表头与各行单元格文字按实际字体测量，超出列宽即报「表格列截断」
        private static void CheckGrid(DataGridView dg, string path, System.Text.StringBuilder sb)
        {
            if (dg == null || dg.Columns.Count == 0) return;
            Font df = dg.DefaultCellStyle.Font ?? dg.Font;
            Font hf = dg.ColumnHeadersDefaultCellStyle.Font ?? dg.Font;
            for (int ci = 0; ci < dg.Columns.Count; ci++)
            {
                DataGridViewColumn col = dg.Columns[ci];
                int need = 0;
                string reason = "";
                DataGridViewCell hc = col.HeaderCell;
                string ht = hc.Value == null ? "" : hc.Value.ToString();
                if (ht.Length > 0)
                {
                    Font f = hc.Style.Font ?? hf;
                    int w = TextRenderer.MeasureText(ht, f).Width + 14;
                    if (w > need) { need = w; reason = "表头"; }
                }
                for (int r = 0; r < dg.Rows.Count; r++)
                {
                    object v = dg.Rows[r].Cells[ci].Value;
                    string s = v == null ? "" : v.ToString();
                    if (s.Length == 0) continue;
                    Font f = dg.Rows[r].Cells[ci].Style.Font ?? df;
                    int w = TextRenderer.MeasureText(s, f).Width + 12;
                    if (w > need) { need = w; reason = "单元格(" + s + ")"; }
                }
                if (need > col.Width)
                    sb.AppendLine(path + " | 表格列截断 [" + col.HeaderText + "] 列宽 " + col.Width +
                                  " 需 " + need + "（" + reason + "）");
            }
        }

        // 相交区域是否完全落在选项卡标签条内
        private static bool InHeader(TabControl tc, Rectangle tabR, Rectangle hit)
        {
            Rectangle head = new Rectangle(tabR.Left, tabR.Top, tabR.Width, tc.ItemSize.Height + 2);
            return head.Contains(hit);
        }

        private static string Desc(Control c)
        {
            string t = c.Text ?? "";
            t = t.Replace("\r", " ").Replace("\n", " ");
            if (t.Length > 12) t = t.Substring(0, 12);
            return c.GetType().Name + "[" + t + "]@" + c.Left + "," + c.Top + " " + c.Width + "x" + c.Height;
        }

        // 界面核对用：把窗体自身渲染成 PNG（不受其它窗口遮挡）
        private static int shotDelayMs = 400;

        private static void ShotForm(Form f, string path)
        {
            f.StartPosition = FormStartPosition.Manual;
            f.Location = new Point(0, 0);
            f.Show();
            Application.DoEvents();
            // 边等边泵消息：让定时器与采集线程继续跑，便于核对动态界面
            int waited = 0;
            while (waited < shotDelayMs)
            {
                Application.DoEvents();
                System.Threading.Thread.Sleep(50);
                waited += 50;
            }
            Application.DoEvents();
            Bitmap bmp = new Bitmap(f.Width, f.Height);
            f.DrawToBitmap(bmp, new Rectangle(0, 0, f.Width, f.Height));
            bmp.Save(path, System.Drawing.Imaging.ImageFormat.Png);
            bmp.Dispose();
            RiuMainWindow.SkipCloseConfirm = true;
            f.Close();
        }
    }
}
