using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Windows.Forms;

namespace ProductCtrl
{
    // ============================================================
    // 数据回放窗口（复刻原工程的数据回放能力）
    //
    // 原工程回放有两条路（工程解析报告 §40）：
    //   ① 产品参数曲线.vi 自身滚动缓冲（APSC参数曲线buffer / 缓冲区[XYGraph]）看本次试验曲线；
    //   ② TDMS浏览器.vi → TDMS - File Viewer.vi 打开已保存的 tdms 重画曲线。
    // 本窗口对应第 ② 条：打开 DataRecorder 落盘的「数据记录_*.csv」（同目录事件记录.csv、
    // 记录信息.txt 一并载入），可勾选通道、拖动/播放游标、按事件跳转，查看任意时刻的读数。
    // ============================================================
    public sealed class DataReplayForm : Form
    {
        // --dialog=replay --file=<记录文件> 启动时直接载入（界面核对/无人值守）
        public static string StartFile = "";
        public static bool AutoPlay = false;      // --play：载入后自动开始播放（核对游标/播放状态）

        private static readonly Color[] Palette = {
            Color.FromArgb(0, 90, 200), Color.FromArgb(210, 45, 45), Color.FromArgb(0, 140, 60),
            Color.FromArgb(230, 130, 0), Color.FromArgb(130, 60, 180), Color.FromArgb(0, 150, 150),
            Color.FromArgb(150, 90, 40), Color.FromArgb(200, 50, 150)
        };
        private const int MaxChannels = 8;
        private const int TrackMax = 1000;
        private const int TrackLeft = 1072;     // 工具栏中进度条起点（与 BuildBar/LayoutAll 共用）

        private RecordData data;
        private readonly List<int> plottable = new List<int>();     // 有数值的列下标（通道列表用）

        private Panel topPanel;
        private Panel barPanel;
        private ReplayChart chart;
        private Label lblChannel, lblEvents, lblInfo, lblStatus, lblTime, lblSpeed;
        private CheckedListBox clb;
        private ListBox lstEvents;
        private TextBox txtInfo;
        private Button btnOpen, btnOpenDir, btnPlay, btnStop, btnPrevEv, btnNextEv, btnClose;
        private ComboBox cbSpeed;
        private TrackBar track;

