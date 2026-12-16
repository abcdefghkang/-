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

        private static readonly Color PageBg = Color.FromArgb(153, 153, 204);
        private static readonly Color ItemBg = Color.FromArgb(204, 204, 204);
        private static readonly Color ItemText = Color.FromArgb(0, 0, 90);

        public static int StartTab = 1;

        private long lastVersion = 0;
        private ChartCanvas canvas;
        private readonly Label[] legendVals = new Label[10];
        private readonly Panel[] legendOuter = new Panel[10];
        private readonly Panel[] legendInner = new Panel[10];
        private int selected = 0;
        private Label lblCurveVal, lblMaxVal, lblTimeVal;
        private Button ledTest;
        private TextBox logBox;
        private readonly List<string> logLines = new List<string>();
        private string statusSnapshot = "";
        private DateTime lastLogTime = DateTime.MinValue;

        public CurveFaithfulPanel()
        {
            this.BackColor = PageBg;
            this.Size = new Size(1935, 1230);
            Fp.ClearRegistries();
            Build();
        }

        private void Build()
        {
            // 原面板顶部中间的白色字符串框（参考图位置）
            Panel white = new Panel();
            white.Location = new Point(1240, 5);
            white.Size = new Size(190, 45);
            white.BackColor = Color.White;
            white.BorderStyle = BorderStyle.FixedSingle;
            this.Controls.Add(white);

            // 工具栏图标（返回上一级 / 截图 / 抓取特征点 / 锁定子面板 / 解锁子面板）
            string[] tips = { "返回上一级", "截图", "抓取特征点", "锁定子面板", "解锁子面板" };
            string[] glyph = { "←", "▣", "✛", "▤", "▥" };
            ToolTip tip = new ToolTip();
            for (int i = 0; i < tips.Length; i++)
            {
                Button b = new Button();
                b.Text = glyph[i];
                b.Font = new Font("宋体", 9f);
                b.Location = new Point(36 + i * 22, 84);
                b.Size = new Size(20, 20);
                b.FlatStyle = FlatStyle.Flat;
                b.FlatAppearance.BorderColor = Color.FromArgb(90, 90, 150);
                b.BackColor = Color.FromArgb(224, 224, 240);
                b.TabStop = false;
                b.Tag = tips[i];
                tip.SetToolTip(b, tips[i]);
                if (tips[i] == "返回上一级")
                    b.Click += delegate
                    {
                        FaithfulMainForm f = this.FindForm() as FaithfulMainForm;
                        if (f != null) f.ShowPanel("riu");
                    };
                this.Controls.Add(b);
            }

            Fp.Title(this, "产品控制器总线重要参数", 15f, 60, Color.FromArgb(12, 18, 70));

            TabControl tabs = new TabControl();
            tabs.Location = new Point(0, 104);
            tabs.Size = new Size(1930, 1108);
            tabs.Font = Ui.FS;
            Fp.StyleTabs(tabs, 152, 24);
            this.Controls.Add(tabs);

            TabPage p0 = new TabPage(Spec.CurveTabs[0]);
            p0.BackColor = PageBg;
            p0.Padding = new Padding(0);
            tabs.TabPages.Add(p0);
            p0.Controls.Add(new SchematicCanvas());

            TabPage p1 = new TabPage(Spec.CurveTabs[1]);
            p1.BackColor = PageBg;
            p1.Padding = new Padding(0);
            tabs.TabPages.Add(p1);

            canvas = new ChartCanvas();
            canvas.Owner = this;
            canvas.Location = new Point(0, 1);
            canvas.Size = new Size(1537, 921);
            p1.Controls.Add(canvas);

            BuildLegend(p1);
            BuildLog(p1);
            BuildBottom(p1);
            SelectSeries(0);

            tabs.SelectedIndex = (StartTab == 0) ? 0 : 1;
        }

        // ---------------- 曲线图例（10 个分组框：复选框 + 名称 + 色块 + 数值） ----------------
        private void BuildLegend(Control host)
        {
            host.Controls.Add(Ui.Label("曲线图例", 1551, 0, 200, 20));
            for (int i = 0; i < 10; i++)
            {
                int c = i % 2, r = i / 2;
                host.Controls.Add(MakeLegendItem(i, 1557 + c * 174, 22 + r * 73));
            }
        }

        private Panel MakeLegendItem(int i, int x, int y)
        {
            Panel outer = new Panel();
            outer.Location = new Point(x, y);
            outer.Size = new Size(166, 66);
            outer.BackColor = Color.FromArgb(153, 153, 204);   // 露出的 2px 为分组框边框
            outer.Tag = i;

            Panel inner = new Panel();
            inner.Location = new Point(2, 2);
            inner.Size = new Size(162, 62);
            inner.BackColor = ItemBg;
            inner.Tag = i;
            inner.Click += delegate { selected = i; UpdateBottom(); };
            outer.Controls.Add(inner);

            CheckBox ck = new CheckBox();
            ck.Location = new Point(4, 2);
            ck.Size = new Size(16, 18);
            ck.Tag = i;
            ck.Checked = true;
            ck.CheckedChanged += delegate(object s, EventArgs e)
            {
                CheckBox c = (CheckBox)s;
                int k = (int)c.Tag;
                canvas.SetVisible(k, c.Checked);
                selected = k;
                UpdateBottom();
            };
            inner.Controls.Add(ck);

            Label name = new Label();
            name.Text = SeriesNames[i];
            name.Font = new Font("宋体", 9.5f);
            name.ForeColor = ItemText;
            name.BackColor = Color.Transparent;
            name.Location = new Point(22, 1);
            name.Size = new Size(138, 20);
            name.UseCompatibleTextRendering = true;
            name.Tag = i;
            name.Click += delegate { SelectSeries(i); };
            inner.Controls.Add(name);

            Panel sw = new Panel();
            sw.Location = new Point(4, 30);
            sw.Size = new Size(20, 24);
            sw.BackColor = SeriesColors[i];
            sw.BorderStyle = BorderStyle.FixedSingle;
            inner.Controls.Add(sw);

            Label v = new Label();
            v.Text = "0.0";
            v.Location = new Point(26, 29);
            v.Size = new Size(132, 26);
            v.BackColor = Color.White;
            v.BorderStyle = BorderStyle.FixedSingle;
            v.TextAlign = ContentAlignment.MiddleRight;
            v.Padding = new Padding(0, 0, 4, 0);
            v.Font = new Font("宋体", 10f);
            v.UseCompatibleTextRendering = true;
            inner.Controls.Add(v);
            legendVals[i] = v;
            legendOuter[i] = outer;
            legendInner[i] = inner;
            return outer;
        }

        // ---------------- 总线状态字日志 ----------------
        private void BuildLog(Control host)
        {
            host.Controls.Add(Ui.Label("总线状态字日志", 1551, 392, 200, 20));
            logBox = new TextBox();
            logBox.Location = new Point(1549, 414);
            logBox.Size = new Size(343, 552);
            logBox.Multiline = true;
            logBox.ScrollBars = ScrollBars.Vertical;
            logBox.ReadOnly = true;
            logBox.BackColor = Color.White;
            logBox.Font = new Font("宋体", 9f);
            host.Controls.Add(logBox);
        }

        // ---------------- 底部：试验状态 + 选中曲线最大值信息 ----------------
        private void BuildBottom(Control host)
        {
            ledTest = new Button();
            ledTest.Location = new Point(14, 938);
            ledTest.Size = new Size(24, 24);
            ledTest.Text = "";
            ledTest.FlatStyle = FlatStyle.Flat;
            ledTest.FlatAppearance.BorderColor = Color.FromArgb(90, 90, 90);
            ledTest.BackColor = Ui.FpLedOff;
            ledTest.TabStop = false;
            host.Controls.Add(ledTest);
            host.Controls.Add(Ui.Label("试验状态", 44, 941, 80, 20));

            host.Controls.Add(Ui.Label("图中曲线", 150, 941, 64, 20));
            lblCurveVal = ValueBox(host, 218, 938, 130);
            host.Controls.Add(Ui.Label("最大值", 372, 941, 56, 20));
            lblMaxVal = ValueBox(host, 432, 938, 150);
            host.Controls.Add(Ui.Label("在时刻", 600, 941, 56, 20));
            lblTimeVal = ValueBox(host, 660, 938, 200);
        }

        private static Label ValueBox(Control host, int x, int y, int w)
        {
            Label l = new Label();
            l.Location = new Point(x, y);
            l.Size = new Size(w, 26);
            l.BackColor = Color.White;
            l.BorderStyle = BorderStyle.FixedSingle;
            l.TextAlign = ContentAlignment.MiddleLeft;
            l.Padding = new Padding(4, 0, 0, 0);
            l.Font = new Font("宋体", 10f);
            l.UseCompatibleTextRendering = true;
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
            bool on;
            ledTest.BackColor = (VarBus.TryGetBool("试验状态", out on) && on) ? Ui.FpLedOn : Ui.FpLedOff;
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
                legendOuter[k].BackColor = on ? Color.FromArgb(40, 60, 140) : PageBg;
                legendInner[k].BackColor = on ? Color.FromArgb(255, 255, 214) : ItemBg;
            }
            UpdateBottom();
        }

        private void UpdateBottom()
        {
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

        private void UpdateLog()
        {
            string[] keys = { "APSC状态字", "APSC故障字", "APSC飞机状态字", "APSC通讯故障字",
                              "RIU4B_状态字", "RIU4C_状态字" };
            string snap = "";
            for (int i = 0; i < keys.Length; i++)
            {
                object v = VarBus.Get(keys[i]);
                if (v == null) continue;
                snap += keys[i] + "=" + Convert.ToString(v) + "  ";
            }
            if (snap == statusSnapshot) return;
            statusSnapshot = snap;
            if (snap.Length == 0) return;
            if ((DateTime.Now - lastLogTime).TotalSeconds < 1) return;
            lastLogTime = DateTime.Now;
            logLines.Add("[" + DateTime.Now.ToString("HH:mm:ss") + "] " + snap);
            while (logLines.Count > 200) logLines.RemoveAt(0);
            logBox.Text = string.Join("\r\n", logLines.ToArray());
            logBox.SelectionStart = logBox.Text.Length;
            logBox.ScrollToCaret();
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
                this.BackColor = Color.Black;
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

            // 图上点选：取点击处纵向距离最近、且误差在 24px 内的可见曲线
            protected override void OnMouseClick(MouseEventArgs e)
            {
                base.OnMouseClick(e);
                if (Owner == null) return;
                int left = 62, right = this.Width - 8, top = 8, bottom = this.Height - 48;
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
                g.Clear(Color.Black);
                int W = this.Width, H = this.Height;
                int left = 62, right = W - 8, top = 8, bottom = H - 48;
                if (right <= left || bottom <= top) return;

                using (Pen grid = new Pen(Color.FromArgb(58, 58, 58)))
                {
                    for (int i = 0; i <= 15; i++)
                    {
                        int x = left + (right - left) * i / 15;
                        g.DrawLine(grid, x, top, x, bottom);
                    }
                    for (int i = 0; i <= 22; i++)
                    {
                        int y = bottom - (bottom - top) * i / 22;
                        g.DrawLine(grid, left, y, right, y);
                    }
                }
                using (Pen ax = new Pen(Color.FromArgb(170, 170, 170)))
                    g.DrawRectangle(ax, left, top, right - left, bottom - top);

                using (Font f = new Font("宋体", 8.5f))
                using (Brush br = new SolidBrush(Color.White))
                {
                    // 纵轴 0.0 ~ 110.0，每 5 一格
                    for (int i = 0; i <= 22; i++)
                    {
                        int y = bottom - (bottom - top) * i / 22;
                        g.DrawString((i * 5).ToString("0.0"), f, br, 2, y - 8);
                    }
                    // 纵轴标题（竖排）
                    Matrix save = g.Transform;
                    g.TranslateTransform(12, (top + bottom) / 2f);
                    g.RotateTransform(-90);
                    SizeF sz = g.MeasureString("百分比(%)", f);
                    g.DrawString("百分比(%)", f, br, -sz.Width / 2f, -sz.Height / 2f);
                    g.Transform = save;

                    // 横轴：00h 一行、mm m ss s 一行
                    for (int i = 0; i <= 15; i++)
                    {
                        int x = left + (right - left) * i / 15;
                        int mm = i * 3, ss = 0;
                        string s1 = "00h", s2 = mm.ToString("00") + "m" + ss.ToString("00") + "s";
                        SizeF w1 = g.MeasureString(s1, f), w2 = g.MeasureString(s2, f);
                        float lx1 = x - w1.Width / 2f, lx2 = x - w2.Width / 2f;
                        if (lx2 + w2.Width > W - 2)
                        {
                            lx1 = W - 2 - w1.Width;
                            lx2 = W - 2 - w2.Width;
                        }
                        if (lx1 < 0) lx1 = 0;
                        if (lx2 < 0) lx2 = 0;
                        g.DrawString(s1, f, br, lx1, bottom + 4);
                        g.DrawString(s2, f, br, lx2, bottom + 20);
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
            private static readonly Color Line = Color.FromArgb(56, 84, 150);
            private static readonly Color BoxFill = Color.FromArgb(246, 246, 252);
            private static readonly Color Ink = Color.FromArgb(18, 24, 72);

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

                using (Font ft = new Font("宋体", 17f, FontStyle.Bold))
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

                // 图例
                int lx = 90, ly = 640;
                LegendRow(g, lx, ly, Color.FromArgb(220, 30, 30), "429 总线（4 收 / 8 发，标号 91 项）");
                LegendRow(g, lx, ly + 34, Color.FromArgb(40, 120, 230), "422 报文（AA55 帧头 + 双字节校验）");
                LegendRow(g, lx, ly + 68, Color.FromArgb(0, 160, 70), "离散量 / 模拟量 IO");
                LegendRow(g, lx, ly + 102, Color.FromArgb(240, 120, 0), "电源与执行机构");
                LegendRow(g, lx, ly + 136, Color.FromArgb(120, 120, 120), "以太网 / 数据存储");

                using (Font fn = new Font("宋体", 10f))
                using (Brush br = new SolidBrush(Color.FromArgb(40, 40, 90)))
                {
                    g.DrawString("说明：飞机总线经接口适配箱进入 PXI 机箱的 429/422/IO 板卡，" +
                        "下位机完成帧解析后通过 TCP 6001 送上位机；\r\n" +
                        "上位机按「APS系统运行命令表」组 422 帧下发，试验数据写入 TestData.mdb 与 TDMS 曲线文件。",
                        fn, br, 90, ly + 190);
                }
            }

            private static void LegendRow(Graphics g, int x, int y, Color c, string text)
            {
                using (Pen p = new Pen(c, 3f))
                    g.DrawLine(p, x, y + 8, x + 44, y + 8);
                using (Font f = new Font("宋体", 10.5f))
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
                using (Font ft = new Font("宋体", 11f, FontStyle.Bold))
                using (Brush tb = new SolidBrush(Ink))
                {
                    SizeF sz = g.MeasureString(title, ft);
                    g.DrawString(title, ft, tb, x + (w - sz.Width) / 2f, y + 8);
                }
                using (Font f = new Font("宋体", 9.5f))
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
                using (Font f = new Font("宋体", 9.5f))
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
