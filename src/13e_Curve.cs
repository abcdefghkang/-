using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ProductCtrl
{
    // ============================================================
    // 产品参数曲线（按原 LabVIEW「产品参数曲线.vi」前面板重建）
    //   XY 图 + 曲线图例（2 列 × 5 行卡片）+ 总线状态字日志 + 底部选中曲线最大值信息
    //   原 VI 的「原理图界面」选项卡标签在参考面板上不可见，这里不画页签，只保留图表页
    // ============================================================
    public class CurveFaithfulPanel : Panel
    {
        private static readonly string[] SeriesNames = {
            "APU转速(%)","EPU转速(%)","APU排气温度(℃)","EPU排气温度(℃)","滑油压力(kPa)",
            "滑油温度(℃)","燃油压力(kPa)","EPU管路压力(kPa)","左ATS转速(%)","右ATS转速(%)"
        };
        // 曲线图例色块，与 10 路曲线一一对应
        private static readonly Color[] SeriesColors = {
            Color.FromArgb(220, 30, 30), Color.FromArgb(240, 120, 0), Color.FromArgb(225, 195, 0),
            Color.FromArgb(120, 200, 40), Color.FromArgb(0, 190, 90), Color.FromArgb(0, 185, 185),
            Color.FromArgb(40, 120, 230), Color.FromArgb(150, 80, 220), Color.FromArgb(230, 40, 200),
            Color.FromArgb(240, 150, 190)
        };
        // 各参数满量程：纵轴为百分比(0~110)，曲线按满量程折算后绘制
        private static readonly double[] FullScale = { 110, 110, 500, 500, 400, 120, 400, 300, 100, 100 };

        // 图例卡片内名称最长「EPU管路压力(kPa)」14px 需宽 127，名称列放到 128 (x=18..146 贴 inner 右缘)
        private static readonly Font LegendFont =
            new Font("Microsoft YaHei", 14f, FontStyle.Regular, GraphicsUnit.Pixel);

        private static readonly Color PageBg = Ui.Face;
        private static readonly Color ItemBg = Color.FromArgb(236, 236, 236);
        private static readonly Color ItemText = Ui.Text;

        private long lastVersion = 0;
        private ChartCanvas canvas;
        private Panel headBar;
        private Button btnBack, ledTest;
        private Label lblLegendTitle, lblLogTitle;
        private Label lblTestCap, lblTestState, lblCurveCap, lblMaxCap, lblTimeCap;
        private Label lblCurveVal, lblMaxVal, lblTimeVal;
        private TextBox logBox;
        private readonly Label[] legendVals = new Label[10];
        private readonly Panel[] legendOuter = new Panel[10];
        private readonly Panel[] legendInner = new Panel[10];
        private int selected = 0;
        private readonly List<string> logLines = new List<string>();
        private readonly Dictionary<string, string> lastWords = new Dictionary<string, string>();
        private DateTime lastLogTime = DateTime.MinValue;

        public CurveFaithfulPanel()
        {
            this.BackColor = PageBg;
            // 1920×1080 屏扣掉任务栏后的工作客户区（1920×1009），运行期 1:1 不缩放
            this.Size = new Size(1920, 1009);
            Build();
            Arrange();
        }

        private void Build()
        {
            headBar = Ui.HeadBar(this, "产品控制器总线重要参数", "10 路参数", 0, 0, Width);

            // 工具栏：原面板左上是一排小图标，这里只保留有实际动作的「返回」
            btnBack = new Button();
            btnBack.Text = "← 返回总线主界面";
            btnBack.Font = Ui.FS;
            btnBack.Size = new Size(152, 24);
            btnBack.FlatStyle = FlatStyle.Flat;
            btnBack.FlatAppearance.BorderColor = Ui.Sh;
            btnBack.BackColor = Color.FromArgb(233, 233, 233);
            btnBack.ForeColor = Ui.Text;
            btnBack.TabStop = false;
            btnBack.UseVisualStyleBackColor = false;
            btnBack.Click += delegate
            {
                FaithfulMainForm f = this.FindForm() as FaithfulMainForm;
                if (f != null) { f.ShowPanel("riu"); return; }
                Form w = this.FindForm();
                if (w != null) w.Close();
            };
            this.Controls.Add(btnBack);

            // XY 图
            canvas = new ChartCanvas();
            canvas.Owner = this;
            this.Controls.Add(canvas);

            // 曲线图例（2 列 × 5 行卡片）
            lblLegendTitle = Ui.Label("曲线图例", 0, 0, 200, Ui.LabelH);
            this.Controls.Add(lblLegendTitle);
            for (int i = 0; i < 10; i++) this.Controls.Add(MakeLegendItem(i));

            // 总线状态字日志
            lblLogTitle = Ui.Label("总线状态字日志", 0, 0, 343, Ui.LabelH);
            this.Controls.Add(lblLogTitle);
            logBox = new TextBox();
            logBox.Multiline = true;
            logBox.ScrollBars = ScrollBars.Vertical;
            logBox.ReadOnly = true;
            logBox.BackColor = Color.White;
            logBox.ForeColor = Ui.Text;
            logBox.Font = Ui.FS;
            this.Controls.Add(logBox);

            // 底部：试验状态 + 选中曲线最大值信息
            ledTest = new Button();
            ledTest.Text = "";
            ledTest.FlatStyle = FlatStyle.Flat;
            ledTest.FlatAppearance.BorderSize = 0;
            ledTest.BackColor = Ui.FpLedOff;
            ledTest.TabStop = false;
            ledTest.Enabled = false;   // 只作指示灯
            this.Controls.Add(ledTest);

            lblTestCap = Ui.Label("试验状态", 0, 0, 90, Ui.LabelH);
            this.Controls.Add(lblTestCap);
            lblTestState = Ui.Label("停止", 0, 0, 60, Ui.LabelH);
            lblTestState.ForeColor = Ui.Sub;
            this.Controls.Add(lblTestState);

            lblCurveCap = Ui.Label("图中曲线", 0, 0, 70, Ui.LabelH);
            this.Controls.Add(lblCurveCap);
            lblCurveVal = ValueBox();

            lblMaxCap = Ui.Label("最大值", 0, 0, 55, Ui.LabelH);
            this.Controls.Add(lblMaxCap);
            lblMaxVal = ValueBox();

            lblTimeCap = Ui.Label("在时刻", 0, 0, 55, Ui.LabelH);
            this.Controls.Add(lblTimeCap);
            lblTimeVal = ValueBox();

            SelectSeries(0);
        }

        // 底部三个读数框（凹陷白底，与原面板一致）
        private Label ValueBox()
        {
            Label l = new Label();
            l.BackColor = Color.White;
            l.ForeColor = Ui.Text;
            l.BorderStyle = BorderStyle.Fixed3D;
            l.TextAlign = ContentAlignment.MiddleLeft;
            l.Padding = new Padding(6, 0, 0, 0);
            l.Font = Ui.F;
            l.UseCompatibleTextRendering = true;
            this.Controls.Add(l);
            return l;
        }

        // 图例卡片：复选框 + 名称 + 色块 + 当前值（原面板 154×64，内部 146×56）
        private Panel MakeLegendItem(int i)
        {
            Panel outer = new Panel();
            outer.Size = new Size(154, 64);
            outer.BackColor = Ui.Sh;   // 露出的 4px 作分组框边框
            outer.Tag = i;

            Panel inner = new Panel();
            inner.Location = new Point(4, 4);
            inner.Size = new Size(146, 56);
            inner.BackColor = ItemBg;
            inner.Tag = i;
            inner.Click += delegate { SelectSeries(i); };
            outer.Controls.Add(inner);

            CheckBox ck = new CheckBox();
            ck.Location = new Point(2, 1);
            ck.Size = new Size(16, 16);
            ck.Tag = i;
            ck.Checked = true;
            ck.BackColor = Color.Transparent;
            ck.CheckedChanged += delegate(object s, EventArgs e)
            {
                CheckBox c = (CheckBox)s;
                int k = (int)c.Tag;
                canvas.SetVisible(k, c.Checked);
                SelectSeries(k);
            };
            inner.Controls.Add(ck);

            Label name = new Label();
            name.Text = SeriesNames[i];
            name.Font = LegendFont;
            name.ForeColor = ItemText;
            name.BackColor = Color.Transparent;
            name.Location = new Point(18, 0);
            name.Size = new Size(128, 18);
            name.TextAlign = ContentAlignment.MiddleLeft;
            name.UseCompatibleTextRendering = true;
            name.Tag = i;
            name.Click += delegate { SelectSeries(i); };
            inner.Controls.Add(name);

            Panel sw = new Panel();
            sw.Location = new Point(2, 26);
            sw.Size = new Size(21, 22);
            sw.BackColor = SeriesColors[i];
            sw.BorderStyle = BorderStyle.FixedSingle;
            sw.Tag = i;
            sw.Click += delegate { SelectSeries(i); };
            inner.Controls.Add(sw);

            Label v = new Label();
            v.Text = "0.0";
            v.Location = new Point(26, 26);
            v.Size = new Size(116, 24);
            v.BackColor = Color.White;
            v.ForeColor = Ui.Text;
            v.BorderStyle = BorderStyle.Fixed3D;
            v.TextAlign = ContentAlignment.MiddleRight;
            v.Padding = new Padding(0, 0, 4, 0);
            v.Font = Ui.F;
            v.UseCompatibleTextRendering = true;
            v.Tag = i;
            v.Click += delegate { SelectSeries(i); };
            inner.Controls.Add(v);

            legendVals[i] = v;
            legendOuter[i] = outer;
            legendInner[i] = inner;
            return outer;
        }

        // 按当前尺寸重排：图谱随宽高伸缩，图例/日志贴右，底部信息栏贴底
        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Arrange();
        }

        private void Arrange()
        {
            if (canvas == null) return;
            int w = Width, h = Height;

            if (headBar != null) headBar.Width = w;
            if (btnBack != null) btnBack.Location = new Point(8, 31);

            int rx = Math.Max(700, w - 360);          // 右列左边界（列宽 343 + 右边距 17）
            int bottomY = h - 74;                     // 底部信息栏顶
            canvas.SetBounds(13, 62,
                Math.Max(320, rx - 25),
                Math.Max(200, bottomY - 62 - 10));

            if (lblLegendTitle != null) lblLegendTitle.SetBounds(rx, 58, 200, Ui.LabelH);
            for (int i = 0; i < 10; i++)
            {
                if (legendOuter[i] == null) continue;
                legendOuter[i].SetBounds(rx + 12 + (i % 2) * 164, 84 + (i / 2) * 70, 154, 64);
            }

            if (lblLogTitle != null) lblLogTitle.SetBounds(rx, 468, 343, Ui.LabelH);
            if (logBox != null) logBox.SetBounds(rx, 494, 343, Math.Max(90, bottomY - 8 - 494));

            if (ledTest != null)
            {
                ledTest.SetBounds(30, bottomY + 17, 16, 16);
                lblTestCap.SetBounds(52, bottomY + 14, 72, Ui.LabelH);
                lblTestState.SetBounds(128, bottomY + 14, 60, Ui.LabelH);
            }
            if (lblCurveCap != null)
            {
                lblCurveCap.SetBounds(196, bottomY + 14, 84, Ui.LabelH);
                lblCurveVal.SetBounds(284, bottomY + 2, 240, 38);
                lblMaxCap.SetBounds(548, bottomY + 14, 60, Ui.LabelH);
                lblMaxVal.SetBounds(612, bottomY + 2, 240, 38);
                lblTimeCap.SetBounds(876, bottomY + 14, 60, Ui.LabelH);
                lblTimeVal.SetBounds(940, bottomY + 2, 280, 38);
            }
            Invalidate(true);
        }

        public void RefreshValues()
        {
            if (VarBus.TotalVersion == lastVersion) return;
            lastVersion = VarBus.TotalVersion;
            canvas.PushFromGlobal();
            canvas.Invalidate();
            for (int i = 0; i < 10; i++)
            {
                double d;
                if (VarBus.TryGetDouble(SeriesNames[i], out d))
                    legendVals[i].Text = d.ToString("0.0");
            }
            bool on;
            bool run = VarBus.TryGetBool("试验状态", out on) && on;
            ledTest.BackColor = run ? Ui.FpLedOn : Ui.FpLedOff;
            lblTestState.Text = run ? "运行" : "停止";
            lblTestState.ForeColor = run ? Ui.Ok : Ui.Sub;
            UpdateBottom();
            UpdateLog();
        }

        // 供图例名称点击与画面点选共用；同时高亮对应图例项
        public void SelectSeries(int i)
        {
            if (i < 0 || i >= 10) return;
            selected = i;
            for (int k = 0; k < 10; k++)
            {
                if (legendOuter[k] == null) continue;
                bool on = (k == i);
                legendOuter[k].BackColor = on ? Ui.Nav : Ui.Sh;
                legendInner[k].BackColor = on ? Color.FromArgb(255, 255, 214) : ItemBg;
            }
            UpdateBottom();
        }

        private void UpdateBottom()
        {
            if (lblCurveVal == null) return;
            lblCurveVal.Text = SeriesNames[selected];
            List<double> s = canvas.SeriesOf(selected);
            if (s == null || s.Count == 0)
            {
                // 原工程：时间标签为空时 最大值 / 在时刻 都写 NaN
                lblMaxVal.Text = "NaN";
                lblTimeVal.Text = "NaN";
                return;
            }
            double mx = double.MinValue;
            int idx = 0;
            for (int i = 0; i < s.Count; i++)
                if (s[i] > mx) { mx = s[i]; idx = i; }
            lblMaxVal.Text = mx.ToString("0.00");
            lblTimeVal.Text = TimeSpan.FromSeconds(canvas.StampOf(idx)).ToString(@"hh\:mm\:ss\.fff");
        }

        // 总线状态字/故障字变化时追加一行日志（每秒最多一条，最多留 200 行）
        private void UpdateLog()
        {
            string[] names = VarBus.Names;
            bool changed = false;
            for (int i = 0; i < names.Length; i++)
            {
                string n = names[i];
                if (n.IndexOf("状态字") < 0 && n.IndexOf("故障字") < 0) continue;
                object v = VarBus.Get(n);
                if (v == null) continue;
                string now = Convert.ToString(v);
                string old = "";
                bool has = lastWords.TryGetValue(n, out old);
                if (has && old == now) continue;
                lastWords[n] = now;
                if (!has) continue;                     // 首次只登记，不写日志
                if ((DateTime.Now - lastLogTime).TotalSeconds < 1) continue;
                lastLogTime = DateTime.Now;
                logLines.Add("[" + DateTime.Now.ToString("HH:mm:ss") + "] " + n + " = " + now);
                changed = true;
            }
            if (!changed) return;
            while (logLines.Count > 200) logLines.RemoveAt(0);
            logBox.Text = string.Join("\r\n", logLines.ToArray());
            logBox.SelectionStart = logBox.Text.Length;
            logBox.ScrollToCaret();
        }

        // ============================================================
        // 图表：XY 图，纵轴 0~110%，横轴 00h / mm m ss s
        // ============================================================
        private class ChartCanvas : Panel
        {
            public const double SecondsPerSample = 3.048;
            private readonly List<List<double>> series = new List<List<double>>();
            // 时间标签（对应原工程 缓冲区[XYGraph].vi 输出的「时间标签」）
            private readonly List<double> stamps = new List<double>();
            private readonly bool[] vis = new bool[10];
            public CurveFaithfulPanel Owner;

            public ChartCanvas()
            {
                this.BackColor = PageBg;
                for (int i = 0; i < 10; i++) { series.Add(new List<double>()); vis[i] = true; }
                this.SetStyle(ControlStyles.AllPaintingInWmPaint |
                              ControlStyles.OptimizedDoubleBuffer |
                              ControlStyles.UserPaint, true);
                this.Paint += new PaintEventHandler(Draw);
            }

            public List<double> SeriesOf(int i) { return (i >= 0 && i < 10) ? series[i] : null; }

            // 原工程 Action Max Line Value.vi：Array Max&Min 取到 max index 后，
            // 用同一索引去「时间标签」数组里取「在时刻」
            public double StampOf(int i)
            {
                return (i >= 0 && i < stamps.Count) ? stamps[i] : 0.0;
            }
            public void SetVisible(int i, bool v)
            {
                if (i >= 0 && i < 10) { vis[i] = v; Invalidate(); }
            }

            public void PushFromGlobal()
            {
                double next = stamps.Count == 0 ? 0.0 : stamps[stamps.Count - 1] + SecondsPerSample;
                for (int i = 0; i < 10; i++)
                {
                    double d;
                    if (VarBus.TryGetDouble(SeriesNames[i], out d))
                    {
                        series[i].Add(d);
                        if (series[i].Count > 900) series[i].RemoveAt(0);
                    }
                }
                stamps.Add(next);
                if (stamps.Count > 900) stamps.RemoveAt(0);
            }

            // 绘图区留白以刻度文字为准：左侧放纵向 0~110 刻度与轴名，底部放时间刻度
            private static int LeftOf(int w) { return 84; }
            private static int RightOf(int w) { return w - 18; }
            private static int TopOf(int h) { return 16; }
            private static int BottomOf(int h) { return h - 40; }

            // 图上点选：取点击处纵向距离最近、且误差在 24px 内的可见曲线
            protected override void OnMouseClick(MouseEventArgs e)
            {
                base.OnMouseClick(e);
                if (Owner == null) return;
                int left = LeftOf(this.Width), right = RightOf(this.Width);
                int top = TopOf(this.Height), bottom = BottomOf(this.Height);
                if (right <= left || bottom <= top) return;
                if (e.X < left || e.X > right || e.Y < top || e.Y > bottom) return;

                int dxs = right - left;
                int idx = -1;
                double best = 1e9;
                for (int i = 0; i < 10; i++)
                {
                    if (!vis[i]) continue;
                    List<double> s = series[i];
                    if (s.Count == 0) continue;
                    int k = (int)((e.X - left) * 899.0 / dxs);
                    if (k >= s.Count) k = s.Count - 1;
                    if (k < 0) continue;
                    double pw = Math.Max(1.0, FullScale[i]);
                    float y = bottom - (float)(s[k] / pw * 100.0 / 110.0 * (bottom - top));
                    double dist = Math.Abs(y - e.Y);
                    if (dist < best) { best = dist; idx = i; }
                }
                if (idx >= 0 && best <= 24) Owner.SelectSeries(idx);
            }

            private void Draw(object sender, PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                int W = this.Width, H = this.Height;
                // 绘图区（刻度文字按 15px 计算留白）
                int left = LeftOf(W), right = RightOf(W);
                int top = TopOf(H), bottom = BottomOf(H);
                using (Brush page = new SolidBrush(PageBg))
                    g.FillRectangle(page, this.ClientRectangle);
                if (right <= left || bottom <= top) return;
                // 绘图区：白底浅灰网格
                using (Brush bk = new SolidBrush(Color.White))
                    g.FillRectangle(bk, left, top, right - left, bottom - top);

                using (Pen grid = new Pen(Color.FromArgb(226, 226, 226)))
                {
                    // 横轴 16 格（每格 3 分钟），纵轴 22 格（每格 5%）
                    for (int i = 1; i < 16; i++)
                    {
                        int x = left + (right - left) * i / 16;
                        g.DrawLine(grid, x, top, x, bottom);
                    }
                    for (int i = 1; i < 22; i++)
                    {
                        int y = bottom - (bottom - top) * i / 22;
                        g.DrawLine(grid, left, y, right, y);
                    }
                }
                using (Pen ax = new Pen(Color.FromArgb(150, 150, 150)))
                    g.DrawRectangle(ax, left, top, right - left, bottom - top);

                using (Font f = new Font("Microsoft YaHei", 15f, FontStyle.Regular, GraphicsUnit.Pixel))
                using (Brush br = new SolidBrush(Color.Black))
                {
                    // 纵轴 0.0 ~ 110.0，每 5 一格，刻度在纵轴左侧
                    for (int i = 0; i <= 22; i++)
                    {
                        int y = bottom - (bottom - top) * i / 22;
                        string t = (i * 5).ToString("0.0");
                        SizeF sz = g.MeasureString(t, f);
                        g.DrawString(t, f, br, left - 8 - sz.Width, y - sz.Height / 2f);
                    }
                    // 纵轴标题（竖排）
                    Matrix save = g.Transform;
                    g.TranslateTransform(14, (top + bottom) / 2f);
                    g.RotateTransform(-90);
                    SizeF sz2 = g.MeasureString("百分比(%)", f);
                    g.DrawString("百分比(%)", f, br, -sz2.Width / 2f, -sz2.Height / 2f);
                    g.Transform = save;

                    // 横轴：整条记录 45 分钟，每格 3 分钟，刻度写「分:秒」
                    for (int i = 0; i <= 16; i++)
                    {
                        int x = left + (right - left) * i / 16;
                        int mm = i * 3;
                        string s = (mm / 60).ToString("00") + ":" + (mm % 60).ToString("00");
                        SizeF w1 = g.MeasureString(s, f);
                        float lx = x - w1.Width / 2f;
                        if (lx < 0) lx = 0;
                        if (lx + w1.Width > W - 2) lx = W - 2 - w1.Width;
                        g.DrawString(s, f, br, lx, bottom + 9);
                    }
                }

                // 还没采到历史点：给出明确空态，避免看起来像坏掉的空图
                bool any = false;
                for (int i = 0; i < 10; i++) if (vis[i] && series[i].Count >= 2) { any = true; break; }
                if (!any)
                {
                    using (Font fe = new Font("Microsoft YaHei", 16f, FontStyle.Regular, GraphicsUnit.Pixel))
                    using (Brush be = new SolidBrush(Color.FromArgb(150, 150, 150)))
                    using (StringFormat sf = new StringFormat())
                    {
                        sf.Alignment = StringAlignment.Center;
                        sf.LineAlignment = StringAlignment.Center;
                        g.DrawString("等待采集数据…（曲线按 45 分钟滚动）", fe, be,
                            new RectangleF(left, top, right - left, bottom - top), sf);
                    }
                }

                GraphicsState st = g.Save();
                g.SetClip(new Rectangle(left, top, right - left, bottom - top));
                for (int i = 0; i < 10; i++)
                {
                    if (!vis[i]) continue;
                    List<double> s = series[i];
                    if (s.Count < 2) continue;
                    using (Pen p = new Pen(SeriesColors[i], 1.4f))
                    {
                        double pw = Math.Max(1.0, FullScale[i]);
                        for (int k = 1; k < s.Count; k++)
                        {
                            float x1 = left + (float)((k - 1) * (right - left) / 899.0);
                            float x2 = left + (float)(k * (right - left) / 899.0);
                            float y1 = bottom - (float)(s[k - 1] / pw * 100.0 / 110.0 * (bottom - top));
                            float y2 = bottom - (float)(s[k] / pw * 100.0 / 110.0 * (bottom - top));
                            g.DrawLine(p, x1, y1, x2, y2);
                        }
                    }
                }
                g.Restore(st);
            }
        }
    }
}
