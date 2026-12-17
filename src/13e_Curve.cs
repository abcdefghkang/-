using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ProductCtrl
{
    // ============================================================
    // 产品参数曲线（按 _工程解析报告\assets\curve\panel.png 重建）
    //   原理图界面：产品测控系统原理框图
    //   图表界面：  10 路参数曲线 + 曲线图例 + 总线状态字日志 + 选中曲线最大值信息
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

        private static readonly Color PageBg = Ui.Face;
        private static readonly Color ItemBg = Ui.Face;
        private static readonly Color ItemText = Ui.Text;

        public static int StartTab = 1;

        private long lastVersion = 0;
        private ChartCanvas canvas;
        private Panel headBar;
        private Panel pageHost;
        // 右列控件的设计 X，窗口尺寸变化时按 (Width-BaseW) 整体平移
        private readonly Dictionary<Control, int> rightCol = new Dictionary<Control, int>();
        private readonly Label[] legendVals = new Label[10];
        private readonly Panel[] legendOuter = new Panel[10];
        private readonly Panel[] legendInner = new Panel[10];
        private int selected = 0;
        private Label detName, detFS, detCur, detMax, detTime;
        private Button ledTest;
        private Label lblTestState;

        public CurveFaithfulPanel()
        {
            this.BackColor = PageBg;
            // 基准尺寸：1920×1080 屏扣掉任务栏与菜单/状态栏后的内容区（1920×938），运行期 1:1 不缩放
            this.Size = new Size(BaseW, 938);
            Fp.ClearRegistries();
            Build();
        }

        // 设计基准宽度；右列（图例/选中曲线/读图说明）与页签按此基准摆放，窗口尺寸变化时贴右平移
        private const int BaseW = 1920;

        private void Build()
        {
            // 顶部标题条（经典灰渐变 + 深蓝字）
            headBar = Ui.HeadBar(this, "产品控制器总线重要参数", "10 路参数", 0, 0, BaseW);

            // 工具栏：只保留有实际动作的「返回」，以及试验状态指示灯
            Button back = new Button();
            back.Text = "← 返回总线主界面";
            back.Font = Ui.FS;
            back.Location = new Point(8, 30);
            back.Size = new Size(152, 24);
            back.FlatStyle = FlatStyle.Flat;
            back.FlatAppearance.BorderColor = Ui.Sh;
            back.BackColor = Color.FromArgb(233, 233, 233);
            back.ForeColor = Ui.Text;
            back.TabStop = false;
            back.UseVisualStyleBackColor = false;
            back.Click += delegate
            {
                FaithfulMainForm f = this.FindForm() as FaithfulMainForm;
                if (f != null) f.ShowPanel("riu");
            };
            this.Controls.Add(back);

            ledTest = new LedButton();
            ledTest.Location = new Point(186, 33);
            ledTest.Size = new Size(18, 18);
            ledTest.Text = "";
            ledTest.BackColor = Ui.FpLedOff;
            ledTest.TabStop = false;
            this.Controls.Add(ledTest);
            this.Controls.Add(Ui.Label("试验状态", 210, 28, 74, 26));
            lblTestState = Ui.Label("停止", 286, 28, 60, 26);
            lblTestState.ForeColor = Ui.Sub;
            this.Controls.Add(lblTestState);

            // 页面内容区（页签在右上，内容从 y=58 开始）
            pageHost = new Panel();
            pageHost.Location = new Point(0, 58);
            pageHost.Size = new Size(BaseW, Height - 58);
            pageHost.BackColor = PageBg;
            this.Controls.Add(pageHost);

            // 原理图界面（原另一个选项卡页）
            schematicPage = new Panel();
            schematicPage.Dock = DockStyle.Fill;
            schematicPage.BackColor = PageBg;
            schematicPage.Controls.Add(new SchematicCanvas());
            pageHost.Controls.Add(schematicPage);

            Panel p1 = new Panel();
            p1.Dock = DockStyle.Fill;
            p1.BackColor = PageBg;
            pageHost.Controls.Add(p1);

            // 两个页签（经典灰页签）
            tab0 = PageTab(Spec.CurveTabs[0], 1600);
            tab1 = PageTab(Spec.CurveTabs[1], 1704);

            canvas = new ChartCanvas();
            canvas.Owner = this;
            canvas.Location = new Point(12, 8);
            canvas.Size = new Size(BaseW - 421, Height - 74);
            p1.Controls.Add(canvas);

            BuildLegend(p1);
            BuildDetail(p1);
            SelectSeries(0);

            ShowPage(StartTab == 0 ? 0 : 1);
            Arrange();
        }

        // 按当前尺寸重排：标题条/内容区/图谱随宽度、高度伸缩，右列与页签贴右边
        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Arrange();
        }

        private void Arrange()
        {
            if (pageHost == null || canvas == null) return;
            int w = Width, h = Height;
            if (headBar != null) headBar.Width = w;
            pageHost.SetBounds(0, 58, w, Math.Max(120, h - 58));
            canvas.SetBounds(12, 8, Math.Max(320, w - 421), Math.Max(200, pageHost.Height - 16));

            int dx = w - BaseW;
            foreach (KeyValuePair<Control, int> kv in rightCol)
                kv.Key.Left = kv.Value + dx;

            if (tab1 != null)
            {
                tab1.Left = w - 216;
                tab0.Left = tab1.Left - 104;
            }
            Invalidate(true);
        }

        private Panel schematicPage;
        private Button tab0, tab1;

        private Button PageTab(string text, int x)
        {
            Button b = new Button();
            b.Text = text;
            b.Font = Ui.FS;
            b.Location = new Point(x, 28);
            b.Size = new Size(100, 26);   // 22 高会压掉 15px 字的上/下半，文字被裁
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderColor = Ui.Sh;
            b.BackColor = Ui.Head;
            b.ForeColor = Ui.Sub;
            b.UseCompatibleTextRendering = true;
            b.UseVisualStyleBackColor = false;
            b.TabStop = false;
            b.Click += delegate
            {
                ShowPage(b == tab0 ? 0 : 1);
            };
            this.Controls.Add(b);
            return b;
        }

        private void ShowPage(int idx)
        {
            if (schematicPage == null) return;
            schematicPage.Visible = (idx == 0);
            foreach (Control c in schematicPage.Parent.Controls)
                if (c != schematicPage) c.Visible = (idx != 0);
            tab0.BackColor = idx == 0 ? Ui.Face : Ui.Head;
            tab0.ForeColor = idx == 0 ? Ui.Nav : Ui.Sub;
            tab1.BackColor = idx == 1 ? Ui.Face : Ui.Head;
            tab1.ForeColor = idx == 1 ? Ui.Nav : Ui.Sub;
        }

        // ---------------- 曲线图例（10 行：勾选框 + 色块 + 名称 + 当前值） ----------------
        private void BuildLegend(Control host)
        {
            Panel head = Ui.HeadBar(host, "曲线图例", "10 路", 1527, 8, 391);
            head.Controls[1].Visible = false;
            rightCol[head] = 1527;
            for (int i = 0; i < 10; i++)
                host.Controls.Add(MakeLegendItem(i, 1527, 42 + i * 44));
        }

        private Panel MakeLegendItem(int i, int x, int y)
        {
            Panel outer = new Panel();
            outer.Location = new Point(x, y);
            outer.Size = new Size(391, 42);
            outer.BackColor = Ui.Sh;   // 露出的 2px 为分组框边框
            outer.Tag = i;
            rightCol[outer] = x;

            Panel inner = new Panel();
            inner.Location = new Point(2, 2);
            inner.Size = new Size(387, 38);
            inner.BackColor = ItemBg;
            inner.Tag = i;
            inner.Click += delegate { SelectSeries(i); };
            outer.Controls.Add(inner);

            CheckBox ck = new CheckBox();
            ck.Location = new Point(10, 11);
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

            Panel sw = new Panel();
            sw.Location = new Point(36, 10);
            sw.Size = new Size(18, 18);
            sw.BackColor = SeriesColors[i];
            sw.BorderStyle = BorderStyle.FixedSingle;
            sw.Tag = i;
            sw.Click += delegate { SelectSeries(i); };
            inner.Controls.Add(sw);

            Label name = new Label();
            name.Text = SeriesNames[i];
            name.Font = Ui.F;
            name.ForeColor = ItemText;
            name.BackColor = Color.Transparent;
            name.Location = new Point(62, 7);
            name.Size = new Size(166, 24);
            name.TextAlign = ContentAlignment.MiddleLeft;
            name.UseCompatibleTextRendering = true;
            name.Tag = i;
            name.Click += delegate { SelectSeries(i); };
            inner.Controls.Add(name);

            Label v = new Label();
            v.Text = "0.0";
            v.Location = new Point(232, 7);
            v.Size = new Size(148, 24);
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

        // ---------------- 选中曲线详情 + 读图说明 ----------------
        private void BuildDetail(Control host)
        {
            Panel head = Ui.HeadBar(host, "选中曲线", "", 1527, 494, 391);
            head.Controls[1].Visible = false;
            rightCol[head] = 1527;
            detName = DetailRow(host, 0, "曲线");
            detFS = DetailRow(host, 1, "满量程");
            detCur = DetailRow(host, 2, "当前值");
            detMax = DetailRow(host, 3, "最大值");
            detTime = DetailRow(host, 4, "在时刻");

            Panel tipHead = Ui.HeadBar(host, "读图说明", "", 1527, 706, 391);
            tipHead.Controls[1].Visible = false;
            rightCol[tipHead] = 1527;
            Label tip = Ui.Label(
                "纵轴：各参数按自身满量程折算的百分比\r\n" +
                "横轴：45 分钟滚动，一格 3 分钟\r\n" +
                "点图例名称或图上曲线可切换选中曲线",
                1537, 740, 372, 92);
            tip.Font = Ui.FS;
            tip.ForeColor = Ui.Sub;
            tip.TextAlign = ContentAlignment.TopLeft;
            rightCol[tip] = 1537;
            host.Controls.Add(tip);
        }

        private Label DetailRow(Control host, int row, string text)
        {
            int y = 526 + row * 36;
            Label cap = Ui.Label(text, 1537, y, 74, 24);
            rightCol[cap] = 1537;
            host.Controls.Add(cap);
            return ValueBox(host, 1618, y - 1, 290, 26);
        }

        private Label ValueBox(Control host, int x, int y, int w, int h)
        {
            Label l = new Label();
            l.Location = new Point(x, y);
            l.Size = new Size(w, h);
            l.BackColor = Color.White;
            l.ForeColor = Ui.Text;
            l.BorderStyle = BorderStyle.Fixed3D;
            l.TextAlign = ContentAlignment.MiddleLeft;
            l.Padding = new Padding(4, 0, 0, 0);
            l.Font = Ui.F;
            l.UseCompatibleTextRendering = true;
            rightCol[l] = x;
            host.Controls.Add(l);
            return l;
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
            bool on = VarBus.TryGetBool("试验状态", out on) && on;
            ledTest.BackColor = on ? Ui.FpLedOn : Ui.FpLedOff;
            lblTestState.Text = on ? "运行" : "停止";
            lblTestState.ForeColor = on ? Ui.Ok : Ui.Sub;
            UpdateBottom();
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
            detName.Text = SeriesNames[selected];
            detFS.Text = FullScale[selected].ToString("0.#") + " " + UnitOf(SeriesNames[selected]);
            List<double> s = canvas.SeriesOf(selected);
            if (s == null || s.Count == 0)
            {
                // 原工程：时间标签为空时 最大值 / 在时刻 都写 NaN
                detCur.Text = "—";
                detMax.Text = "NaN";
                detTime.Text = "NaN";
                return;
            }
            detCur.Text = s[s.Count - 1].ToString("0.0");
            double mx = double.MinValue;
            int idx = 0;
            for (int i = 0; i < s.Count; i++)
                if (s[i] > mx) { mx = s[i]; idx = i; }
            detMax.Text = mx.ToString("0.00");
            detTime.Text = TimeSpan.FromSeconds(canvas.StampOf(idx)).ToString(@"hh\:mm\:ss\.fff");
        }

        // 从「滑油压力(kPa)」里取量纲，满量程读数用
        private static string UnitOf(string name)
        {
            int a = name.IndexOf('('), b = name.LastIndexOf(')');
            return (a >= 0 && b > a) ? name.Substring(a + 1, b - a - 1) : "";
        }

        // ============================================================
        // 图表：黑底 XY 图，纵轴 0~110%，横轴 00h / mm m ss s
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
                // 参考图：控件底为浅灰 221，绘图区（黑底）在控件内 (81,13)-(1507,870)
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
                // 绘图区：白底浅灰网格（与综合台软件一致，不再用黑底）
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

        // ============================================================
        // 原理图界面：产品测控系统原理框图
        // ============================================================
        private class SchematicCanvas : Panel
        {
            private static readonly Color Line = Ui.Nav;
            private static readonly Color BoxFill = Color.FromArgb(236, 236, 236);
            private static readonly Color Ink = Ui.Text;

            public SchematicCanvas()
            {
                this.Dock = DockStyle.Fill;
                this.BackColor = PageBg;
                this.SetStyle(ControlStyles.AllPaintingInWmPaint |
                              ControlStyles.OptimizedDoubleBuffer |
                              ControlStyles.UserPaint, true);
                this.Paint += new PaintEventHandler(Draw);
            }

            private void Draw(object sender, PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(PageBg);

                using (Font ft = new Font("Microsoft YaHei", 18f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (Brush br = new SolidBrush(Ink))
                {
                    string t = "产品测控系统原理框图";
                    SizeF sz = g.MeasureString(t, ft);
                    g.DrawString(t, ft, br, (this.Width - sz.Width) / 2f, 14);
                }

                // 框图整体居中（画布比图宽时左右留白均衡）
                g.TranslateTransform(Math.Max(0, (this.Width - 1560) / 2), 0);

                DrawBox(g, 90, 150, 250, 132, "被测产品（APSC）",
                    new string[] { "飞机总线 LRU", "429 收发 / 422 接口", "离散量与模拟量" });
                DrawBox(g, 460, 150, 250, 132, "接口适配箱",
                    new string[] { "429 收发耦合", "422 / 离散量转接", "ATS 执行接口" });
                DrawBox(g, 820, 108, 330, 232, "PXI 实时测控机箱",
                    new string[] { "PXIe-8840 RT 控制器", "CHR429 板卡  4 收 / 8 发", "PXIe-4302  32 路 AI", "PXI-6515  96 DI / 32 DO" });
                DrawBox(g, 1250, 150, 300, 132, "上位机  产品测控软件",
                    new string[] { "参数监控 / 曲线 / 校准", "命令表 → 422 帧", "变量总线 + 试验日志" });
                DrawBox(g, 460, 432, 250, 100, "起动电机 / ATS",
                    new string[] { "28V 供电与开关", "ATS 电磁铁控制" });
                DrawBox(g, 820, 442, 330, 100, "TDK 程控电源",
                    new string[] { "28V 电压设定", "Modbus RTU 串口" });
                DrawBox(g, 1250, 372, 300, 100, "数据库 / 报表",
                    new string[] { "TestData.mdb / .accdb", "TDMS 曲线数据" });

                DrawArrow(g, 340, 216, 460, 216, "429 / 422 / 离散量", true, 20);
                DrawArrow(g, 710, 216, 820, 216, "适配转接", true, 0);
                DrawArrow(g, 1150, 216, 1250, 216, "TCP 6001 以太网", true, 20);
                DrawArrow(g, 985, 340, 985, 442, "Modbus RTU 串口", true, 0);
                DrawArrow(g, 820, 492, 710, 492, "28V 供电", true, 0);
                DrawArrow(g, 585, 282, 585, 432, "ATS 指令", true, 0);
                DrawArrow(g, 1400, 282, 1400, 372, "试验数据 / 校准系数", true, 0);

                // 图例（页高只有 842，整体上移，保证说明文字不被裁掉）
                int lx = 90, ly = 570;
                LegendRow(g, lx, ly, Color.FromArgb(220, 30, 30), "429 总线（4 收 / 8 发，标号 91 项）");
                LegendRow(g, lx, ly + 34, Color.FromArgb(40, 120, 230), "422 报文（AA55 帧头 + 双字节校验）");
                LegendRow(g, lx, ly + 68, Color.FromArgb(0, 160, 70), "离散量 / 模拟量 IO");
                LegendRow(g, lx, ly + 102, Color.FromArgb(240, 120, 0), "电源与执行机构");
                LegendRow(g, lx, ly + 136, Color.FromArgb(120, 120, 120), "以太网 / 数据存储");

                using (Font fn = new Font("Microsoft YaHei", 12f, FontStyle.Regular, GraphicsUnit.Pixel))
                using (Brush br = new SolidBrush(Color.FromArgb(40, 40, 90)))
                {
                    g.DrawString("说明：飞机总线经接口适配箱进入 PXI 机箱的 429/422/IO 板卡，" +
                        "下位机完成帧解析后通过 TCP 6001 送上位机；\r\n" +
                        "上位机按「APS系统运行命令表」组 422 帧下发，试验数据写入 TestData.mdb 与 TDMS 曲线文件。",
                        fn, br, 90, ly + 165);
                }
            }

            private static void LegendRow(Graphics g, int x, int y, Color c, string text)
            {
                using (Pen p = new Pen(c, 3f))
                    g.DrawLine(p, x, y + 8, x + 44, y + 8);
                using (Font f = new Font("Microsoft YaHei", 11f, FontStyle.Regular, GraphicsUnit.Pixel))
                using (Brush b = new SolidBrush(Color.FromArgb(30, 30, 70)))
                    g.DrawString(text, f, b, x + 54, y);
            }

            private static void DrawBox(Graphics g, int x, int y, int w, int h, string title, string[] lines)
            {
                Rectangle r = new Rectangle(x, y, w, h);
                using (GraphicsPath path = Round(r, 8))
                {
                    using (Brush fill = new SolidBrush(BoxFill))
                        g.FillPath(fill, path);
                    using (Pen pen = new Pen(Line, 2f))
                        g.DrawPath(pen, path);
                }
                using (Font ft = new Font("Microsoft YaHei", 12f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (Brush tb = new SolidBrush(Ink))
                {
                    SizeF sz = g.MeasureString(title, ft);
                    g.DrawString(title, ft, tb, x + (w - sz.Width) / 2f, y + 8);
                }
                using (Font f = new Font("Microsoft YaHei", 11f, FontStyle.Regular, GraphicsUnit.Pixel))
                using (Brush b = new SolidBrush(Color.FromArgb(40, 40, 80)))
                {
                    for (int i = 0; i < lines.Length; i++)
                    {
                        SizeF sz = g.MeasureString(lines[i], f);
                        g.DrawString(lines[i], f, b, x + (w - sz.Width) / 2f, y + 34 + i * 20);
                    }
                }
            }

            private static void DrawArrow(Graphics g, int x1, int y1, int x2, int y2, string label, bool both, int labelDy)
            {
                using (Pen p = new Pen(Line, 2f))
                {
                    g.DrawLine(p, x1, y1, x2, y2);
                    ArrowHead(g, p, x1, y1, x2, y2);
                    if (both) ArrowHead(g, p, x2, y2, x1, y1);
                }
                if (label == null || label.Length == 0) return;
                using (Font f = new Font("Microsoft YaHei", 11f, FontStyle.Regular, GraphicsUnit.Pixel))
                {
                    SizeF sz = g.MeasureString(label, f);
                    float lx = (x1 + x2) / 2f - sz.Width / 2f;
                    float ly = (y1 + y2) / 2f - sz.Height / 2f + labelDy;
                    using (Brush back = new SolidBrush(PageBg))
                        g.FillRectangle(back, lx - 3, ly, sz.Width + 6, sz.Height);
                    using (Brush b = new SolidBrush(Color.FromArgb(20, 20, 80)))
                        g.DrawString(label, f, b, lx, ly);
                }
            }

            private static void ArrowHead(Graphics g, Pen p, float fx, float fy, float tx, float ty)
            {
                float dx = tx - fx, dy = ty - fy;
                float len = (float)Math.Sqrt(dx * dx + dy * dy);
                if (len < 0.1f) return;
                dx /= len; dy /= len;
                float size = 9f;
                PointF a = new PointF(tx - dx * size - dy * size * 0.5f, ty - dy * size + dx * size * 0.5f);
                PointF b = new PointF(tx - dx * size + dy * size * 0.5f, ty - dy * size - dx * size * 0.5f);
                using (Brush br = new SolidBrush(p.Color))
                    g.FillPolygon(br, new PointF[] { new PointF(tx, ty), a, b });
            }

            private static GraphicsPath Round(Rectangle r, int rad)
            {
                GraphicsPath p = new GraphicsPath();
                p.AddArc(r.X, r.Y, rad * 2, rad * 2, 180, 90);
                p.AddArc(r.Right - rad * 2, r.Y, rad * 2, rad * 2, 270, 90);
                p.AddArc(r.Right - rad * 2, r.Bottom - rad * 2, rad * 2, rad * 2, 0, 90);
                p.AddArc(r.X, r.Bottom - rad * 2, rad * 2, rad * 2, 90, 90);
                p.CloseFigure();
                return p;
            }
        }
    }
}
