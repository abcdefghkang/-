using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace ProductCtrl
{
    // ============================================================
    // 主界面外壳：RIU 总线界面常驻窗口，其它界面从菜单栏弹出独立窗口
    //   界面：参数监控 / 参数曲线 / 系统校准 / 429通信 / 链路状态（核心）
    //   通讯：通讯调试…（改上下位机地址、端口、429 通道、串口参数）、自检、重开通道
    //   系统：用户管理 / 板卡自检 / 协议版本 / 全局变量 / 初始化日志 / 运行模式 / 退出
    // ============================================================
    public sealed class RiuMainWindow : Form
    {
        private readonly RiuMainPanel riu = new RiuMainPanel();
        private readonly int designW;
        private readonly int designH;
        private ToolStripStatusLabel lblUser, lblRight, lblMode, lblComm, lblClock;
        private System.Windows.Forms.Timer timer;
        private int tick;
        private DateTime lastClock = DateTime.MinValue;
        private bool exitConfirmed = false;   // 菜单“退出”已确认，OnFormClosing 不再重复弹框

        public RiuMainWindow()
        {
            designW = riu.Width;
            designH = riu.Height;
            string ver = CommHub.ReadProtocolVersion();
            Text = "APS起动系统产品测控软件  [" + ver + "]  [" + App.RunModeText + "]";
            AutoScaleMode = AutoScaleMode.None;
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            ClientSize = new Size(Math.Min(riu.Width, wa.Width), Math.Min(riu.Height + 56, wa.Height));
            MinimumSize = new Size(1024, 680);
            // 最大化：客户区正好等于工作区（1920x1080 屏 + 任务栏），面板按 1:1 显示不被缩放
            WindowState = FormWindowState.Maximized;
            BackColor = Ui.Face;

            MenuStrip menu = new MenuStrip();
            menu.Font = Ui.F;
            menu.BackColor = Ui.Face;
            menu.RenderMode = ToolStripRenderMode.System;
            ToolStripMenuItem mView = new ToolStripMenuItem("界面");
            mView.DropDownItems.Add("产品电接口参数监控", null, delegate { OpenPanel("产品电接口参数监控", new MonitorPanel()); });
            mView.DropDownItems.Add("产品参数曲线", null, delegate { OpenPanel("产品参数曲线", new CurveFaithfulPanel()); });
            mView.DropDownItems.Add("系统校准", null, delegate { OpenPanel("系统校准", new CalibFaithfulPanel()); });
            mView.DropDownItems.Add("429通信", null, delegate { OpenPanel("429通信", new Comm429FaithfulPanel()); });
            mView.DropDownItems.Add(new ToolStripSeparator());
            mView.DropDownItems.Add("链路状态总览", null, delegate { new CoreWindow().Show(this); });
            menu.Items.Add(mView);

            ToolStripMenuItem mComm = new ToolStripMenuItem("通讯");
            mComm.DropDownItems.Add("通讯调试…", null, delegate { ShowCommDebug(); });
            mComm.DropDownItems.Add("通讯自检（生成报告）", null, delegate { RunSelftest(); });
            mComm.DropDownItems.Add(new ToolStripSeparator());
            mComm.DropDownItems.Add("按当前参数重开全部通道", null, delegate { ReopenComm(); });
            menu.Items.Add(mComm);

            ToolStripMenuItem mSys = new ToolStripMenuItem("系统");
            mSys.DropDownItems.Add("切换用户（重新登录）", null, delegate { M_Relogin(); });
            mSys.DropDownItems.Add(new ToolStripSeparator());
            mSys.DropDownItems.Add("协议版本选择", null, delegate { M_Version(); });
            mSys.DropDownItems.Add("用户管理", null, delegate { UserAdminForm f = new UserAdminForm(); f.ShowDialog(this); });
            mSys.DropDownItems.Add("用户管理设置", null, delegate { UserSettingForm f = new UserSettingForm(); f.ShowDialog(this); });
            mSys.DropDownItems.Add("板卡自检", null, delegate { BoardSelfTestForm f = new BoardSelfTestForm(); f.ShowDialog(this); });
            mSys.DropDownItems.Add("全局变量监视", null, delegate { VarMonitorForm.ShowWindow(this); });
            mSys.DropDownItems.Add("查看初始化日志", null, delegate { MessageBox.Show(this, App.InitLog, "初始化日志"); });
            mSys.DropDownItems.Add("设置APSC供电电压…", null, delegate { M_SetVoltage(); });
            mSys.DropDownItems.Add("切换运行模式（数据模拟 / 实时采集）", null, delegate { M_ToggleMode(); });
            mSys.DropDownItems.Add("重新初始化", null, delegate { M_Reinit(); });
            mSys.DropDownItems.Add("退出", null, delegate { exitConfirmed = true; Close(); });
            menu.Items.Add(mSys);

            ToolStripMenuItem mAbout = new ToolStripMenuItem("关于");
            mAbout.Click += delegate { AboutForm f = new AboutForm(); f.ShowDialog(this); };
            menu.Items.Add(mAbout);
            MainMenuStrip = menu;

            StatusStrip status = new StatusStrip();
            status.BackColor = Ui.Face;
            status.Font = Ui.FS;
            status.ForeColor = Ui.Text;
            status.RenderMode = ToolStripRenderMode.System;
            lblUser = new ToolStripStatusLabel("用户: " + (App.CurrentUser == null ? "未登录" : App.CurrentUser.Name));
            lblRight = new ToolStripStatusLabel("权限: " + (App.CurrentUser == null ? "-" : App.CurrentUser.Right));
            lblMode = new ToolStripStatusLabel("模式: " + App.RunModeText);
            lblComm = new ToolStripStatusLabel("通讯: 未启动");
            lblClock = new ToolStripStatusLabel("");
            status.Items.Add(lblUser);
            status.Items.Add(lblRight);
            status.Items.Add(lblMode);
            status.Items.Add(new ToolStripStatusLabel("    "));
            status.Items.Add(lblComm);
            status.Items.Add(new ToolStripStatusLabel("        "));
            status.Items.Add(lblClock);

            // 停靠顺序：先加填充区，再加菜单/状态栏，菜单与状态栏才会各占自己的边
            Panel host = new Panel();
            host.Dock = DockStyle.Fill;
            host.BackColor = Ui.Face;
            host.AutoScroll = true;
            riu.Location = new Point(0, 0);
            host.Controls.Add(riu);
            Controls.Add(host);
            Controls.Add(status);
            Controls.Add(menu);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            FitPanel();
            CommHub.OpenAll();
            timer = new System.Windows.Forms.Timer();
            timer.Interval = 100;
            timer.Tick += delegate { Tick(); };
            timer.Start();
            RefreshStatus();
        }

        // RIU 面板按原设计尺寸绘制；窗口小于面板时按宽度/高度分别铺满，
        // 分区位置与原面板一致，右侧不再留一条空白
        private void FitPanel()
        {
            Control host = riu.Parent;
            int aw = host == null ? 0 : host.ClientSize.Width;
            int ah = host == null ? 0 : host.ClientSize.Height;
            if (aw < 300 || ah < 300 || designW <= 0 || designH <= 0) return;
            if (aw == riu.Width && ah == riu.Height) return;
            Ui.FitStretch(riu, designW, designH, aw, ah);
            riu.Size = new Size(aw, ah);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            // 点标题栏 X（UserClosing）先确认，避免误触导致程序瞬间消失、看起来像“闪退”。
            // 菜单“退出”已设 exitConfirmed；系统关机等其它 CloseReason 不拦截。
            if (e.CloseReason == CloseReason.UserClosing && !exitConfirmed)
            {
                DialogResult r = MessageBox.Show(this, "确定要退出产品测控软件吗？",
                    "退出确认", MessageBoxButtons.YesNo, MessageBoxIcon.Question,
                    MessageBoxDefaultButton.Button2);
                if (r != DialogResult.Yes) { e.Cancel = true; return; }
                exitConfirmed = true;
            }
            if (timer != null) timer.Stop();
            CommHub.CloseAll();
            base.OnFormClosing(e);
        }

        private void Tick()
        {
            tick++;
            CommHub.PollAll(tick);
            // 数据模拟：定时跑仿真并刷新界面（实时模式由下位机发布变量）
            if (App.SimulateMode && tick % 2 == 0)
            {
                try
                {
                    SimEngine.Tick(tick, 0.2);
                    ProtocolRepo.Simulate(tick);
                    RiuProtocol.Simulate(tick);
                    PxiLink.Poll(tick);
                    if (tick % 10 == 0) Devices.Poll();
                }
                catch { }
            }
            riu.RefreshValues();
            if (tick % 3 == 0) RefreshStatus();
            if (DateTime.Now.Subtract(lastClock).TotalSeconds >= 1.0)
            {
                lastClock = DateTime.Now;
                lblClock.Text = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            }
        }

        private void RefreshStatus()
        {
            int online = 0, sim = 0;
            for (int i = 0; i < CommHub.All.Length; i++)
            {
                ChanStatus s = CommHub.All[i].Status;
                if (s.Simulated) sim++;
                else if (s.Opened) online++;
            }
            lblComm.Text = string.Format("通讯: 在线 {0} / 模拟 {1} / 共 {2}   {3}R/{4}T 帧长 {5}/{6}",
                online, sim, CommHub.All.Length,
                CommHub.Riu4B.RxMsgId, CommHub.Riu4B.TxMsgId,
                CommHub.Riu4B.RxLen, CommHub.Riu4B.TxLen);
            lblMode.Text = "模式: " + App.RunModeText;
            lblUser.Text = "用户: " + (App.CurrentUser == null ? "未登录" : App.CurrentUser.Name);
            lblRight.Text = "权限: " + (App.CurrentUser == null ? "-" : App.CurrentUser.Right);
        }

        // 其它界面一律独立窗口，不做选项卡
        private void OpenPanel(string title, Control panel)
        {
            try
            {
                PanelWindow w = new PanelWindow(title, panel);
                w.Show(this);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "打开「" + title + "」失败：" + ex.Message, "界面", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void ShowCommDebug()
        {
            CommDebugForm f = new CommDebugForm();
            f.ShowDialog(this);
            RefreshStatus();
        }

        private void ReopenComm()
        {
            CommHub.CloseAll();
            CommHub.OpenAll();
            RefreshStatus();
        }

        private void RunSelftest()
        {
            string report = CommHub.Selftest(20);
            string path = Path.Combine(App.ExeDir, "selftest.txt");
            try { File.WriteAllText(path, report, System.Text.Encoding.UTF8); } catch { }
            RefreshStatus();
            if (MessageBox.Show(this, report + "\r\n报告已写入：" + path + "\r\n\r\n是否打开报告？", "核心通讯自检",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
            {
                try { Process.Start("notepad.exe", "\"" + path + "\""); } catch { }
            }
        }

        private void M_Version()
        {
            VersionSelectForm f = new VersionSelectForm();
            if (f.ShowDialog(this) == DialogResult.OK)
            {
                // 协议版本落在数据库「协议版本加载」表，重开通道即按新版本取报文号与帧长
                CommHub.CloseAll();
                CommHub.OpenAll();
                Text = "APS起动系统产品测控软件  [" + CommHub.ProtocolVersion + "]  [" + App.RunModeText + "]";
                RefreshStatus();
                MessageBox.Show(this, "已切换协议版本：" + CommHub.ProtocolVersion + "（报文 "
                    + CommHub.Riu4B.RxMsgId + "R/" + CommHub.Riu4B.TxMsgId + "T）", "协议版本");
            }
        }

        // 切换用户：登录窗默认在启动后自动关闭，只有这里主动打开才会再出现
        private void M_Relogin()
        {
            LoginForm f = new LoginForm();
            if (f.ShowDialog(this) != DialogResult.OK) return;
            RefreshStatus();
            MessageBox.Show(this, "已切换为「" + App.CurrentUser.Name + "」（" + App.CurrentUser.Right + "）。",
                "切换用户", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void M_SetVoltage()
        {
            string v = Microsoft.VisualBasic.Interaction.InputBox(
                "设置 APSC 供电电压（V），当前设定 " + Devices.Power.SetVoltage.ToString("0.0") + " V",
                "程控电源", Devices.Power.SetVoltage.ToString("0.0"));
            double d;
            if (double.TryParse(v, out d) && d >= 0 && d <= 40)
            {
                Devices.Power.SetVoltage = d;
                Devices.Power.Output = true;
                Devices.Power.Apply();
                App.Log("程控电源设定电压 " + d.ToString("0.0") + " V");
            }
        }

        private void M_ToggleMode()
        {
            App.SimulateMode = !App.SimulateMode;
            lblMode.Text = "模式: " + App.RunModeText;
            App.Log("切换运行模式：" + App.RunModeText);
            ReopenComm();
        }

        private void M_Reinit()
        {
            string msg;
            InitModule.Run(out msg);
            string pmsg;
            ProtocolRepo.Load(out pmsg);
            string rmsg;
            RiuProtocol.Load(out rmsg);
            CommHub.CloseAll();
            CommHub.OpenAll();
            RefreshStatus();
            MessageBox.Show(this, msg + "\r\n" + pmsg + "\r\n" + rmsg, "重新初始化");
        }
    }

    // 把任意面板包成独立窗口（原面板按设计尺寸摆放；超出一屏时等比缩小并保留滚动条）
    public sealed class PanelWindow : Form
    {
        private System.Windows.Forms.Timer timer;
        private Control stretchPanel;
        private int stretchLastW, stretchLastH;

        // 内容固定面板铺满时，按比例增量铺开子控件的位置和大小（字体保持不变）。
        // 用"相对上一次尺寸"的比例，避免每次都从原始设计值重复缩放造成累加变形。
        private void StretchChildren()
        {
            if (stretchPanel == null || stretchPanel.Width < 100 || stretchPanel.Height < 100) return;
            int cw = stretchPanel.Width, ch = stretchPanel.Height;
            if (cw == stretchLastW && ch == stretchLastH) return;
            double sx = (double)cw / stretchLastW, sy = (double)ch / stretchLastH;
            stretchLastW = cw; stretchLastH = ch;
            StretchOne(stretchPanel, sx, sy);
        }

        private static void StretchOne(Control c, double sx, double sy)
        {
            foreach (Control ch in c.Controls)
            {
                ch.Location = new Point((int)Math.Round(ch.Left * sx), (int)Math.Round(ch.Top * sy));
                ch.Size = new Size(Math.Max(1, (int)Math.Round(ch.Width * sx)),
                                   Math.Max(1, (int)Math.Round(ch.Height * sy)));
                DataGridView dg = ch as DataGridView;
                if (dg != null)
                    foreach (DataGridViewColumn col in dg.Columns)
                        col.Width = Math.Max(24, (int)Math.Round(col.Width * sx));
                StretchOne(ch, sx, sy);
            }
        }

        public PanelWindow(string title, Control panel)
        {
            Text = title;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Ui.Face;
            AutoScroll = true;

            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            int maxW = Math.Max(640, wa.Width - 24);
            int maxH = Math.Max(480, wa.Height - 40);
            // 曲线页内部按自身尺寸重排（1:1 不缩放），最大化后正好铺满工作区并避让任务栏
            bool adaptive = panel is CurveFaithfulPanel || panel is Comm429FaithfulPanel;
            // 其余面板比一屏还大时整体等比缩小（不改布局），文字仍保持可读
            double fs = adaptive ? 1.0 :
                Math.Min(1.0, Math.Min((double)maxW / Math.Max(1, panel.Width),
                                       (double)maxH / Math.Max(1, panel.Height)));
            if (fs < 0.999 && fs >= 0.72)
            {
                Ui.Scale(panel, fs);
                panel.Size = new Size((int)(panel.Width * fs), (int)(panel.Height * fs));
            }
            panel.Location = new Point(0, 0);
            Controls.Add(panel);
            // 客户区正好包住面板：原来 +20 的边距让面板下方多出一条灰色留白，去掉后窗口贴合内容
            ClientSize = new Size(Math.Min(Math.Max(panel.Width, 900), maxW),
                                  Math.Min(Math.Max(panel.Height, 480), maxH));
            if (adaptive)
            {
                AutoScroll = false;
                panel.Dock = DockStyle.Fill;
                WindowState = FormWindowState.Maximized;
            }
            else
            {
                // 内容固定面板（RIU/监控/校准）：不要锁 MaximumSize——锁尺寸后手动最大化铺不满屏幕，
                // 右侧会露出后面主窗体的关闭按钮（看着像多出的第4个点），点它就关掉主程序＝闪退。
                // 改为允许铺满；尺寸变化时只按比例铺开控件位置和大小，字体不动（不压字、不累加变形）。
                stretchLastW = panel.Width;
                stretchLastH = panel.Height;
                AutoScroll = false;
                panel.Dock = DockStyle.Fill;
                stretchPanel = panel;
                panel.SizeChanged += delegate { StretchChildren(); };
            }

            // 面板自己的刷新节拍（外壳不持有这些面板的引用）
            timer = new System.Windows.Forms.Timer();
            timer.Interval = 200;
            timer.Tick += delegate { RefreshPanel(panel); };
            Load += delegate { timer.Start(); };
            FormClosed += delegate { timer.Stop(); timer.Dispose(); };
        }

        public Control Content { get { return Controls.Count > 0 ? Controls[0] : null; } }

        public static void RefreshPanel(Control p)
        {
            MonitorPanel m = p as MonitorPanel;
            if (m != null) { m.RefreshValues(); return; }
            CurveFaithfulPanel c = p as CurveFaithfulPanel;
            if (c != null) { c.RefreshValues(); return; }
            CalibFaithfulPanel k = p as CalibFaithfulPanel;
            if (k != null) { k.RefreshValues(); return; }
            Comm429FaithfulPanel a = p as Comm429FaithfulPanel;
            if (a != null) { a.RefreshValues(); return; }
        }
    }
}
