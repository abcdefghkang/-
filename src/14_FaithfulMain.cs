using System;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace ApscTest
{
    // 启动画面（对应 "Start up VI.vi"）
    public class SplashForm : Form
    {
        public SplashForm()
        {
            this.FormBorderStyle = FormBorderStyle.None;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Size = new Size(560, 300);
            this.BackColor = Color.FromArgb(28, 62, 100);
            Label name = new Label();
            name.Text = "APS起动系统产品测控软件";
            name.Font = new Font("Microsoft YaHei", 22, FontStyle.Bold);
            name.ForeColor = Color.White; name.TextAlign = ContentAlignment.MiddleCenter;
            name.Dock = DockStyle.Fill; this.Controls.Add(name);
            Label company = new Label();
            company.Text = "产品运转测控 · C# 重构版";
            company.Font = new Font("Microsoft YaHei", 11);
            company.ForeColor = Color.FromArgb(180, 205, 235); company.TextAlign = ContentAlignment.BottomCenter;
            company.Dock = DockStyle.Bottom; company.Height = 50; this.Controls.Add(company);
        }
    }

    // 协议版本选择（对应 "电子控制器协议版本选择.vi"）
    public class VersionSelectForm : Form
    {
        public string SelectedVersion = "2019 / 2034";
        public VersionSelectForm()
        {
            this.Text = "电子控制器协议版本选择";
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.Size = new Size(460, 360);
            this.BackColor = Ui.Bg;

            Panel g = Ui.Group("选择协议版本", 20, 20, 410, 250);
            string[] vers = { "429 - 88", "2019 / 2034", "APSC 20A_C", "APSC 20A",
                              "控制器 -1B (128)", "控制器 -1A (090)", "控制器 -1B (098)" };
            RadioButton[] rb = new RadioButton[vers.Length];
            for (int i = 0; i < vers.Length; i++)
            {
                rb[i] = new RadioButton();
                rb[i].Text = vers[i]; rb[i].Font = Ui.F;
                rb[i].Location = new Point(24, 30 + i * 30); rb[i].Size = new Size(370, 26);
                rb[i].CheckedChanged += delegate(object s, EventArgs e)
                {
                    if (((RadioButton)s).Checked) SelectedVersion = ((RadioButton)s).Text;
                };
                g.Controls.Add(rb[i]);
            }
            rb[1].Checked = true;
            this.Controls.Add(g);

            Button ok = Ui.Btn("确 定", 250, 285, 90, 32);
            ok.DialogResult = DialogResult.OK; this.Controls.Add(ok);
            Button can = Ui.Btn("取 消", 350, 285, 80, 32);
            can.DialogResult = DialogResult.Cancel; this.Controls.Add(can);
            this.AcceptButton = ok;
        }
    }

    // ============================================================
    // 主窗体：按原软件界面组织，菜单/工具栏切换 6 大功能界面
    // ============================================================
    public class FaithfulMainForm : Form
    {
        private Panel content;
        private StatusStrip status;
        private ToolStripStatusLabel lblUser, lblRight, lblVar, lbl429, lblClock;
        private volatile bool running = true;
        private Thread acqThread;
        private Chr429Card card429;
        private RiuMainPanel riuPanel;
        private MonitorPanel monitorPanel;
        private CurveFaithfulPanel curvePanel;
        private CalibFaithfulPanel calibPanel;
        private Comm429FaithfulPanel commPanel;
        private Control current;
        public string ProtocolVersion = "2019 / 2034";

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
            menu.Items.Add(mView);
            ToolStripMenuItem mSys = new ToolStripMenuItem("系统");
            mSys.DropDownItems.Add("协议版本选择", null, delegate { M_Version(); });
            mSys.DropDownItems.Add("重新初始化", null, delegate { M_Reinit(); });
            mSys.DropDownItems.Add("查看初始化日志", null, delegate { MessageBox.Show(App.InitLog, "初始化日志"); });
            mSys.DropDownItems.Add("退出", null, delegate { this.Close(); });
            menu.Items.Add(mSys);
            ToolStripMenuItem mAbout = new ToolStripMenuItem("关于");
            mAbout.Click += delegate { MessageBox.Show("APS起动系统产品测控软件 — C# 重构版\n\n按原 LabVIEW 前面板分区与标签重建。\n启动一次读取 INI + 11 张数据库表 + 信号 CSV 到全局，各模块从全局取值，靠值变化检测刷新。", "关于"); };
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
            this.Controls.Add(content);

            status = new StatusStrip();
            lblUser = new ToolStripStatusLabel("用户: " + (App.CurrentUser == null ? "未登录" : App.CurrentUser.Name));
            lblRight = new ToolStripStatusLabel("权限: " + (App.CurrentUser == null ? "-" : App.CurrentUser.Right));
            lblVar = new ToolStripStatusLabel("全局变量: " + VarBus.Count);
            lbl429 = new ToolStripStatusLabel("429信号: " + ProtocolRepo.Signals.Count);
            lblClock = new ToolStripStatusLabel("");
            status.Items.Add(lblUser); status.Items.Add(lblRight);
            status.Items.Add(new ToolStripStatusLabel("模式: " + App.RunModeText));
            status.Items.Add(lblVar);
            status.Items.Add(lbl429); status.Items.Add(new ToolStripStatusLabel("     ")); status.Items.Add(lblClock);
            this.Controls.Add(status);
            this.Controls.Add(bar);
            this.Controls.Add(menu);

            ShowPanel("riu");

            // 采集/刷新定时器：值变化检测驱动，无队列
            System.Windows.Forms.Timer t = new System.Windows.Forms.Timer(); t.Interval = 120;
            t.Tick += delegate { Tick(); }; t.Start();

            StartAcq();
            this.FormClosing += delegate { running = false; if (card429 != null) card429.Dispose(); };
        }

        private void ShowPanel(string k)
        {
            Control target = null;
            if (k == "riu") target = riuPanel;
            else if (k == "monitor") target = monitorPanel;
            else if (k == "curve") target = curvePanel;
            else if (k == "calib") target = calibPanel;
            else if (k == "comm") target = commPanel;
            if (target == null) return;
            if (current != null) current.Visible = false;
            if (!content.Controls.Contains(target)) { target.Dock = DockStyle.Fill; content.Controls.Add(target); }
            target.Visible = true; target.BringToFront(); current = target;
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

        private void Tick()
        {
            riuPanel.RefreshValues();
            monitorPanel.RefreshValues();
            curvePanel.RefreshValues();
            commPanel.RefreshValues();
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
                }
                else
                {
                    // 实时采集：读板卡真值；未接板卡时保持空值不动
                    if (card429 != null && !card429.Simulated)
                    {
                        card429.Poll();
                    }
                    VarBus.Set("试验时间", k * intervalMs / 1000.0);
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

            if (args.Length > 0 && args[0] == "--check")
            {
                Console.WriteLine(msg); Console.WriteLine(pmsg); Console.WriteLine(App.InitLog);
                Console.WriteLine("初始化: " + ok + " / 全局: " + VarBus.Count + " / 429信号: " + ProtocolRepo.Signals.Count);
                return;
            }

            SplashForm splash = new SplashForm();
            splash.Show(); Application.DoEvents();
            Thread.Sleep(1200); splash.Close();

            VersionSelectForm vs = new VersionSelectForm();
            if (vs.ShowDialog() != DialogResult.OK) return;

            LoginForm login = new LoginForm();
            if (login.ShowDialog() == DialogResult.OK)
            {
                FaithfulMainForm main = new FaithfulMainForm();
                main.ProtocolVersion = vs.SelectedVersion;
                main.Text = "APS起动系统产品测控软件  [" + vs.SelectedVersion + "]";
                Application.Run(main);
            }
        }
    }
}