        private bool playing;
        private double playTime = 0;          // 当前游标时刻(s)
        private double speed = 1.0;
        private System.Windows.Forms.Timer timer;
        private DateTime lastTick = DateTime.MinValue;
        private bool suppressCheck, suppressTrack;

        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public DataReplayForm()
        {
            Text = "数据回放（产品测控软件 · 数据记录回放）";
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Ui.Face;
            Font = Ui.F;
            AutoScaleMode = AutoScaleMode.None;
            MinimumSize = new Size(1200, 680);
            Size = new Size(1420, 880);
            KeyPreview = true;

            BuildTop();
            BuildBar();
            BuildBody();

            timer = new System.Windows.Forms.Timer();
            timer.Interval = 50;
            timer.Tick += delegate { OnPlayTick(); };
            timer.Start();
            timer.Stop();

            Resize += delegate { LayoutAll(); };
            KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Space) { TogglePlay(); e.Handled = true; }
                else if (e.KeyCode == Keys.Left) { StepBy(-1); e.Handled = true; }
                else if (e.KeyCode == Keys.Right) { StepBy(1); e.Handled = true; }
                else if (e.KeyCode == Keys.Home) { SeekTime(0); e.Handled = true; }
                else if (e.KeyCode == Keys.End && data != null) { SeekTime(data.Duration); e.Handled = true; }
            };
            FormClosed += delegate { timer.Stop(); timer.Dispose(); };
            LayoutAll();
            RefreshUi();
        }

        // ---------------- 顶部标题条 ----------------
        private void BuildTop()
        {
            topPanel = new Panel();
            topPanel.BackColor = Ui.Head;
            topPanel.Paint += delegate(object s, PaintEventArgs e)
            {
                Control c = (Control)s;
                using (LinearGradientBrush b = new LinearGradientBrush(
                    new Rectangle(0, 0, Math.Max(2, c.Width), Math.Max(2, c.Height)),
                    Ui.TitleA, Ui.TitleB, LinearGradientMode.Vertical))
                    e.Graphics.FillRectangle(b, 0, 0, c.Width, c.Height);
                using (Pen pen = new Pen(Ui.Sh2)) e.Graphics.DrawLine(pen, 0, c.Height - 1, c.Width, c.Height - 1);
            };
            Label title = new Label();
            title.Text = "数据回放  ——  打开数据记录文件，回看试验曲线与事件";
            title.Font = Ui.FB; title.ForeColor = Ui.Nav; title.BackColor = Color.Transparent;
            title.UseCompatibleTextRendering = false;
            title.TextAlign = ContentAlignment.MiddleLeft;
            title.Location = new Point(14, 8); title.Size = new Size(560, 28);
            topPanel.Controls.Add(title);

            btnClose = Ui.Btn("关闭", 0, 0, 84, 30);
            btnClose.Click += delegate { Close(); };
            topPanel.Controls.Add(btnClose);
            Controls.Add(topPanel);
        }

        // ---------------- 工具栏 ----------------
        private void BuildBar()
        {
            barPanel = new Panel();
            barPanel.BackColor = Ui.Face;
            int x = 8;
            btnOpen = Ui.Btn("打开记录文件…", x, 6, 140, 32); x += 146;
            btnOpen.Click += delegate { OpenFileDialog(); };
            barPanel.Controls.Add(btnOpen);

            btnOpenDir = Ui.Btn("打开记录文件夹…", x, 6, 156, 32); x += 162;
            btnOpenDir.Click += delegate { OpenFolderDialog(); };
            barPanel.Controls.Add(btnOpenDir);

            x += 10;
            btnPlay = Ui.Btn("▶ 播放", x, 6, 92, 32); x += 98;
            btnPlay.Click += delegate { TogglePlay(); };
            barPanel.Controls.Add(btnPlay);

            btnStop = Ui.Btn("■ 停止", x, 6, 92, 32); x += 98;
            btnStop.Click += delegate { StopPlay(); };
            barPanel.Controls.Add(btnStop);

            btnPrevEv = Ui.Btn("◀ 上一事件", x, 6, 108, 32); x += 114;
            btnPrevEv.Click += delegate { JumpEvent(-1); };
            barPanel.Controls.Add(btnPrevEv);

            btnNextEv = Ui.Btn("下一事件 ▶", x, 6, 108, 32); x += 114;
            btnNextEv.Click += delegate { JumpEvent(1); };
            barPanel.Controls.Add(btnNextEv);

            lblSpeed = Ui.Label("倍速", x, 11, 44, 22); barPanel.Controls.Add(lblSpeed);
            x += 46;
            cbSpeed = Ui.Combo(new string[] { "0.5×", "1×", "2×", "5×", "10×", "20×" }, x, 9, 74, 26);
            cbSpeed.SelectedIndex = 1;
            cbSpeed.SelectedIndexChanged += delegate
            {
                double[] sp = { 0.5, 1, 2, 5, 10, 20 };
                int k = cbSpeed.SelectedIndex;
                if (k >= 0 && k < sp.Length) speed = sp[k];
            };
            barPanel.Controls.Add(cbSpeed);
            x = TrackLeft - 194;             // 时间读数紧挨进度条左侧
            lblTime = Ui.Label("00:00.0 / 00:00.0", x, 11, 190, 22);
            lblTime.Font = Ui.FB; lblTime.ForeColor = Ui.Nav;
            barPanel.Controls.Add(lblTime);
            x += 194;

            track = new TrackBar();
            track.Minimum = 0; track.Maximum = TrackMax; track.TickFrequency = 100;
            track.SmallChange = 1; track.LargeChange = 20;
            track.AutoSize = false;
            track.TickStyle = TickStyle.None;
            track.BackColor = Color.White;
            track.Scroll += delegate
            {
                if (suppressTrack || data == null) return;
                double t = data.Duration * track.Value / (double)TrackMax;
                SeekTime(t);
            };
            barPanel.Controls.Add(track);
            Controls.Add(barPanel);
        }

        // ---------------- 主体：左曲线 + 右通道/事件/信息 ----------------
        private void BuildBody()
        {
            chart = new ReplayChart();
            chart.Owner = this;
            chart.BackColor = Color.White;
            Controls.Add(chart);

            lblChannel = Ui.Label("回放通道（勾选显示，最多 " + MaxChannels + " 个）", 0, 0, 280, 22);
            Controls.Add(lblChannel);

            clb = new CheckedListBox();
            clb.Font = Ui.FS;
            clb.BackColor = Color.White;
            clb.ForeColor = Ui.Text;
            clb.CheckOnClick = true;
            clb.IntegralHeight = false;
            clb.BorderStyle = BorderStyle.Fixed3D;
            clb.HorizontalScrollbar = true;
            clb.ItemCheck += Clb_ItemCheck;
            Controls.Add(clb);

            lblEvents = Ui.Label("事件列表（双击跳转到该时刻）", 0, 0, 280, 22);
            Controls.Add(lblEvents);

            lstEvents = new ListBox();
            lstEvents.Font = Ui.FS;
            lstEvents.BackColor = Color.White;
            lstEvents.ForeColor = Ui.Text;
            lstEvents.IntegralHeight = false;
            lstEvents.HorizontalScrollbar = true;
            lstEvents.DoubleClick += LstEvents_DoubleClick;
            Controls.Add(lstEvents);

            lblInfo = Ui.Label("记录信息", 0, 0, 280, 22);
            Controls.Add(lblInfo);

            txtInfo = new TextBox();
            txtInfo.Multiline = true;
            txtInfo.ReadOnly = true;
            txtInfo.ScrollBars = ScrollBars.Vertical;
            txtInfo.Font = Ui.FS;
            txtInfo.BackColor = Color.White;
            txtInfo.ForeColor = Ui.Text;
            txtInfo.BorderStyle = BorderStyle.Fixed3D;
            Controls.Add(txtInfo);

            lblStatus = Ui.Label("请打开数据记录文件（应用程序\\data\\ 下各次记录目录内的「数据记录_*.csv」）。", 12, 0, 800, 22);
            lblStatus.ForeColor = Ui.Sub;
            Controls.Add(lblStatus);
        }

        private void LayoutAll()
        {
            int W = ClientSize.Width, H = ClientSize.Height;
            if (W < 100 || H < 100 || topPanel == null) return;
            topPanel.SetBounds(0, 0, W, 44);
            btnClose.Location = new Point(W - 96, 7);
            barPanel.SetBounds(0, 44, W, 44);

            int y = 92;
            int trackX = TrackLeft;
            int trackW = Math.Max(120, W - trackX - 14);
            track.SetBounds(trackX, 7, trackW, 30);

            int bottomH = 26;
            int bodyTop = y;
            int bodyH = H - bodyTop - bottomH - 6;
            int rightW = Math.Min(320, Math.Max(240, W / 4));
            int rightX = W - 12 - rightW;
            int leftW = rightX - 12 - 12;

            chart.SetBounds(12, bodyTop, Math.Max(200, leftW), Math.Max(120, bodyH));

            int ry = bodyTop;
            lblChannel.SetBounds(rightX, ry, rightW, 22); ry += 24;
            int chH = (int)(bodyH * 0.34);
            if (chH < 110) chH = 110;
            clb.SetBounds(rightX, ry, rightW, chH);
            ry += chH + 8;

            int infoH = 150;
            int evLabelH = 22;
            int evH = bodyH - (ry - bodyTop) - evLabelH - 4 - infoH - 24;
            if (evH < 80) evH = 80;
            lblEvents.SetBounds(rightX, ry, rightW, 22); ry += 24;
            lstEvents.SetBounds(rightX, ry, rightW, evH); ry += evH + 8;
            lblInfo.SetBounds(rightX, ry, rightW, 22); ry += 24;
            txtInfo.SetBounds(rightX, ry, rightW, infoH);

            lblStatus.SetBounds(12, H - bottomH + 2, W - 24, 22);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (!string.IsNullOrEmpty(StartFile))
            {
                LoadFile(StartFile, true);
                if (AutoPlay) TogglePlay();
            }
        }

        // ---------------- 打开文件 / 文件夹 ----------------
        private void OpenFileDialog()
        {
            OpenFileDialog d = new OpenFileDialog();
            d.Title = "打开数据记录文件";
            d.Filter = "数据记录 (*.csv)|*.csv|所有文件 (*.*)|*.*";
            string root = DataRecorder.RootDir;
            if (Directory.Exists(root)) d.InitialDirectory = root;
            if (d.ShowDialog(this) == DialogResult.OK) LoadFile(d.FileName, true);
            d.Dispose();
        }

        private void OpenFolderDialog()
        {
            FolderBrowserDialog d = new FolderBrowserDialog();
            d.Description = "选择数据记录目录（内含 数据记录_*.csv）";
            string root = DataRecorder.RootDir;
            if (Directory.Exists(root)) d.SelectedPath = root;
            if (d.ShowDialog(this) == DialogResult.OK)
            {
                string f = FindRecordFile(d.SelectedPath);
                if (f == null)
                {
                    SetStatus("该目录下没有找到数据记录文件（数据记录_*.csv）。");
                    return;
                }
                LoadFile(f, true);
            }
        }

        // 目录里找记录文件：优先最新修改的 数据记录_*.csv，其次任意 csv
        private static string FindRecordFile(string dir)
        {
            try
            {
                if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return null;
                string[] pref = Directory.GetFiles(dir, "数据记录_*.csv");
                string[] any = pref.Length > 0 ? pref : Directory.GetFiles(dir, "*.csv");
                string best = null;
                DateTime bestT = DateTime.MinValue;
                for (int i = 0; i < any.Length; i++)
                {
                    DateTime t = File.GetLastWriteTime(any[i]);
                    if (best == null || t > bestT) { best = any[i]; bestT = t; }
                }
                return best;
            }
            catch { return null; }
        }

        // ---------------- 载入记录 ----------------
        public bool LoadFile(string path, bool resetView)
        {
            string err;
            RecordData d = RecordData.Load(path, out err);
            if (d == null)
            {
                SetStatus("载入失败：" + err);
                txtInfo.Text = "载入失败：\r\n" + err;
                return false;
            }
            data = d;
            playing = false;
            playTime = 0;
            lastTick = DateTime.MinValue;

            // 通道列表：只列有数值的列
            plottable.Clear();
            for (int c = 0; c < data.Names.Count; c++)
            {
                for (int r = 0; r < data.Rows.Count; r++)
                {
                    if (!double.IsNaN(data.Rows[r][c])) { plottable.Add(c); break; }
                }
            }
            suppressCheck = true;
            clb.Items.Clear();
            for (int i = 0; i < plottable.Count; i++) clb.Items.Add(data.Names[plottable[i]]);
            // 默认勾选：前 4 个有变化的通道（曲线参数优先）
            List<int> pick = PickDefaultChannels();
            for (int i = 0; i < clb.Items.Count; i++)
                clb.SetItemChecked(i, pick.Contains(plottable[i]));
            suppressCheck = false;

            // 事件列表
            lstEvents.Items.Clear();
            for (int i = 0; i < data.Events.Count; i++)
            {
                RecordEvent ev = data.Events[i];
                lstEvents.Items.Add(FormatTime(ev.Time, 1) + "  [" + ev.Kind + "]  " + ev.Text);
            }

            // 信息
            string info = data.Info;
            if (string.IsNullOrEmpty(info)) info = "（无记录信息.txt）";
            txtInfo.Text =
                "文件: " + Path.GetFileName(data.FilePath) + "\r\n" +
                "目录: " + Path.GetDirectoryName(data.FilePath) + "\r\n" +
                "采样条数: " + data.SampleCount + "    时长: " + FormatTime(data.Duration, 1) +
                "    通道: " + plottable.Count + "    事件: " + data.Events.Count + "\r\n\r\n" + info;
            txtInfo.SelectionStart = 0; txtInfo.SelectionLength = 0;

            chart.SetData(data, SelectedColumns());
            SeekTime(0);
            Text = "数据回放  -  " + Path.GetFileName(data.FilePath);
            SetStatus("已载入 " + data.SampleCount + " 条采样，时长 " + FormatTime(data.Duration, 1) +
                      "，事件 " + data.Events.Count + " 条。");
            return true;
        }

        // 默认勾选：取第一个有变化的通道为基准，再挑量级相近（变化幅度 4 倍以内）的通道，
        // 避免把 0~100 的转速和 0~450 的温度画在同一纵轴上互相压扁；最多 4 个
        private List<int> PickDefaultChannels()
        {
            List<int> res = new List<int>();
            if (data == null) return res;
            double baseSpan = 0;
            for (int c = 0; c < data.Names.Count && res.Count < 4; c++)
            {
                if (!plottable.Contains(c)) continue;
                double mn, mx;
                if (!data.RangeOf(c, out mn, out mx)) continue;
                double span = mx - mn;
                if (span < 1e-12) continue;
                if (res.Count == 0)
                {
                    baseSpan = span;
                    res.Add(c);
                    continue;
                }
                // 同一量级：变化幅度与基准之比在 0.25 ~ 4 之间，且数值范围与基准有可比性
                double ratio = span / baseSpan;
                if (ratio >= 0.25 && ratio <= 4.0) res.Add(c);
            }
            // 只有一个有变化的通道时，再补一个常量通道以便看图例
            if (res.Count == 1)
            {
                for (int c = 0; c < data.Names.Count && res.Count < 2; c++)
                    if (plottable.Contains(c) && !res.Contains(c)) res.Add(c);
            }
            return res;
        }

        private List<int> SelectedColumns()
        {
            List<int> res = new List<int>();
            if (data == null) return res;
            for (int i = 0; i < clb.Items.Count; i++)
            {
                if (!clb.GetItemChecked(i)) continue;
                if (i < plottable.Count) res.Add(plottable[i]);
            }
            return res;
        }

        private void Clb_ItemCheck(object sender, ItemCheckEventArgs e)
        {
            if (suppressCheck) return;
            // 超过上限：拦住本次勾选，给出提示
            if (e.NewValue == CheckState.Checked)
            {
                int cnt = 0;
                for (int i = 0; i < clb.Items.Count; i++)
                    if (clb.GetItemChecked(i) && i != e.Index) cnt++;
                if (cnt >= MaxChannels)
                {
                    e.NewValue = CheckState.Unchecked;
                    SetStatus("最多同时显示 " + MaxChannels + " 个通道，请先取消其它通道。");
                    return;
                }
            }
            BeginInvoke(new MethodInvoker(delegate
            {
                if (chart != null && data != null) chart.SetData(data, SelectedColumns());
            }));
        }

        // ---------------- 播放控制 ----------------
        private void TogglePlay()
        {
            if (data == null) { SetStatus("请先打开数据记录文件。"); return; }
            if (playing) { playing = false; if (timer != null) timer.Stop(); }
            else
            {
                if (data.Duration <= 0) { SetStatus("记录时长过短，无法播放。"); return; }
                if (playTime >= data.Duration - 1e-6) playTime = 0;   // 播完后再点 = 从头播
                playing = true;
                lastTick = DateTime.Now;
                if (!timer.Enabled) timer.Start();
            }
            RefreshUi();
        }

        private void StopPlay()
        {
            playing = false;
            if (timer != null) timer.Stop();
            SeekTime(0);
            RefreshUi();
        }

        private void OnPlayTick()
        {
            if (!playing || data == null) return;
            DateTime now = DateTime.Now;
            double dt = lastTick == DateTime.MinValue ? 0 : (now - lastTick).TotalSeconds;
            lastTick = now;
            if (dt < 0 || dt > 0.5) dt = 0.05;
            double nt = playTime + dt * speed;
            if (nt >= data.Duration)
            {
                nt = data.Duration;
                playing = false;
                timer.Stop();
            }
            SeekTime(nt);
            RefreshUi();
        }

        private void StepBy(int dir)
        {
            if (data == null || data.SampleCount == 0) return;
            playing = false;
            int idx = data.IndexAt(playTime);
            idx += dir;
            if (idx < 0) idx = 0;
            if (idx >= data.SampleCount) idx = data.SampleCount - 1;
            double t = data.Times[idx];
            if (dir > 0 && data.SampleCount > 1 && idx > 0 && t <= playTime + 1e-9) t += 1e-3;
            SeekTime(t);
            RefreshUi();
        }

        private void JumpEvent(int dir)
        {
            if (data == null || data.Events.Count == 0)
            {
                SetStatus("该记录没有事件。");
                return;
            }
            playing = false;
            int cur = -1;
            for (int i = 0; i < data.Events.Count; i++)
                if (data.Events[i].Time <= playTime + 1e-6) cur = i;
            int next = cur + dir;
            if (dir < 0 && cur < 0) next = data.Events.Count - 1;
            if (next < 0) next = 0;
            if (next >= data.Events.Count) next = data.Events.Count - 1;
            if (next < lstEvents.Items.Count && next >= 0)
            {
                lstEvents.SelectedIndex = next;
                lstEvents.TopIndex = Math.Max(0, next - 2);
            }
            SeekTime(data.Events[next].Time);
            RefreshUi();
            SetStatus("跳转到事件：" + data.Events[next].Kind + " " + data.Events[next].Text +
                      "（" + FormatTime(data.Events[next].Time, 1) + "）");
        }

        private void LstEvents_DoubleClick(object sender, EventArgs e)
        {
            if (data == null) return;
            int i = lstEvents.SelectedIndex;
            if (i < 0 || i >= data.Events.Count) return;
            playing = false;
            SeekTime(data.Events[i].Time);
            RefreshUi();
        }

        // 图/进度条上点选定位
        internal void SeekFromChartX(int x)
        {
            if (data == null) return;
            double t = chart.TimeAtX(x);
            playing = false;
            SeekTime(t);
            RefreshUi();
        }

        private void SeekTime(double t)
        {
            if (data == null) return;
            if (t < 0) t = 0;
            if (t > data.Duration) t = data.Duration;
            playTime = t;
            int idx = data.IndexAt(t);
            chart.CursorIndex = idx;
            chart.CursorTime = t;
            chart.Invalidate();

            suppressTrack = true;
            int tv = data.Duration > 0 ? (int)Math.Round(t / data.Duration * TrackMax) : 0;
            if (tv < track.Minimum) tv = track.Minimum;
            if (tv > track.Maximum) tv = track.Maximum;
            track.Value = tv;
            suppressTrack = false;
            lblTime.Text = FormatTime(t, 1) + " / " + FormatTime(data.Duration, 1);
        }

        private void RefreshUi()
        {
            if (btnPlay != null) btnPlay.Text = playing ? "⏸ 暂停" : "▶ 播放";
            bool has = data != null;
            btnPlay.Enabled = has;
            btnStop.Enabled = has;
            btnPrevEv.Enabled = has;
            btnNextEv.Enabled = has;
            track.Enabled = has;
            clb.Enabled = has;
            cbSpeed.Enabled = has;
        }

        private void SetStatus(string s)
        {
            if (lblStatus != null) lblStatus.Text = s;
        }

        internal static string FormatTime(double sec, int decimals)
        {
            if (double.IsNaN(sec) || double.IsInfinity(sec) || sec < 0) sec = 0;
            int h = (int)(sec / 3600);
            int m = (int)((sec - h * 3600) / 60);
            double s = sec - h * 3600 - m * 60;
            string tail;
            if (decimals >= 1)
                tail = s.ToString(decimals >= 2 ? "00.00" : "00.0", Inv);
            else
                tail = ((int)s).ToString("00", Inv);
            if (h > 0) return h.ToString("00", Inv) + ":" + m.ToString("00", Inv) + ":" + tail;
            return m.ToString("00", Inv) + ":" + tail;
        }

        // ============================================================
        // 曲线画布：深色边框白底 + 网格 + 多通道曲线 + 游标 + 图例读数
        // ============================================================
        internal sealed class ReplayChart : Panel
        {
            public DataReplayForm Owner;
            public int CursorIndex = -1;
            public double CursorTime = 0;

            private RecordData data;
            private List<int> cols = new List<int>();
            private double[] cachedMin, cachedMax;

            private const int LeftPad = 78;
            private const int RightPad = 20;
            private const int TopPad = 14;
            private const int BottomPad = 40;

            public ReplayChart()
            {
                SetStyle(ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer |
                         ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
                Paint += delegate(object s, PaintEventArgs e) { Draw(e.Graphics); };
                MouseDown += delegate(object s, MouseEventArgs e)
                {
                    if (Owner != null && e.Button == MouseButtons.Left) Owner.SeekFromChartX(e.X);
                };
            }

            public void SetData(RecordData d, List<int> columns)
            {
                data = d;
                cols = columns == null ? new List<int>() : columns;
                // 预计算每个通道范围，避免每帧遍历
                cachedMin = new double[cols.Count];
                cachedMax = new double[cols.Count];
                for (int i = 0; i < cols.Count; i++)
                {
                    double mn, mx;
                    if (data != null && data.RangeOf(cols[i], out mn, out mx))
                    {
                        cachedMin[i] = mn; cachedMax[i] = mx;
                    }
                    else { cachedMin[i] = 0; cachedMax[i] = 1; }
                }
                Invalidate();
            }

            private Rectangle PlotRect
            {
                get
                {
                    int w = Width, h = Height;
                    return new Rectangle(LeftPad, TopPad, Math.Max(10, w - LeftPad - RightPad),
                                         Math.Max(10, h - TopPad - BottomPad));
                }
            }

            // 横坐标像素 → 时刻(s)
            public double TimeAtX(int x)
            {
                Rectangle r = PlotRect;
                double dur = data == null ? 0 : data.Duration;
                if (r.Width <= 0) return 0;
                double f = (x - r.Left) / (double)r.Width;
                if (f < 0) f = 0;
                if (f > 1) f = 1;
                return dur * f;
            }

            private void Draw(Graphics g)
            {
                int W = Width, H = Height;
                g.Clear(Ui.Face);
                Rectangle r = PlotRect;
                using (SolidBrush white = new SolidBrush(Color.White))
                    g.FillRectangle(white, r);
                using (Pen ax = new Pen(Color.FromArgb(150, 150, 150)))
                    g.DrawRectangle(ax, r.Left, r.Top, r.Width, r.Height);

                using (Font f = new Font("Microsoft YaHei", 14f, FontStyle.Regular, GraphicsUnit.Pixel))
                using (Brush br = new SolidBrush(Color.Black))
                using (Pen grid = new Pen(Color.FromArgb(228, 228, 228)))
                using (StringFormat sf = new StringFormat())
                {
                    if (data == null || data.SampleCount == 0)
                    {
                        sf.Alignment = StringAlignment.Center;
                        sf.LineAlignment = StringAlignment.Center;
                        using (Font fe = new Font("Microsoft YaHei", 17f, FontStyle.Regular, GraphicsUnit.Pixel))
                        using (Brush be = new SolidBrush(Color.FromArgb(140, 140, 140)))
                            g.DrawString("请打开数据记录文件进行回放（菜单：数据 → 数据回放…）",
                                fe, be, new RectangleF(r.Left, r.Top, r.Width, r.Height), sf);
                        return;
                    }

                    double dur = Math.Max(1e-9, data.Duration);
                    // 纵向范围：当前勾选通道的并集（加 8% 余量）
                    double yMin = double.MaxValue, yMax = double.MinValue;
                    bool anySeries = false;
                    for (int i = 0; i < cols.Count; i++)
                    {
                        if (!HasValues(cols[i])) continue;
                        anySeries = true;
                        if (cachedMin[i] < yMin) yMin = cachedMin[i];
                        if (cachedMax[i] > yMax) yMax = cachedMax[i];
                    }
                    if (!anySeries)
                    {
                        yMin = 0; yMax = 1;
                    }
                    if (yMax - yMin < 1e-12)
                    {
                        double pad = Math.Max(1.0, Math.Abs(yMax) * 0.1);
                        yMin -= pad; yMax += pad;
                    }
                    else
                    {
                        double pad = (yMax - yMin) * 0.08;
                        yMin -= pad; yMax += pad;
                    }

                    // 网格 + 刻度
                    int xTicks = 10, yTicks = 5;
                    for (int i = 1; i < xTicks; i++)
                    {
                        int x = r.Left + r.Width * i / xTicks;
                        g.DrawLine(grid, x, r.Top, x, r.Bottom);
                    }
                    for (int i = 1; i < yTicks; i++)
                    {
                        int y = r.Bottom - r.Height * i / yTicks;
                        g.DrawLine(grid, r.Left, y, r.Right, y);
                    }
                    // 纵轴刻度
                    sf.Alignment = StringAlignment.Far;
                    sf.LineAlignment = StringAlignment.Center;
                    for (int i = 0; i <= yTicks; i++)
                    {
                        int y = r.Bottom - r.Height * i / yTicks;
                        double val = yMin + (yMax - yMin) * i / yTicks;
                        string s = Math.Abs(val) >= 10000 || (Math.Abs(val) < 0.001 && val != 0)
                            ? val.ToString("0.###E+0", Inv) : val.ToString("0.###", Inv);
                        g.DrawString(s, f, br, new RectangleF(2, y - 10, LeftPad - 8, 20), sf);
                    }
                    // 横轴刻度
                    sf.Alignment = StringAlignment.Center;
                    sf.LineAlignment = StringAlignment.Near;
                    for (int i = 0; i <= xTicks; i++)
                    {
                        int x = r.Left + r.Width * i / xTicks;
                        string s = FormatTime(dur * i / xTicks, dur < 20 ? 1 : 0);
                        float lx = x - 44f;
                        if (lx < 2) lx = 2;
                        if (lx + 88 > W - 2) lx = W - 90;
                        g.DrawString(s, f, br, new RectangleF(lx, r.Bottom + 6, 88, 22), sf);
                    }

                    // 曲线
                    GraphicsState st = g.Save();
                    g.SetClip(r);
                    int stride = 1;
                    if (data.SampleCount > r.Width * 2) stride = data.SampleCount / Math.Max(1, r.Width * 2);
                    for (int ci = 0; ci < cols.Count; ci++)
                    {
                        int col = cols[ci];
                        if (!HasValues(col)) continue;
                        Color c = Palette[ci % Palette.Length];
                        using (Pen p = new Pen(c, 1.8f))
                        {
                            PointF last = PointF.Empty;
                            bool hasLast = false;
                            for (int k = 0; k < data.SampleCount; k += stride)
                            {
                                double v = data.Rows[k][col];
                                if (double.IsNaN(v))
                                {
                                    // 断点：跳过，下一个有效点重新起笔
                                    hasLast = false;
                                    continue;
                                }
                                float px = r.Left + (float)(data.Times[k] / dur * r.Width);
                                float py = r.Bottom - (float)((v - yMin) / (yMax - yMin) * r.Height);
                                if (hasLast)
                                    g.DrawLine(p, last.X, last.Y, px, py);
                                last = new PointF(px, py);
                                hasLast = true;
                            }
                        }
                    }
                    g.Restore(st);

                    // 游标（竖线 + 各曲线当前点）
                    int idx = CursorIndex;
                    if (idx < 0) idx = data.IndexAt(CursorTime);
                    if (idx >= 0 && idx < data.SampleCount)
                    {
                        double ct = data.Times[idx];
                        float cx = r.Left + (float)(ct / dur * r.Width);
                        using (Pen cp = new Pen(Color.FromArgb(60, 60, 60), 1.2f))
                        {
                            cp.DashStyle = DashStyle.Dash;
                            g.DrawLine(cp, cx, r.Top, cx, r.Bottom);
                        }
                        for (int ci = 0; ci < cols.Count; ci++)
                        {
                            double v = data.Rows[idx][cols[ci]];
                            if (double.IsNaN(v)) continue;
                            float py = r.Bottom - (float)((v - yMin) / (yMax - yMin) * r.Height);
                            using (SolidBrush b = new SolidBrush(Palette[ci % Palette.Length]))
                                g.FillEllipse(b, cx - 4, py - 4, 8, 8);
                        }
                    }

                    // 图例（左上角，白底半透明框，显示 名称 = 当前值）
                    DrawLegend(g, idx);
                }
            }

            private bool HasValues(int col)
            {
                if (data == null || col < 0 || col >= data.Names.Count) return false;
                for (int i = 0; i < data.SampleCount; i++)
                    if (!double.IsNaN(data.Rows[i][col])) return true;
                return false;
            }

            private void DrawLegend(Graphics g, int idx)
            {
                List<string> text = new List<string>();
                for (int ci = 0; ci < cols.Count; ci++)
                {
                    string nm = data.Names[cols[ci]];
                    string val = "--";
                    if (idx >= 0 && idx < data.SampleCount)
                    {
                        double v = data.Rows[idx][cols[ci]];
                        if (!double.IsNaN(v)) val = v.ToString("0.####", Inv);
                    }
                    text.Add(nm + " = " + val);
                }
                if (text.Count == 0) return;
                using (Font f = new Font("Microsoft YaHei", 14f, FontStyle.Regular, GraphicsUnit.Pixel))
                {
                    int lineH = 20;
                    int maxW = 0;
                    for (int i = 0; i < text.Count; i++)
                    {
                        int w = TextRenderer.MeasureText(text[i], f).Width;
                        if (w > maxW) maxW = w;
                    }
                    int bw = maxW + 42;
                    int bh = text.Count * lineH + 10;
                    int bx = PlotRect.Left + 10, by = PlotRect.Top + 10;
                    using (SolidBrush bg = new SolidBrush(Color.FromArgb(238, 255, 255, 255)))
                        g.FillRectangle(bg, bx, by, bw, bh);
                    using (Pen pen = new Pen(Color.FromArgb(200, 200, 200)))
                        g.DrawRectangle(pen, bx, by, bw, bh);
                    for (int i = 0; i < text.Count; i++)
                    {
                        int ly = by + 5 + i * lineH;
                        using (SolidBrush sw = new SolidBrush(Palette[i % Palette.Length]))
                            g.FillRectangle(sw, bx + 8, ly + 5, 16, 5);
                        TextRenderer.DrawText(g, text[i], f,
                            new Rectangle(bx + 30, ly, bw - 34, lineH), Ui.Text,
                            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                    }
                }
            }
        }
    }
}
