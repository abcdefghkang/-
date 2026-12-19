using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace ProductCtrl
{
    // ============================================================
    // 主界面外壳：RIU 总线界面常驻窗口，其它界面从菜单栏弹出独立窗口
    //   界面：参数监控 / 参数曲线 / 系统校准
    //   链路状态总览、通讯自检均整合在「通讯」菜单的通讯界面内
    //   通讯：通讯调试…（改上下位机地址、端口、429 通道、串口参数）、自检、重开通道
    //   系统：用户管理 / 板卡自检 / 协议版本 / 全局变量 / 初始化日志 / 运行模式 / 退出
    // ============================================================
    public sealed class RiuMainWindow : Form
    {
        private readonly RiuMainPanel riu = new RiuMainPanel();
        // 两个新界面：2019（J4900-2019-A）与 2034（2034全电台）各一个（新版布局，按三张新版主界面截图整理）
        // 2019/2034 已拆为独立 exe：仅分版 exe 创建新界面，老版软件不构造、不显示新协议界面
        private readonly NewLayoutPanel newUi2019;
        private readonly NewLayoutPanel newUi2034;
        // --proto= 启动参数预选新协议（版本键如 2034 或协议名 2034全电台）
        public static string NewUiStartProto = "";
        // 截图/自检模式关闭窗口时不弹“退出确认”（避免无人值守进程卡在隐藏对话框）
        public static bool SkipCloseConfirm = false;
        private Panel host;                       // 承载当前界面面板（老/新切换只换这里，通讯不重启）
        private int uiMode = 0;                   // 0=老界面(原工程)，1=新界面2019，2=新界面2034
        private ToolStripMenuItem miLegacy, miNew2019, miNew2034, miRecToggle;
        private readonly int designW;
        private readonly int designH;
        private ToolStripStatusLabel lblUser, lblRight, lblMode, lblComm, lblRec, lblClock;
        private ToolStripStatusLabel lblSys;   // 原 State bar操作.vi（系统状态 / Update_Sys_State）
        private System.Windows.Forms.Timer timer;
        private bool bgStarted;
        private int tick;
        private DateTime lastClock = DateTime.MinValue;
        private bool exitConfirmed = false;   // 菜单“退出”已确认，OnFormClosing 不再重复弹框

        public RiuMainWindow()
        {
            designW = riu.Width;
            designH = riu.Height;
            // 当前协议显示名：新协议（2019/2034）显示版本名，老协议显示控制器版本规则名
            Text = "APS起动系统产品测控软件  [" + ProtocolState.CurrentDisplayName() + "]  [" + App.RunModeText + "]";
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
            // 分版 exe（PROTO_2019 / PROTO_2034）：界面与协议固定为本版本，不提供其它版本入口；
            // 普通版（老软件完整复制，locked 为空）只有老界面：不再兼容 2019/2034 新协议与新界面。
            string locked = App.LockedProto;
            if (App.NewProtoEnabled)
            {
                newUi2019 = new NewLayoutPanel("2019");
                newUi2034 = new NewLayoutPanel("2034");
            }
            // 三套界面（老界面 / 2019界面 / 2034界面）收在「界面」下拉里，不单独占菜单栏；
            // 原地切换，通讯不重启、状态保持；互斥打勾标出当前界面
            miLegacy = new ToolStripMenuItem(App.NewProtoEnabled ? "老界面（原工程 · 当前协议）" : "RIU总线（主界面）");
            miLegacy.ShortcutKeys = Keys.Control | Keys.D1;
            miLegacy.Click += delegate { SwitchUi(0, true); };
            miNew2019 = new ToolStripMenuItem("2019界面（J4900-2019-A）");
            miNew2019.ShortcutKeys = Keys.Control | Keys.D2;
            miNew2019.Click += delegate { SwitchUi(1, true); };
            miNew2034 = new ToolStripMenuItem("2034界面（2034全电台）");
            miNew2034.ShortcutKeys = Keys.Control | Keys.D3;
            miNew2034.Click += delegate { SwitchUi(2, true); };
            if (App.NewProtoEnabled)
            {
                if (locked.IndexOf("2034") >= 0) mView.DropDownItems.Add(miNew2034);
                else mView.DropDownItems.Add(miNew2019);
            }
            else
            {
                // 老版软件只有 RIU 总线老界面（2019/2034 新界面已拆到独立 exe）
                mView.DropDownItems.Add(miLegacy);
            }
            mView.DropDownItems.Add(new ToolStripSeparator());
            mView.DropDownItems.Add("产品电接口参数监控", null, delegate { OpenPanel("产品电接口参数监控", new MonitorPanel()); });
            mView.DropDownItems.Add("产品参数曲线", null, delegate { OpenPanel("产品参数曲线", new CurveFaithfulPanel()); });
            mView.DropDownItems.Add("系统校准", null, delegate { OpenPanel("系统校准", new CalibFaithfulPanel()); });
            // 菜单栏顺序：界面（三套界面 + 其它窗口）→ 通讯 → 数据 → 系统 → 关于
            menu.Items.Add(mView);

            // 通讯功能及链路状态总览已全部合并到统一通讯界面，菜单只留一个入口
            ToolStripMenuItem mComm = new ToolStripMenuItem("通讯");
            mComm.DropDownItems.Add("通讯界面（八路链路 / 链路状态总览 / 自检）…", null, delegate { new CommCenterForm().Show(this); });
            menu.Items.Add(mComm);

            // 数据：复刻原工程 TMDS存储（TDMS 存储灯/上电存储计数）与数据回放能力
            ToolStripMenuItem mData = new ToolStripMenuItem("数据");
            miRecToggle = new ToolStripMenuItem("开始数据记录");
            miRecToggle.Click += delegate { M_ToggleRecord(); };
            mData.DropDownItems.Add(miRecToggle);
            mData.DropDownItems.Add("添加事件标记…", null, delegate { M_AddMark(); });
            mData.DropDownItems.Add("保存设置…", null, delegate { new SaveOptionsForm().ShowDialog(this); });
            mData.DropDownItems.Add(new ToolStripSeparator());
            mData.DropDownItems.Add("数据回放…", null, delegate { OpenReplay(""); });
            mData.DropDownItems.Add("打开最近一次记录", null, delegate { OpenReplay(DataRecorder.LatestFile()); });
            mData.DropDownItems.Add("打开记录目录", null, delegate { M_OpenRecDir(); });
            menu.Items.Add(mData);

            ToolStripMenuItem mSys = new ToolStripMenuItem("系统");
            mSys.DropDownItems.Add("切换用户（重新登录）", null, delegate { M_Relogin(); });
            mSys.DropDownItems.Add(new ToolStripSeparator());
            if (locked.Length == 0)   // 分版 exe 无协议选择入口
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
            UpdateUiTabs();

            StatusStrip status = new StatusStrip();
            status.BackColor = Ui.Face;
            status.Font = Ui.FS;
            status.ForeColor = Ui.Text;
            status.RenderMode = ToolStripRenderMode.System;
            lblUser = new ToolStripStatusLabel("用户: " + (App.CurrentUser == null ? "未登录" : App.CurrentUser.Name));
            lblRight = new ToolStripStatusLabel("权限: " + (App.CurrentUser == null ? "-" : App.CurrentUser.Right));
            lblMode = new ToolStripStatusLabel("模式: " + App.RunModeText);
            lblComm = new ToolStripStatusLabel("通讯: 未启动");
            lblRec = new ToolStripStatusLabel("记录: 未记录");
            lblClock = new ToolStripStatusLabel("");
            lblSys = new ToolStripStatusLabel("");
            lblSys.ForeColor = Ui.Nav;
            status.Items.Add(lblUser);
            status.Items.Add(lblRight);
            status.Items.Add(lblMode);
            status.Items.Add(new ToolStripStatusLabel("    "));
            status.Items.Add(lblSys);
            status.Items.Add(new ToolStripStatusLabel("    "));
            status.Items.Add(lblComm);
            status.Items.Add(new ToolStripStatusLabel("    "));
            status.Items.Add(lblRec);
            status.Items.Add(new ToolStripStatusLabel("        "));
            status.Items.Add(lblClock);

            // 停靠顺序：先加填充区，再加菜单/状态栏，菜单与状态栏才会各占自己的边
            host = new Panel();
            host.Dock = DockStyle.Fill;
            host.BackColor = Ui.Face;
            host.AutoScroll = true;
            riu.Location = new Point(0, 0);
            if (newUi2019 != null) newUi2019.Location = new Point(0, 0);
            if (newUi2034 != null) newUi2034.Location = new Point(0, 0);
            host.Controls.Add(riu);
            host.ClientSizeChanged += delegate { FitPanel(); };
            Controls.Add(host);
            Controls.Add(status);
            Controls.Add(menu);
            // 协议库记录的当前协议是新协议（2019/2034）时，直接进入对应新界面；
            // 激活协议本身已在 ProtocolState.Load() 中完成，这里只切显示面板
            if (App.NewProtoEnabled && ProtocolState.IsNew)
                SwitchUi(ProtocolState.NewKey.IndexOf("2034") >= 0 ? 2 : 1, false);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            // 最大化/布局在首次显示后才最终定型，延迟到消息循环空闲再按真实宿主尺寸铺满，
            // 否则会按偏小的中间尺寸缩放，底部留白且文字被压扁裁字
            BeginInvoke(new MethodInvoker(delegate { FitPanel(); }));
            timer = new System.Windows.Forms.Timer();
            timer.Interval = 100;
            timer.Tick += delegate { Tick(); };
            timer.Start();
            // 通讯打开/轮询/重连一律在后台采集线程执行，UI 线程只刷新界面
            bgStarted = true;
            CommHub.StartBackground();
            RefreshStatus();
        }

        // 当前界面面板（老 RIU / 新界面2019 / 新界面2034）
        private Control ActivePanel
        {
            get
            {
                if (uiMode == 1 && newUi2019 != null) return newUi2019;
                if (uiMode == 2 && newUi2034 != null) return newUi2034;
                return riu;
            }
        }

        // 「界面」下拉里三套界面项的互斥打勾
        private void UpdateUiTabs()
        {
            if (miLegacy != null) miLegacy.Checked = uiMode == 0;
            if (miNew2019 != null) miNew2019.Checked = uiMode == 1;
            if (miNew2034 != null) miNew2034.Checked = uiMode == 2;
        }

        // 供启动参数/外部调用直接进入新界面（界面核对用）：
        // --proto=2019/2034/协议名 指定的新协议；未指定时沿用当前激活新协议，否则 2019。
        // 命令行/验证场景不写库（persist=false），避免测试改掉协议库里保存的当前协议。
        public void ActivateNewUi()
        {
            if (!App.NewProtoEnabled) return;   // 老版软件不进入 2019/2034 新界面
            string k = (NewUiStartProto ?? "").Trim();
            if (k.Length == 0) k = (ProtocolState.IsNew && ProtocolState.NewKey.Length > 0) ? ProtocolState.NewKey : "2019";
            SwitchUi(k.IndexOf("2034") >= 0 ? 2 : 1, false);
        }

        // 真实切换：协议 + 界面联动。
        //   mode 1 / mode 2 → 真切换到 2019 / 2034 新协议（429 只收发/仿真该协议信号），再换到对应界面；
        //   mode 0 → 停用 429 新协议（当前生效为老协议），再换回老界面；
        //   persist=true 时把当前协议写入 Access「协议版本状态」表（菜单点击）；
        //   persist=false 仅本次运行生效（启动参数/命令行验证）。
        // 不重启后台通讯/采集线程，状态保持。
        private void SwitchUi(int mode, bool persist)
        {
            string lockedProto = App.LockedProto;
            if (!App.NewProtoEnabled)
            {
                // 老版软件只有老界面：2019/2034 已拆为独立 exe，任何切新界面请求都落回老界面
                mode = 0;
            }
            else if (lockedProto.Length > 0)
            {
                // 分版 exe：界面与协议固定为本版本，忽略其它界面/协议切换请求
                mode = lockedProto.IndexOf("2034") >= 0 ? 2 : 1;
                persist = false;
            }
            string pmsg = "";
            if (mode == 0)
            {
                if (ProtocolState.IsNew)
                {
                    if (!ProtocolState.SwitchToOld("", persist, out pmsg) && persist)
                    {
                        MessageBox.Show(this, "切换老协议失败：" + pmsg, "协议版本",
                            MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                }
            }
            else
            {
                string key = mode == 1 ? "2019" : "2034";
                if (!ProtocolState.SwitchToNew(key, persist, out pmsg) && persist)
                {
                    MessageBox.Show(this, "切换新协议失败：" + pmsg, "协议版本",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }
            RefreshTitle();
            try
            {
                if (mode == uiMode)
                {
                    UpdateUiTabs();
                    RefreshStatus();
                    if (mode == 1 && newUi2019 != null) newUi2019.RefreshValues();
                    else if (mode == 2 && newUi2034 != null) newUi2034.RefreshValues();
                    else riu.RefreshValues();
                    return;
                }
                Control from = ActivePanel;
                host.SuspendLayout();
                host.Controls.Remove(from);
                uiMode = mode;
                Control to = ActivePanel;
                to.Location = new Point(0, 0);
                host.Controls.Add(to);
                host.ResumeLayout(true);
                FitPanel();
                UpdateUiTabs();
                string nm = mode == 0 ? "老界面（原工程）"
                          : (mode == 1 ? "2019界面（J4900-2019-A）" : "2034界面（2034全电台）");
                App.Log("界面版本切换 → " + nm + "（当前协议 " + ProtocolState.CurrentDisplayName() + "，通讯未重启）");
                RefreshStatus();
                if (mode == 1 && newUi2019 != null) newUi2019.RefreshValues();
                else if (mode == 2 && newUi2034 != null) newUi2034.RefreshValues();
            }
            catch (Exception ex) { App.CrashLog("界面版本切换异常", ex); }
        }

        private void RefreshTitle()
        {
            Text = "APS起动系统产品测控软件  [" + ProtocolState.CurrentDisplayName() + "]  [" + App.RunModeText + "]";
        }

        // 当前面板按原设计尺寸绘制；窗口小于面板时按宽度/高度分别铺满，
        // 分区位置与原面板一致，右侧不再留一条空白
        // 每个面板首次缩放前的原始版面快照：再次铺满（切换/窗口尺寸变化）先还原再缩放，
        // 避免在已缩放尺寸上重复缩放导致文字越来越小、底部被裁
        private sealed class FitState
        {
            public Control C;
            public Rectangle Bounds;
            public Font Font;
            public bool IsGrid, IsTab;
            public int[] ColWidths;
            public int[] RowHeights;
            public int RowTemplateH, ColHeaderH, TabItemW, TabItemH;
        }
        private readonly Dictionary<Control, List<FitState>> fitCache = new Dictionary<Control, List<FitState>>();

        private static void CaptureFit(Control root, List<FitState> list)
        {
            foreach (Control c in root.Controls)
            {
                // 429 下发面板自带铺满与行式布局（不参与外层缩放/快照恢复）
                if (c is Aircraft429SendPanel) continue;
                FitState s = new FitState();
                s.C = c; s.Bounds = c.Bounds; s.Font = c.Font;
                DataGridView dg = c as DataGridView;
                if (dg != null)
                {
                    s.IsGrid = true;
                    s.ColWidths = new int[dg.Columns.Count];
                    for (int i = 0; i < dg.Columns.Count; i++) s.ColWidths[i] = dg.Columns[i].Width;
                    s.RowTemplateH = dg.RowTemplate.Height;
                    s.ColHeaderH = dg.ColumnHeadersHeight;
                    s.RowHeights = new int[dg.Rows.Count];
                    for (int i = 0; i < dg.Rows.Count; i++) s.RowHeights[i] = dg.Rows[i].Height;
                }
                TabControl tc = c as TabControl;
                if (tc != null)
                {
                    s.IsTab = true;
                    s.TabItemW = tc.ItemSize.Width; s.TabItemH = tc.ItemSize.Height;
                }
                list.Add(s);
                CaptureFit(c, list);
            }
        }

        private static void RestoreFit(List<FitState> list)
        {
            foreach (FitState s in list)
            {
                try
                {
                    if (s.Font != null) s.C.Font = s.Font;
                    s.C.Bounds = s.Bounds;
                    if (s.IsGrid)
                    {
                        DataGridView dg = (DataGridView)s.C;
                        for (int i = 0; i < dg.Columns.Count && i < s.ColWidths.Length; i++)
                            dg.Columns[i].Width = s.ColWidths[i];
                        dg.RowTemplate.Height = s.RowTemplateH;
                        if (dg.ColumnHeadersHeightSizeMode == DataGridViewColumnHeadersHeightSizeMode.DisableResizing)
                            dg.ColumnHeadersHeight = s.ColHeaderH;
                        for (int i = 0; i < dg.Rows.Count && i < s.RowHeights.Length; i++)
                            dg.Rows[i].Height = s.RowHeights[i];
                    }
                    if (s.IsTab)
                    {
                        TabControl tc = (TabControl)s.C;
                        tc.ItemSize = new Size(s.TabItemW, s.TabItemH);
                    }
                }
                catch { }
            }
        }

        // 每个面板各自的设计尺寸（首次 FitPanel 时记录）：新版布局 1920x960（按 1920x1080 去任务栏设计），
        // 老面板 1920x986；缩放时按各自设计尺寸铺满 host，避免不同面板尺寸不一被错误拉伸。
        private readonly Dictionary<Control, Size> panelDesign = new Dictionary<Control, Size>();

        private void FitPanel()
        {
            Control p = ActivePanel;
            int aw = host == null ? 0 : host.ClientSize.Width;
            int ah = host == null ? 0 : host.ClientSize.Height;
            if (aw < 300 || ah < 300) return;
            Size ds;
            if (!panelDesign.TryGetValue(p, out ds))
            {
                ds = p.Size;
                panelDesign[p] = ds;
            }
            if (ds.Width <= 0 || ds.Height <= 0) return;
            List<FitState> snap;
            if (!fitCache.TryGetValue(p, out snap))
            {
                snap = new List<FitState>();
                CaptureFit(p, snap);
                fitCache[p] = snap;
            }
            else
            {
                RestoreFit(snap);
            }
            if (aw == ds.Width && ah == ds.Height)
            {
                p.Size = ds;
                return;
            }
            Ui.FitStretch(p, ds.Width, ds.Height, aw, ah);
            p.Size = new Size(aw, ah);
        }

        // 原工程 State bar操作.vi（Action=Update_Sys_State）：状态栏系统状态文案
        public void SetSystemState(string msg)
        {
            if (lblSys != null && !lblSys.IsDisposed) lblSys.Text = msg == null ? "" : "系统状态: " + msg;
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            // 点标题栏 X（UserClosing）先确认，避免误触导致程序瞬间消失、看起来像“闪退”。
            // 菜单“退出”已设 exitConfirmed；系统关机等其它 CloseReason 不拦截。
            if (e.CloseReason == CloseReason.UserClosing && !exitConfirmed && !SkipCloseConfirm)
            {
                DialogResult r = MessageBox.Show(this, "确定要退出产品测控软件吗？",
                    "退出确认", MessageBoxButtons.YesNo, MessageBoxIcon.Question,
                    MessageBoxDefaultButton.Button2);
                if (r != DialogResult.Yes) { e.Cancel = true; return; }
                exitConfirmed = true;
            }
            // 原 RIU 主 VI「退出」事件：APSC电源 仍开着时 One Button Dialog 拦截，
            // 必须先在界面上点「APSC下电」并确认，避免带载直接退出
            if (Devices.Power.Output && !SkipCloseConfirm &&
                e.CloseReason != CloseReason.WindowsShutDown && e.CloseReason != CloseReason.TaskManagerClosing)
            {
                MessageBox.Show(this, ApscPowerFlow.ExitNeedOff, "APSC电源",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                exitConfirmed = false;
                e.Cancel = true;
                return;
            }
            // 退出收尾：原 Panel Close 事件调 VI_28V程控电源控制_1.vi(关闭)（先给 28V 下电）
            try { ApscPowerFlow.ShutdownOnExit(); }
            catch (Exception ex) { App.CrashLog("退出关闭APSC电源异常", ex); }
            if (bgStarted) { bgStarted = false; CommHub.StopBackground(); }
            if (timer != null) { timer.Stop(); timer.Dispose(); }
            // 退出收尾：正在记录时写停止事件并关闭文件（对应 05_QuitSaveData.vi）
            try
            {
                if (DataRecorder.Recording)
                {
                    DataRecorder.AddEvent("程序退出", "主界面关闭，自动结束数据记录");
                    DataRecorder.Stop();
                }
            }
            catch (Exception ex) { App.CrashLog("退出时结束数据记录异常", ex); }
            // 不在这里同步 CloseAll：关闭 PSP/串口可能阻塞界面退出，
            // 后台采集线程退出时负责释放所有通道（IsBackground=true）。
            base.OnFormClosing(e);
        }

        private void Tick()
        {
            tick++;
            try
            {
                if (uiMode == 1 && newUi2019 != null) newUi2019.RefreshValues();
                else if (uiMode == 2 && newUi2034 != null) newUi2034.RefreshValues();
                else riu.RefreshValues();
                // 周期落盘：按 200ms 节流写一行（对应原工程 02_SaveData.vi）
                DataRecorder.SampleTick();
                if (tick % 3 == 0) RefreshStatus();
                if (DateTime.Now.Subtract(lastClock).TotalSeconds >= 1.0)
                {
                    lastClock = DateTime.Now;
                    lblClock.Text = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                }
            }
            catch (Exception ex) { if (tick % 20 == 1) App.CrashLog("主界面刷新异常", ex); }
        }

        private void RefreshStatus()
        {
            lblMode.Text = "模式: " + App.RunModeText;
            lblUser.Text = "用户: " + (App.CurrentUser == null ? "未登录" : App.CurrentUser.Name);
            lblRight.Text = "权限: " + (App.CurrentUser == null ? "-" : App.CurrentUser.Right);
            UpdateRecStatus();
            if (CommHub.Opening) { lblComm.Text = "通讯: " + CommHub.InitStateText(); return; }
            int n = CommHub.FailedCount;
            if (n > 0)
            {
                lblComm.Text = "通讯失败：" + n + "/" + CommHub.All.Length + " 路已停止采集（通讯→通讯界面 可重新连接）";
                lblComm.ForeColor = Color.FromArgb(190, 30, 30);
                return;
            }
            lblComm.ForeColor = Ui.Text;
            lblComm.Text = "通讯: " + CommHub.InitStateText() + "   " +
                CommHub.Riu4B.RxMsgId + "R/" + CommHub.Riu4B.TxMsgId + "T 帧长 " +
                CommHub.Riu4B.RxLen + "/" + CommHub.Riu4B.TxLen +
                "   协议: " + ProtocolState.CurrentDisplayName();
        }

        // 状态栏数据记录指示（对应原界面「TDMS存储」灯 + 「上电存储计数」）
        private void UpdateRecStatus()
        {
            if (lblRec == null) return;
            if (DataRecorder.Recording)
            {
                lblRec.Text = "记录: 记录中 · " + DataRecorder.SampleCount + " 条 · " +
                              DataReplayForm.FormatTime(DataRecorder.ElapsedSeconds, 0);
                lblRec.ForeColor = Color.FromArgb(0, 130, 0);
            }
            else if (!string.IsNullOrEmpty(DataRecorder.LastError))
            {
                lblRec.Text = "记录: 已停止（写入异常，见 应用程序\\异常日志.log）";
                lblRec.ForeColor = Color.FromArgb(190, 30, 30);
            }
            else
            {
                lblRec.Text = "记录: 未记录";
                lblRec.ForeColor = Ui.Text;
            }
            if (miRecToggle != null)
                miRecToggle.Text = DataRecorder.Recording ? "停止数据记录" : "开始数据记录";
            if (miRecToggle != null)
                miRecToggle.Checked = DataRecorder.Recording;
        }

        // 数据 → 开始/停止数据记录：与「试验状态」灯相互独立，可单独启停
        private void M_ToggleRecord()
        {
            if (DataRecorder.Recording)
            {
                DataRecorder.AddEvent("手动停止", "菜单停止数据记录");
                DataRecorder.Stop();
                RefreshStatus();
                return;
            }
            if (DataRecorder.Start())
            {
                DataRecorder.AddEvent("开始记录", "菜单开始数据记录");
                RefreshStatus();
            }
            else
            {
                MessageBox.Show(this, "无法开始数据记录：\r\n" + DataRecorder.LastError +
                    "\r\n\r\n请检查目录是否可写：" + DataRecorder.RootDir,
                    "数据记录", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        // 数据 → 添加事件标记：写入事件记录.csv（对应原工程 06_SaveEventData.vi）
        private void M_AddMark()
        {
            if (!DataRecorder.Recording)
            {
                MessageBox.Show(this, "当前未在记录数据。\r\n请先通过「数据 → 开始数据记录」或主界面「试验状态」灯开始记录。",
                    "事件标记", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            string s = Prompt.Show(this, "事件标记", "输入要写入事件记录的内容（随记录一并保存）：", "");
            if (string.IsNullOrEmpty(s)) return;
            DataRecorder.AddEvent("手动标记", s);
            App.Log("数据记录事件标记：" + s);
        }

        // 数据 → 打开记录目录（应用程序\data\）
        private void M_OpenRecDir()
        {
            try
            {
                string dir = DataRecorder.RootDir;
                Directory.CreateDirectory(dir);
                Process.Start("explorer.exe", "\"" + dir + "\"");
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "打开记录目录失败：" + ex.Message, "数据记录",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        // 数据 → 数据回放…：打开回放窗口（可再选文件）；指定 file 时直接载入
        private void OpenReplay(string file)
        {
            try
            {
                DataReplayForm f = new DataReplayForm();
                f.Show(this);
                if (!string.IsNullOrEmpty(file)) f.LoadFile(file, true);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "打开数据回放窗口失败：" + ex.Message, "数据回放",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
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
            lblComm.Text = "通讯: 重连中…（后台）";
            CommHub.BeginReconnect(null);
        }

        private void RunSelftest()
        {
            lblComm.Text = "通讯: 自检中…（后台）";
            Thread th = new Thread(delegate()
            {
                string report = "";
                try { report = CommHub.Selftest(20); }
                catch (Exception ex) { report = "自检异常：" + ex.Message; App.CrashLog("通讯自检异常", ex); }
                string path = Path.Combine(App.ExeDir, "selftest.txt");
                try { File.WriteAllText(path, report, System.Text.Encoding.UTF8); } catch { }
                try
                {
                    BeginInvoke(new Action(delegate()
                    {
                        RefreshStatus();
                        if (MessageBox.Show(this, report + "\r\n报告已写入：" + path + "\r\n\r\n是否打开报告？", "核心通讯自检",
                                MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                        {
                            try { Process.Start("notepad.exe", "\"" + path + "\""); } catch { }
                        }
                    }));
                }
                catch { }
            });
            th.IsBackground = true;
            th.Name = "CommSelfTest";
            th.Start();
        }

        private void M_Version()
        {
            // 分版 exe 协议在编译期锁定，不弹出协议版本选择
            if (App.LockedProto.Length > 0) return;
            VersionSelectForm f = new VersionSelectForm();
            if (f.ShowDialog(this) != DialogResult.OK) return;
            string msg;
            if (f.SelectedNew)
            {
                // 新协议版本（2019 / 2034）：真切换——激活对应 429 协议（只收发/仿真该协议信号）、
                // 写协议库「协议版本状态」表，再切到对应的 2019界面 / 2034界面
                if (!ProtocolState.SwitchToNew(f.SelectedVersion, true, out msg))
                {
                    MessageBox.Show(this, msg + "，协议版本未改变。", "协议版本",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                NewUiStartProto = ProtocolState.NewKey;
                SwitchUi(ProtocolState.NewKey.IndexOf("2034") >= 0 ? 2 : 1, false);
                RefreshTitle();
                MessageBox.Show(this, msg + "\n已切到 " + ProtocolState.NewKey + "界面，当前生效协议：" +
                    ProtocolState.CurrentDisplayName(), "协议版本");
                return;
            }
            // 老协议版本：写回「协议版本加载」表 + 停用 429 新协议 + 写状态表，
            // 再后台重开通道——OpenAll 按新版本从「串口消息描述表」取报文号与帧长。
            if (!ProtocolState.SwitchToOld(f.SelectedVersion, true, out msg))
            {
                MessageBox.Show(this, msg + "，协议版本未改变。", "协议版本",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (uiMode != 0) SwitchUi(0, false);
            RefreshTitle();
            CommHub.BeginReconnect(delegate(string report)
            {
                try
                {
                    if (IsDisposed) return;
                    BeginInvoke(new MethodInvoker(delegate
                    {
                        if (IsDisposed) return;
                        RefreshTitle();
                        RefreshStatus();
                        MessageBox.Show(this, msg + "\n报文 " + CommHub.Riu4B.RxMsgId + "R/" + CommHub.Riu4B.TxMsgId + "T", "协议版本");
                    }));
                }
                catch { }
            });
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
            string v = Prompt.Show(this, "程控电源",
                "设置 APSC 供电电压（V），当前设定 " + Devices.Power.SetVoltage.ToString("0.0") + " V",
                Devices.Power.SetVoltage.ToString("0.0"));
            if (string.IsNullOrEmpty(v)) return;
            double d;
            if (double.TryParse(v, out d) && d >= 0 && d <= 40)
            {
                Devices.Power.SetVoltage = d;
                // 原 电压设置 只改设定值：输出已开时立即下发，未上电时不自动合闸（须点 APSC上电 并确认）
                if (Devices.Power.Output) Devices.Power.Apply();
                VarBus.Set("电压设置", d, "V", "人工设定");
                App.Log("程控电源设定电压 " + d.ToString("0.0") + " V" + (Devices.Power.Output ? "（已下发）" : "（待上电下发）"));
            }
            else MessageBox.Show(this, "请输入 0～40 之间的电压值（V）", "程控电源", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private void M_ToggleMode()
        {
            App.SimulateMode = !App.SimulateMode;
            if (!App.SimulateMode)
                VarBus.ClearAcquired();   // 切到实时：清掉模拟模式填充的假数据，未采到的显示 0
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
            ProtocolState.Reapply();   // 重载协议库后重新应用当前激活协议
            string rmsg;
            RiuProtocol.Load(out rmsg);
            CommHub.BeginReconnect(null);
            RefreshStatus();
            RefreshTitle();
            MessageBox.Show(this, msg + "\r\n" + pmsg + "\r\n" + rmsg, "重新初始化");
        }
    }

    // 把任意面板包成独立窗口（原面板按设计尺寸摆放；超出一屏时等比缩小并保留滚动条）
    public sealed class PanelWindow : Form
    {
        private System.Windows.Forms.Timer timer;

        // 面板按原尺寸在客户区居中（内容固定类面板最大化时用）：不拉伸、零变形。
        private static void CenterPanelOnResize(Form host, Control panel)
        {
            int x = (host.ClientSize.Width - panel.Width) / 2;
            int y = (host.ClientSize.Height - panel.Height) / 2;
            panel.Location = new Point(Math.Max(0, x), Math.Max(0, y));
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
                // 内容固定面板（RIU/监控/校准）：面板按设计尺寸 1:1 显示，绝不拉伸——
                // 横纵不同比例拉伸会让控件变形、字体却不变（看着"大小不对劲"），反复最大化还会累积误差。
                // 也不锁 MaximumSize——锁尺寸后最大化铺不满屏幕，右侧露出后面主窗体关闭按钮，点它＝闪退。
                // 做法：窗口可最大化铺满，面板保持原尺寸并在客户区居中，四周留白均匀，内容零变形。
                AutoScroll = false;
                BackColor = Ui.Face;
                CenterPanelOnResize(this, panel);
                Resize += delegate { CenterPanelOnResize(this, panel); };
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
