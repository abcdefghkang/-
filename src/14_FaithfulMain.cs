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
        private ToolStripStatusLabel lblUser, lblRight, lblVar, lbl429, lblClock, lblMode, lblSv;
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
        public string ProtocolVersion = "2019 / 2034";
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
            mView.DropDownItems.Add("429通信", null, delegate { ShowPanel("comm"); });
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
            bar.Items.Add(new ToolStripButton("429通信", null, delegate { ShowPanel("comm"); }));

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
            status.Items.Add(lblUser); status.Items.Add(lblRight);
            status.Items.Add(lblMode);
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
                ProtocolVersion = f.SelectedVersion;
                this.Text = "APS起动系统产品测控软件  [" + ProtocolVersion + "]";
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

        // APSC 供电电压设定：下发到 TDK 程控电源并写全局量
        private void M_SetVoltage()
        {
            string s = Prompt.Show(this, "APSC供电电压", "电压设定值（V）：",
                Devices.Power.SetVoltage.ToString("F2"));
            if (string.IsNullOrEmpty(s)) return;
            double v;
            if (!double.TryParse(s, out v)) { MessageBox.Show(this, "数值无效", "APSC供电电压"); return; }
            Devices.Power.SetVoltage = v;
            Devices.Power.Apply();
            VarBus.Set("电压设置", v, "V", "人工设定");
            App.Log("电压设置下发 " + v.ToString("F2") + " V");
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
        [STAThread]
        public static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            string msg; bool ok = InitModule.Run(out msg);
            string pmsg; ProtocolRepo.Load(out pmsg);
            string rmsg, iomsg;
            RiuProtocol.Load(out rmsg);
            IoConfig.Load(out iomsg);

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
                // 数据类界面：先跑几十拍仿真，便于核对满量变量时的显示效果
                bool withData = dlg == "glovar" || dlg == "monitor" || dlg == "curve"
                                || dlg == "comm429" || dlg == "calib";
                if (withData)
                {
                    for (int k = 0; k < 40; k++)
                    {
                        SimEngine.Tick(k, 0.12);
                        ProtocolRepo.Simulate(k);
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
                else if (dlg == "commcenter") f = new CommCenterForm();
                else if (dlg == "monitor") f = new PanelWindow("产品电接口参数监控", new MonitorPanel());
                else if (dlg == "curve") f = new PanelWindow("产品参数曲线", new CurveFaithfulPanel());
                else if (dlg == "calib") f = new PanelWindow("系统校准", new CalibFaithfulPanel());
                else if (dlg == "comm429") f = new PanelWindow("429通信", new Comm429FaithfulPanel());
                else if (dlg == "splash") f = new SplashForm();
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
                                ProtocolRepo.Simulate(k);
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

            // 核心通讯自检：--selftest[=轮询次数]，把每条通道的收发计数写到 selftest.txt
            if (args.Length > 0 && args[0].StartsWith("--selftest"))
            {
                int rounds = 20;
                int eq = args[0].IndexOf('=');
                if (eq > 0) int.TryParse(args[0].Substring(eq + 1), out rounds);
                if (rounds <= 0) rounds = 20;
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
                               new CalibFaithfulPanel(), new Comm429FaithfulPanel() };
                string[] names = { "RIU主界面", "参数监控", "产品参数曲线", "系统校准", "429通信" };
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
            string au = "admin", ap = "123456";
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "--auto") auto = true;
                else if (args[i].StartsWith("--user=")) au = args[i].Substring(7);
                else if (args[i].StartsWith("--pass=")) ap = args[i].Substring(7);
            }
            if (auto)
            {
                UserInfo info; string lm;
                LoginModule.Check(au, ap, out info, out lm);
                App.CurrentUser = info;
                UserStats.Record(au);
                RiuMainWindow m = new RiuMainWindow();
                string sm = "";
                for (int i = 0; i < args.Length; i++)
                    if (args[i].StartsWith("--shot=")) sm = args[i].Substring(7);
                if (sm.Length > 0) { ShotForm(m, sm); return; }
                Application.Run(m);
                return;
            }

            // 正式流程：登录 → 直接进主界面（RIU 总线），其它界面从菜单栏弹独立窗口
            LoginForm login = new LoginForm();
            if (login.ShowDialog() != DialogResult.OK) return;

            RiuMainWindow main = new RiuMainWindow();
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
                // 控件超出父容器可视区
                if (c.Left + c.Width > parent.ClientSize.Width + 2 ||
                    c.Top + c.Height > parent.ClientSize.Height + 2)
                    sb.AppendLine(path + " | 超出父容器 " + Desc(c) + " 父=" +
                                  parent.ClientSize.Width + "x" + parent.ClientSize.Height);
            }
            foreach (Control c in kids) ScanOverlap(c, path + "/" + Desc(c), sb);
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
            f.Close();
        }
    }
}
