using System;
using System.Drawing;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace ProductCtrl
{
    public class MainForm : Form
    {
        private TabControl tab;
        private TextBox tbVars;
        private long lastVarVersion = 0;
        private volatile bool running = true;
        private Thread acqThread;
        private Chr429Card card429;

        public MainForm()
        {
            this.Text = "APS起动系统试验台产品测控软件 (C# 重构版)";
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Size = new Size(1060, 720);

            MenuStrip menu = new MenuStrip();
            ToolStripMenuItem mSys = new ToolStripMenuItem("系统");
            mSys.DropDownItems.Add("重新初始化", null, new EventHandler(M_Reinit));
            mSys.DropDownItems.Add("查看初始化日志", null, new EventHandler(M_Log));
            mSys.DropDownItems.Add("退出", null, new EventHandler(M_Exit));
            menu.Items.Add(mSys);
            ToolStripMenuItem mAbout = new ToolStripMenuItem("关于");
            mAbout.Click += new EventHandler(M_About);
            menu.Items.Add(mAbout);
            this.MainMenuStrip = menu;

            tab = new TabControl();
            tab.Dock = DockStyle.Fill;
            AddTab("板卡监测 / 全局状态", new BoardPanel());
            AddTab("429协议信号（含新增）", new SignalPanel());
            AddTab("实时曲线", new CurvePanel());
            AddTab("计量校准", new CalibPanel());

            tbVars = new TextBox();
            tbVars.Multiline = true;
            tbVars.ReadOnly = true;
            tbVars.Dock = DockStyle.Fill;
            tbVars.ScrollBars = ScrollBars.Both;
            tbVars.Font = new Font("Consolas", 9);
            AddTab("全局变量监视", tbVars);

            StatusStrip ss = new StatusStrip();
            ss.Items.Add(new ToolStripStatusLabel("用户: " + (App.CurrentUser == null ? "未登录" : App.CurrentUser.Name)));
            ss.Items.Add(new ToolStripStatusLabel("权限: " + (App.CurrentUser == null ? "-" : App.CurrentUser.Right)));
            ss.Items.Add(new ToolStripStatusLabel("全局变量: " + VarBus.Count));
            ss.Items.Add(new ToolStripStatusLabel("429信号: " + ProtocolRepo.Signals.Count +
                (card429 != null ? (card429.Simulated ? " [仿真]" : " [CHR429实测]") : "")));

            this.Controls.Add(tab);
            this.Controls.Add(ss);
            this.Controls.Add(menu);

            System.Windows.Forms.Timer tv = new System.Windows.Forms.Timer(); tv.Interval = 800;
            tv.Tick += new EventHandler(Tv_Tick); tv.Start();

            StartSimAcq();
            this.FormClosing += new FormClosingEventHandler(MainForm_FormClosing);
        }

        private void AddTab(string title, Control content)
        {
            TabPage p = new TabPage(title);
            content.Dock = DockStyle.Fill;
            p.Controls.Add(content);
            tab.Controls.Add(p);
        }

        private void Tv_Tick(object sender, EventArgs e)
        {
            // 全局值变化检测驱动刷新，无队列
            long all = 0;
            foreach (string n in VarBus.Names) all += VarBus.Version(n);
            if (all == lastVarVersion) return;
            lastVarVersion = all;

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("全局变量总数: " + VarBus.Count);
            sb.AppendLine("--------------------------------------------------");
            foreach (string n in VarBus.Names)
            {
                object v = VarBus.Get(n);
                sb.AppendLine(n.PadRight(34) + " v" + VarBus.Version(n) + "  " + (v == null ? "<null>" : v.ToString()));
            }
            tbVars.Text = sb.ToString();
        }

        // 采集线程：优先读真实 CHR429 板卡；无板卡时用协议信号仿真
        // 两条路径都把值写进 VarBus / 信号对象，界面靠版本号变化检测刷新，无队列
        private void StartSimAcq()
        {
            // 探测 CHR429 驱动（在工程 429通信 与 硬件驱动和协议 目录下找 dll）
            string dllDir = Find429DllDir();
            card429 = new Chr429Card(dllDir);
            App.Log("429板卡: " + card429.Status);
            acqThread = new Thread(new ThreadStart(AcqLoop));
            acqThread.IsBackground = true;
            acqThread.Start();
        }

        private string Find429DllDir()
        {
            string[] dirs = new string[] {
                Path.Combine(App.ExeDir, "..", "硬件驱动和协议", "CHR32XXX", "Labview", "VIs", "VIs"),
                @"C:\Users\heiyashi\Desktop\161\产品测控软件\硬件驱动和协议\CHR32XXX\Labview\VIs\VIs",
                Path.Combine(App.ExeDir, "..", "产品测控软件 - 副本", "上位机程序", "429通信", "神州飞航429_88", "AEC429_PCI_88S3"),
                App.ExeDir,
            };
            foreach (string d in dirs)
            {
                try { if (File.Exists(Path.Combine(Path.GetFullPath(d), "CHR429.dll"))) return Path.GetFullPath(d); }
                catch { }
            }
            return App.ExeDir;
        }

        private void AcqLoop()
        {
            int k = 0;
            Random rnd = new Random();
            while (running)
            {
                if (card429 != null && !card429.Simulated)
                {
                    // 真实板卡：读 FIFO 里的 429 字，按标号解码
                    uint[] words = card429.ReadWords(256);
                    foreach (uint w in words)
                    {
                        ArincSignal sig = ProtocolRepo.OnWord(w);
                        if (sig != null) CurvePanel.PushSample(sig.Label % 8, sig.Value);
                    }
                }
                else
                {
                    // 仿真：按协议信号定义写值，界面照常刷新
                    ProtocolRepo.Simulate(k);
                    for (int i = 0; i < 8; i++)
                    {
                        double v = 20 + 10 * Math.Sin((k + i * 5) / 30.0) + rnd.NextDouble() * 0.5;
                        CurvePanel.PushSample(i, v);
                    }
                }
                k++;
                Thread.Sleep(100);
            }
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            running = false;
            if (card429 != null) card429.Dispose();
        }

        private void M_Reinit(object sender, EventArgs e)
        {
            string msg;
            if (InitModule.Run(out msg))
                MessageBox.Show(msg + "\n全局变量已重建 " + VarBus.Count + " 项。", "初始化");
            else
                MessageBox.Show(msg + "\n" + App.InitLog, "初始化", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private void M_Log(object sender, EventArgs e)
        {
            MessageBox.Show(App.InitLog, "初始化日志");
        }

        private void M_Exit(object sender, EventArgs e)
        {
            this.Close();
        }

        private void M_About(object sender, EventArgs e)
        {
            MessageBox.Show("C# 重构版\n\n架构：启动一次读取 INI + 11 张数据库表 + 4 类信号 CSV 到全局；\n各模块从全局取值，靠版本号变化检测刷新，不使用队列。", "关于");
        }
    }

    public static class Program
    {
        [STAThread]
        public static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            FaithfulProgram.InstallExceptionHandlers(true);

            string msg;
            bool ok = InitModule.Run(out msg);
            // 加载通讯协议信号（含新增 429 信号）
            string pmsg;
            bool pok = ProtocolRepo.Load(out pmsg);
            // 加载协议版本规则（名称/版本键/收发报文号/帧长，来自用户可编辑的协议版本规则表）
            string vmsg = VersionRules.Load();

            if (args.Length > 0 && args[0] == "--check")
            {
                Console.WriteLine(msg);
                Console.WriteLine(pmsg);
                Console.WriteLine(App.InitLog);
                Console.WriteLine("初始化状态: " + ok + " / 协议信号: " + pok);
                Console.WriteLine("全局变量: " + VarBus.Count + " / 429信号: " + ProtocolRepo.Signals.Count);
                return;
            }

            if (!ok)
            {
                if (MessageBox.Show("初始化部分失败：\n" + App.InitLog + "\n仍要继续吗？", "初始化警告",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            }

            // 登录 → 协议版本选择 → 板卡自检 → 主界面（与原工程启动序列一致）
            LoginForm login = new LoginForm();
            if (login.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    VersionSelectForm vf = new VersionSelectForm();
                    if (vf.ShowDialog() == DialogResult.OK && !string.IsNullOrEmpty(vf.SelectedVersion))
                    {
                        string vm;
                        if (CommHub.SetProtocolVersion(vf.SelectedVersion, out vm))
                            App.Log("启动-协议版本选择：" + vf.SelectedText + " → " + CommHub.ProtocolVersion);
                        else
                            App.Log("启动-协议版本写库失败：" + vm + "（沿用当前版本）");
                    }
                }
                catch (Exception ex) { App.CrashLog("启动-协议版本选择异常", ex); }

                try
                {
                    BoardSelfTestForm bf = new BoardSelfTestForm();
                    bf.ShowDialog();
                }
                catch (Exception ex) { App.CrashLog("启动-板卡自检异常", ex); }

                Application.Run(new MainForm());
            }
        }
    }
}
