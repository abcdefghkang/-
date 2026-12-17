using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace ProductCtrl
{
    // ============================================================
    // 系统校准（AI / DI / AO / DO 四页）
    // 几何：Spec.Calib*（来自 系统校准(APSC).vi 的 FPHb）
    // 流程：选信号 → 采集值/标定值 → 输入实际值 → 加入拟合表
    //       → 线性拟合（最小二乘）→ 保存系数
    // ============================================================
    public class CalibFaithfulPanel : Panel
    {
        private sealed class CalPage
        {
            public string Kind;
            public ComboBox NameCb, IdCb;
            public Label RangeBox, BoardBox, BrkBox, ConnBox;
            public Label AcqBox, CalBox;
            public TextBox ActualEdit, K1Edit, B1Edit;
            public Label K0Box, B0Box;
            public DataGridView Grid;
            public Panel Plot;
            public SignalDef Sig;
            public double K0 = 1, B0 = 0, K1 = 1, B1 = 0;
            public double MaxDev;   // 拟合后最大偏差（校验用）
            public bool Fitted;
            public bool Syncing;
            public readonly List<double> X = new List<double>();
            public readonly List<double> Y = new List<double>();
            public readonly List<Button> Leds = new List<Button>();
            public readonly List<SignalDef> LedSigs = new List<SignalDef>();
            public readonly List<Label> StateLabels = new List<Label>();
            public List<SignalDef> Items { get { return IoConfig.Of(Kind); } }
        }

        private readonly Dictionary<string, CalPage> pages = new Dictionary<string, CalPage>();
        private Label srcLabel;
        private Panel pageHost;
        private readonly Panel[] pagePanels = new Panel[4];
        private readonly List<Button> selBtns = new List<Button>();
        private int curTab;
        // 原框图：点一次「添加」每隔 500ms 采一组，共 3 组
        private readonly Timer addTimer = new Timer();
        private CalPage addPage;
        private int addRemain;
        private double addTarget;
        public static int StartTab = 0;   // 界面核对用：0=AI 1=DI 2=AO 3=DO

        public CalibFaithfulPanel()
        {
            this.BackColor = Ui.FpBg;
            Fp.ClearRegistries();
            this.Size = new Size(978, 612);
            CalibStore.Load();
            addTimer.Interval = 500;
            addTimer.Tick += delegate { AddTick(); };
            this.Disposed += delegate { addTimer.Dispose(); };
            Build();
        }

        private void Build()
        {
            Fp.Render(this, 106, 0, Spec.CalibRoot);

            // 原前面板大标题（「系 统 校 准」居中）
            Label title = new Label();
            title.Text = "系  统  校  准";
            title.Font = new Font("Microsoft YaHei", 22f, FontStyle.Bold, GraphicsUnit.Pixel);
            title.ForeColor = Ui.Nav;
            title.BackColor = Ui.FpBg;
            title.TextAlign = ContentAlignment.MiddleCenter;
            title.Location = new Point(0, 4);
            title.Size = new Size(978, 34);
            title.UseCompatibleTextRendering = false;
            this.Controls.Add(title);

            // 原面板：左侧一列「信号量选择」按钮（AI/DI/AO/DO），右侧是内容区
            Panel host = new Panel();
            host.Location = new Point(128, 44);
            host.Size = new Size(835, 506);
            host.BackColor = Ui.Face;
            host.BorderStyle = BorderStyle.FixedSingle;
            this.Controls.Add(host);

            pageHost = host;
            pagePanels[0] = NewPage(); pages["AI"] = BuildAnalog(pagePanels[0], "AI");
            pagePanels[1] = NewPage(); pages["DI"] = BuildSwitch(pagePanels[1], "DI");
            pagePanels[2] = NewPage(); pages["AO"] = BuildAnalog(pagePanels[2], "AO");
            pagePanels[3] = NewPage(); pages["DO"] = BuildSwitch(pagePanels[3], "DO");

            int[] ys = { 84, 198, 330, 444 };
            for (int i = 0; i < Spec.CalibSel.Length; i++)
            {
                Button b = new Button();
                b.Text = Spec.CalibSel[i];
                b.Font = Ui.FS;
                b.FlatStyle = FlatStyle.Flat;
                b.FlatAppearance.BorderSize = 1;
                b.FlatAppearance.BorderColor = Ui.Sh;
                b.BackColor = Color.FromArgb(233, 233, 233);
                b.ForeColor = Ui.Text;
                b.Location = new Point(14, ys[i]);
                b.Size = new Size(104, 64);
                b.Tag = i;
                b.Cursor = Cursors.Hand;
                b.Click += delegate(object s, EventArgs e) { ShowPage((Button)s); };
                this.Controls.Add(b);
                selBtns.Add(b);
            }
            ShowTab(StartTab);

            StyleBottom();
            App.Log("系统校准：采集值来源 " + PxiLink.StatusText() + "，可校准信号 " + IoConfig.Total + " 路");
        }

        private Panel NewPage()
        {
            Panel pg = new Panel();
            pg.Dock = DockStyle.Fill;
            pg.BackColor = Ui.Face;
            pg.Visible = false;
            pageHost.Controls.Add(pg);
            return pg;
        }

        private void ShowTab(int idx)
        {
            if (selBtns.Count == 0) return;
            if (idx < 0 || idx >= selBtns.Count) idx = 0;
            ShowPage(selBtns[idx]);
        }

        private void ShowPage(Button b)
        {
            int idx = (int)b.Tag;
            for (int i = 0; i < pagePanels.Length; i++)
                if (pagePanels[i] != null) pagePanels[i].Visible = (i == idx);
            if (pagePanels[idx] != null) pagePanels[idx].BringToFront();
            for (int i = 0; i < selBtns.Count; i++)
            {
                bool on = (i == idx);
                selBtns[i].BackColor = on ? Color.FromArgb(205, 222, 240) : Color.FromArgb(233, 233, 233);
                selBtns[i].FlatAppearance.BorderColor = on ? Ui.Nav : Ui.Sh;
            }
            curTab = idx;
        }

        // ---------------- AI / AO 页 ----------------
        private CalPage BuildAnalog(Panel pg, string kind)
        {
            CalPage c = new CalPage();
            c.Kind = kind;
            bool ai = kind == "AI";

            // 原图的分组框线来自面板背景图片，这里补画（内容区 833×504）
            Cluster(pg, "系统标定", 2, 66, 352, 215);
            Cluster(pg, "校准系数", 2, 289, 352, 211);
            Cluster(pg, "拟合曲线", 364, 85, 464, 415);

            Fp.Render(pg, ai ? Spec.CalibAI : Spec.CalibAO);
            Ensure(pg, ai ? Spec.CalibAI : Spec.CalibAO, 0, 0);
            BuildInfo(pg, kind, c);

            c.AcqBox = StyleDigital(pg, ai ? "采集值" : "输出值[校准前]", "0.000");
            c.CalBox = StyleDigital(pg, ai ? "标定值" : "输出值[校准后]", "0.000");
            c.K0Box = StyleDigital(pg, "原系数K", "1.000000");
            c.B0Box = StyleDigital(pg, "原系数B", "0.000000");
            if (!ai)
            {
                // 原 VI 两个数字框的标签都只写「输出值」，靠右侧按钮区分校准前/后
                SetCaption(c.AcqBox, "输出值");
                SetCaption(c.CalBox, "输出值");
            }
            c.ActualEdit = AddEditor(StyleDigital(pg, "实际值", ""), "0.000");
            c.K1Edit = AddEditor(StyleDigital(pg, "新系数K", ""), "");
            c.B1Edit = AddEditor(StyleDigital(pg, "新系数B", ""), "");

            // BuildInfo 建下拉框时已自动选中第 1 个信号，那时 K0/B0 数字框还没创建，
            // 这里重刷一次，把数据库/CSV 里读到的原系数真正显示到界面上
            if (c.NameCb != null && c.NameCb.SelectedIndex >= 0)
                SelectSignal(c, c.NameCb.SelectedIndex);

            c.Grid = FindCtl<DataGridView>(pg, kind + "线性拟合表");
            if (c.Grid != null)
            {
                // 表从 184 加宽到 240 后，两列按可用宽度均分，采集值/实际值不再挤在一侧
                c.Grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
                c.Grid.Rows.Clear();
                c.Grid.AllowUserToAddRows = false;
                c.Grid.Columns[0].HeaderText = ai ? "采集值" : "输出值";
                c.Grid.Columns[1].HeaderText = "实际值";
                // 原工程 Frame [5]「线性拟合表」Mouse Down：双击删掉该行；只剩 1 行时不删
                DataGridView g = c.Grid;
                g.CellDoubleClick += delegate(object s, DataGridViewCellEventArgs e)
                {
                    if (e.RowIndex < 0 || g.Rows.Count <= 1) return;
                    g.Rows.RemoveAt(e.RowIndex);
                    if (e.RowIndex < c.X.Count) { c.X.RemoveAt(e.RowIndex); c.Y.RemoveAt(e.RowIndex); }
                    if (c.Plot != null) c.Plot.Invalidate();
                    App.Log(c.Kind + " 删除拟合表第 " + (e.RowIndex + 1) + " 行，剩 " + g.Rows.Count + " 组");
                };
            }

            c.Plot = FindCtl<Panel>(pg, kind + "线性拟合曲线");
            if (c.Plot != null)
            {
                Panel plot = c.Plot;
                plot.Paint += delegate(object s, PaintEventArgs e) { DrawPlot(c, e.Graphics, plot.Width, plot.Height); };
            }

            Button del = FindBtn(pg, kind + "删除系数&表格");
            AsButton(del, "清 除");
            if (del != null) del.Click += delegate { DeleteAll(c); };

            Button save = FindBtn(pg, kind + "保存系数");
            AsButton(save, "保存系数");
            if (save != null) save.Click += delegate { SaveCoef(c); };

            Button fit = FindBtn(pg, kind + "线性拟合");
            AsButton(fit, "线性拟合");
            if (fit != null) fit.Click += delegate { DoFit(c); };

            Button add = FindBtn(pg, kind + (ai ? "添加采集与实际值" : "添加输出与实际值"));
            AsButton(add, "添 加");
            if (add != null) add.Click += delegate { StartAdd(c); };

            if (!ai)
            {
                Button pre = FindBtn(pg, "AO输出值[校准前]");
                AsButton(pre, "校准前输出");
                if (pre != null) pre.Click += delegate { ApplyAo(c, false); };

                Button post = FindBtn(pg, "AO输出值[校准后]");
                AsButton(post, "校准后输出");
                if (post != null) post.Click += delegate { ApplyAo(c, true); };
            }

            if (c.NameCb != null && c.NameCb.Items.Count > 0) c.NameCb.SelectedIndex = 0;

            if (!ai && c.Items.Count == 0)
            {
                // 原工程没有 AO 通道：给出明确空态，而不是留一张看似坏掉的空页
                Label note = new Label();
                note.Text = "本工程未配置 AO 通道\r\nAO 校准页暂无可校准信号";
                note.Font = Ui.F;
                note.ForeColor = Color.FromArgb(130, 40, 40);
                note.BackColor = Ui.Face;
                note.TextAlign = ContentAlignment.MiddleCenter;
                note.Location = new Point(376, 236);
                note.Size = new Size(436, 60);
                // 没有 AO 通道时，把空表格/空曲线收起来，改成居中的空态说明
                if (c.Grid != null) c.Grid.Visible = false;
                if (c.Plot != null) c.Plot.Visible = false;
                note.UseCompatibleTextRendering = false;
                pg.Controls.Add(note);

                Control[] acts = { del, save, fit, add };
                for (int i = 0; i < acts.Length; i++)
                    if (acts[i] != null) acts[i].Enabled = false;
            }
            Unify(c.AcqBox, 150, 28, 76);
            Unify(c.CalBox, 150, 28, 76);
            Unify(c.ActualEdit, 150, 28, 76);
            Unify(c.K0Box, 150, 28, 76);
            Unify(c.B0Box, 150, 28, 76);
            Unify(c.K1Edit, 150, 28, 76);
            Unify(c.B1Edit, 150, 28, 76);
            Front(pg);
            return c;
        }

        // ---------------- DI / DO 页 ----------------
        private CalPage BuildSwitch(Panel pg, string kind)
        {
            CalPage c = new CalPage();
            c.Kind = kind;
            Fp.Render(pg, kind == "DI" ? Spec.CalibDI : Spec.CalibDO);
            Ensure(pg, kind == "DI" ? Spec.CalibDI : Spec.CalibDO, 0, 0);
            BuildInfo(pg, kind, c);

            Button big = FindBtn(pg, kind + "值");
            // 原面板这里是一个 208×208 的大指示灯；本工程 DI 96 路、DO 32 路，
            // 直接复用会挤成一列看不清，改成同位置的单列状态表（灯 + 完整名称 + 0/1）
            // 铺满内容区，不再留出两侧大片空白
            Rectangle r = new Rectangle(14, 96, 810, 392);
            if (big != null) big.Visible = false;

            Label cap = Ui.Label(kind + " 信号状态", r.Left, r.Top - 26, r.Width, 24);
            cap.Font = Ui.F;
            pg.Controls.Add(cap);

            Panel host = new Panel();
            host.Location = new Point(r.Left, r.Top);
            host.Size = new Size(r.Width, r.Height);
            host.BackColor = Color.White;
            host.BorderStyle = BorderStyle.FixedSingle;
            host.AutoScroll = true;
            pg.Controls.Add(host);

            // 表头（原 LabVIEW 数组控件：左边序号列，右边元素）
            int idxW = 56;
            Panel head = new Panel();
            head.Location = new Point(0, 0);
            head.Size = new Size(r.Width - 20, 27);
            head.BackColor = Color.FromArgb(226, 230, 236);
            Label hi0 = Ui.Label("序号", 2, 2, idxW - 10, 24);
            hi0.Font = Ui.FS;
            hi0.TextAlign = ContentAlignment.MiddleRight;
            head.Controls.Add(hi0);
            Label hi1 = Ui.Label("状态", idxW + 10, 2, 44, 24);
            hi1.Font = Ui.FS;
            head.Controls.Add(hi1);
            Label hi2 = Ui.Label("信号名称", idxW + 60, 2, r.Width - idxW - 160, 24);
            hi2.Font = Ui.FS;
            head.Controls.Add(hi2);
            Label hi3 = Ui.Label("值", r.Width - 80, 2, 36, 24);
            hi3.Font = Ui.FS;
            hi3.TextAlign = ContentAlignment.MiddleRight;
            head.Controls.Add(hi3);
            host.Controls.Add(head);

            List<SignalDef> items = c.Items;
            int rowH = 27;
            for (int i = 0; i < items.Count; i++)
            {
                SignalDef sd = items[i];
                Panel row = new Panel();
                row.Location = new Point(0, 27 + i * rowH);
                row.Size = new Size(r.Width - 20, rowH);
                row.BackColor = (i % 2 == 0) ? Color.White : Color.FromArgb(246, 248, 251);
                host.Controls.Add(row);

                // 序号列（数组索引）
                Label idx = Ui.Label(i.ToString(), 2, 1, idxW - 10, rowH - 2);
                idx.Font = Ui.FS;
                idx.ForeColor = Color.FromArgb(120, 120, 120);
                idx.TextAlign = ContentAlignment.MiddleRight;
                row.Controls.Add(idx);

                Button led = Ui.Led("", idxW + 12, 6, 15, 15);
                led.BackColor = Ui.FpLedOff;
                led.Tag = null;
                led.Cursor = Cursors.Hand;
                led.Click += delegate { Toggle(sd, kind); };
                row.Controls.Add(led);

                Label l = Ui.Label(sd.Name, idxW + 36, 1, r.Width - idxW - 136, rowH - 2);
                l.Font = Ui.FS;
                l.Cursor = Cursors.Hand;
                l.Click += delegate { Toggle(sd, kind); };
                row.Controls.Add(l);

                Label st = Ui.Label("0", r.Width - 82, 1, 36, rowH - 2);
                st.Font = Ui.FS;
                st.TextAlign = ContentAlignment.MiddleRight;
                row.Controls.Add(st);

                c.Leds.Add(led);
                c.LedSigs.Add(sd);
                c.StateLabels.Add(st);
            }
            Front(pg);
            return c;
        }

        // 离散量人工置位（原工程 DO/DI 值按钮）
        private static void Toggle(SignalDef sd, string kind)
        {
            bool cur;
            if (!VarBus.TryGetBool(sd.Name, out cur)) cur = false;
            VarBus.Set(sd.Name, !cur, "bool", "人工置位");
            App.Log(kind + " " + sd.Name + " 人工置为 " + (!cur ? "1" : "0"));
        }

        // 统一数值/字符串输入框尺寸（原来是 140×26 与 150×30 混用，看着不齐）
        private static void Unify(Control v, int w, int h, int capW)
        {
            if (v == null || v.Parent == null) return;
            Panel box = v.Parent as Panel;
            if (box != null) box.Size = new Size(w, h);
            foreach (Control ch in v.Parent.Controls)
            {
                Label l = ch as Label;
                if (l != null)
                {
                    if (l.Tag != null) { l.Location = new Point(capW + 2, 0); l.Size = new Size(w - capW - 2, h); }
                    else { l.Location = new Point(0, 0); l.Size = new Size(capW, h); }
                }
                else if (ch is TextBox)
                {
                    ch.Location = new Point(capW + 2, 0);
                    ch.Size = new Size(w - capW - 2, h);
                }
            }
        }

        // 把页面上的控件按添加顺序重新置前，保证不会被任何底色面板遮住
        private static void Front(Control pg)
        {
            Control[] kids = new Control[pg.Controls.Count];
            pg.Controls.CopyTo(kids, 0);
            for (int i = 0; i < kids.Length; i++) kids[i].BringToFront();
        }

        // ---------------- 顶部信号信息簇 ----------------
        private void BuildInfo(Control pg, string kind, CalPage c)
        {
            Panel inner = Fp.GetX(kind + "信号信息");
            if (inner == null) return;
            Panel outer = inner.Parent as Panel;
            if (outer != null)
            {
                // 原 VI 该簇标题不可见：去掉标题，内容区撑满整个簇
                for (int i = outer.Controls.Count - 1; i >= 0; i--)
                {
                    Label l = outer.Controls[i] as Label;
                    if (l != null && l.Text == kind + "信号信息") outer.Controls.RemoveAt(i);
                }
                // 高度压到 50：原来 60 会盖住下面「系统标定/拟合曲线」分组标题的上半截
                // 宽度按新的窄版面收口（原来 1036 是给 1188 宽面板用的）
                outer.Size = new Size(800, 50);
                inner.Location = new Point(0, 0);
                inner.Size = new Size(outer.Width, outer.Height);
            }
            inner.Controls.Clear();

            // 「断点板号」4 字需宽 74，原 65 会截掉末字；从最宽的「信号名称」列借 11px，总宽不变
            int[] w = { 224, 145, 130, 105, 76, 110 };
            string[] cap = { "信号名称", "信号ID", "参数范围", "板卡通道", "断点板号", "设备连接器" };
            int x = 2;
            for (int i = 0; i < cap.Length; i++)
            {
                Label t = Ui.Label(cap[i], x, 1, w[i], 20);
                t.Font = Ui.F;
                inner.Controls.Add(t);
                x += w[i] + 2;
            }

            c.NameCb = Ui.Combo(null, 2, 23, w[0], 22);
            c.NameCb.Font = Ui.F;
            c.NameCb.DropDownWidth = 420;
            inner.Controls.Add(c.NameCb);

            c.IdCb = Ui.Combo(null, 4 + w[0], 23, w[1] - 2, 22);
            c.IdCb.Font = Ui.F;
            inner.Controls.Add(c.IdCb);

            c.RangeBox = Field(inner, 6 + w[0] + w[1], 23, w[2] - 4);
            c.BoardBox = Field(inner, 8 + w[0] + w[1] + w[2], 23, w[3] - 4);
            c.BrkBox = Field(inner, 10 + w[0] + w[1] + w[2] + w[3], 23, w[4] - 4);
            c.ConnBox = Field(inner, 12 + w[0] + w[1] + w[2] + w[3] + w[4], 23, w[5]);

            List<SignalDef> items = c.Items;
            for (int i = 0; i < items.Count; i++)
            {
                c.NameCb.Items.Add(items[i].Name);
                c.IdCb.Items.Add(items[i].SignalId);
            }
            c.NameCb.SelectedIndexChanged += delegate
            {
                if (c.Syncing) return;
                c.Syncing = true;
                int i = c.NameCb.SelectedIndex;
                if (i >= 0 && i < c.IdCb.Items.Count) c.IdCb.SelectedIndex = i;
                c.Syncing = false;
                SelectSignal(c, i);
            };
            c.IdCb.SelectedIndexChanged += delegate
            {
                if (c.Syncing) return;
                c.Syncing = true;
                int i = c.IdCb.SelectedIndex;
                if (i >= 0 && i < c.NameCb.Items.Count) c.NameCb.SelectedIndex = i;
                c.Syncing = false;
                SelectSignal(c, i);
            };

            if (items.Count > 0) c.NameCb.SelectedIndex = 0;
        }

        private void SelectSignal(CalPage c, int idx)
        {
            List<SignalDef> list = c.Items;
            if (idx < 0 || idx >= list.Count) return;
            c.Sig = list[idx];
            SignalDef s = c.Sig;

            if (c.RangeBox != null)
            {
                // 离散量的「量程」就是电平类型（28VGNDK / 28VK），显示 0~1 没有意义
                if (c.Kind == "DI" || c.Kind == "DO")
                    c.RangeBox.Text = (s.Unit == "" || s.Unit == "/") ? "离散量" : s.Unit;
                else
                    c.RangeBox.Text = Fmt(s.SensorMin) + " ~ " + Fmt(s.SensorMax) +
                        ((s.Unit == "" || s.Unit == "/") ? "" : " " + s.Unit);
            }
            if (c.BoardBox != null) c.BoardBox.Text = s.Board + " / " + s.Channel;
            if (c.BrkBox != null) c.BrkBox.Text = s.Board;
            if (c.ConnBox != null) c.ConnBox.Text = s.Channel;

            c.K0 = s.CalK == 0 ? 1 : s.CalK;
            c.B0 = s.CalB;
            if (c.K0Box != null) c.K0Box.Text = c.K0.ToString("0.000000");
            if (c.B0Box != null) c.B0Box.Text = c.B0.ToString("0.000000");
            if (c.K1Edit != null) c.K1Edit.Text = "";
            if (c.B1Edit != null) c.B1Edit.Text = "";

            ClearPoints(c);
            App.Log("校准信号：" + c.Kind + " " + s.SignalId + " " + s.Name);
        }

        // ---------------- 拟合操作 ----------------
        // 原框图「1.点击一次按钮，每隔500ms添加3组值」：点一次连着采 3 组，
        // 实际值取输入框里的标称值，采集值取该通道当时的实时采样
        private void StartAdd(CalPage c)
        {
            // 原工程 Frame [4]：信号ID=0 → 「请选择要校准的信号！」
            if (c.Sig == null) { MessageBox.Show("请选择要校准的信号！", "系统校准"); return; }
            if (!CheckBoard(c)) return;
            double y;
            if (c.ActualEdit == null || !double.TryParse(c.ActualEdit.Text.Trim(), out y))
            {
                MessageBox.Show("实际值无效，请输入有效的数字！", "系统校准");
                return;
            }
            addPage = c;
            addTarget = y;
            addRemain = 3;
            addTimer.Stop();
            AddTick();            // 立刻采第 1 组
            if (addRemain > 0) addTimer.Start();
            App.Log(c.Kind + " " + c.Sig.Name + " 开始采集实际值 " + y.ToString("0.000") + "：每 500ms 一组，共 3 组");
        }

        private void AddTick()
        {
            CalPage c = addPage;
            if (c == null) { addTimer.Stop(); return; }
            double x = 0;
            if (c.AcqBox != null) double.TryParse(c.AcqBox.Text.Trim(), out x);
            c.X.Add(x);
            c.Y.Add(addTarget);
            if (c.Grid != null) c.Grid.Rows.Add(x.ToString("0.000"), addTarget.ToString("0.000"));
            if (c.Plot != null) c.Plot.Invalidate();
            addRemain--;
            App.Log(c.Kind + " " + c.Sig.Name + " 采第 " + (3 - addRemain) + " 组：" +
                x.ToString("0.000") + " / " + addTarget.ToString("0.000"));
            if (addRemain > 0) return;
            addTimer.Stop();
            addPage = null;
            App.Log(c.Kind + " 本次 3 组采集完成，表内共 " + c.X.Count + " 组");
        }

        private void DoFit(CalPage c)
        {
            // 原工程 Frame [8] "AI线性拟合" Value Change 的判定顺序：
            //   行数>=3 且 信号ID>0 → 拟合
            //   行数>=3 但 未选信号 → 「请选择要校准的信号！」
            //   行数<3            → 「请向表格添加3组参数后再试！」
            int rows = c.Grid == null ? c.X.Count : c.Grid.Rows.Count;
            if (!(c.Sig != null && rows >= 3))
            {
                MessageBox.Show(rows >= 3 ? "请选择要校准的信号！" : "请向表格添加3组参数后再试！", "系统校准");
                return;
            }

            // 原工程把表格每行的两列用 '%f' 扫回成 采样值序列(X) / 实际值序列(Y)，
            // 再交给 线性拟合.vi；这里同样以表格为准，保证「双击删行」后立刻生效
            List<double> xs = new List<double>(), ys = new List<double>();
            for (int i = 0; i < c.Grid.Rows.Count; i++)
            {
                double x, y;
                double.TryParse(Convert.ToString(c.Grid.Rows[i].Cells[0].Value), out x);
                double.TryParse(Convert.ToString(c.Grid.Rows[i].Cells[1].Value), out y);
                xs.Add(x); ys.Add(y);
            }
            int n = xs.Count;
            double sx = 0, sy = 0, sxx = 0, sxy = 0;
            for (int i = 0; i < n; i++)
            {
                sx += xs[i]; sy += ys[i];
                sxx += xs[i] * xs[i]; sxy += xs[i] * ys[i];
            }
            double den = n * sxx - sx * sx;
            if (Math.Abs(den) < 1e-12)
            {
                MessageBox.Show("请输入3组参数后再试！", "系统校准");
                return;
            }
            c.K1 = (n * sxy - sx * sy) / den;
            c.B1 = (sy - c.K1 * sx) / n;
            c.Fitted = true;
            // 校验：拟合后按 y=K*x+B 复算，求最大偏差（相对满量程）
            c.MaxDev = 0;
            for (int i = 0; i < n; i++)
            {
                double dev = Math.Abs(c.K1 * xs[i] + c.B1 - ys[i]);
                if (dev > c.MaxDev) c.MaxDev = dev;
            }
            if (c.K1Edit != null) c.K1Edit.Text = c.K1.ToString("0.000000");
            if (c.B1Edit != null) c.B1Edit.Text = c.B1.ToString("0.000000");
            if (c.Plot != null) c.Plot.Invalidate();
            App.Log(c.Kind + " 线性拟合（" + n + " 组）：K=" + c.K1.ToString("0.000000") +
                " B=" + c.B1.ToString("0.000000"));
        }

        private void SaveCoef(CalPage c)
        {
            // 原工程 Frame [7]：信号ID=0 → 「请选择要校准的信号！」；
            // K/B 扫不出数字 → 「新系数K或B无效，\n请输入有效的数字！」
            if (c.Sig == null) { MessageBox.Show("请选择要校准的信号！", "系统校准"); return; }
            if (!CheckBoard(c)) return;
            double k, b;
            string ks = c.K1Edit == null ? "" : c.K1Edit.Text.Trim();
            string bs = c.B1Edit == null ? "" : c.B1Edit.Text.Trim();
            if (!double.TryParse(ks, out k) || !double.TryParse(bs, out b))
            {
                MessageBox.Show("新系数K或B无效， \n请输入有效的数字！", "系统校准");
                return;
            }
            c.K1 = k; c.B1 = b; c.Fitted = true;
            c.Sig.CalK = k; c.Sig.CalB = b;
            c.K0 = k; c.B0 = b;
            if (c.K0Box != null) c.K0Box.Text = k.ToString("0.000000");
            if (c.B0Box != null) c.B0Box.Text = b.ToString("0.000000");
            VarBus.Set("校准K." + c.Sig.Name, k, "", "系统校准");
            VarBus.Set("校准B." + c.Sig.Name, b, "", "系统校准");
            CalibStore.Save(c.Kind, c.Sig);
            PushCoefToRt(c);
            App.Log(c.Kind + " " + c.Sig.Name + " 系数已保存 K=" + k.ToString("0.000000") +
                " B=" + b.ToString("0.000000"));
        }

        private void DeleteAll(CalPage c)
        {
            ClearPoints(c);
            if (c.K1Edit != null) c.K1Edit.Text = "";
            if (c.B1Edit != null) c.B1Edit.Text = "";
            App.Log(c.Kind + " 系数与拟合表已清除");
        }

        private static void ClearPoints(CalPage c)
        {
            c.X.Clear();
            c.Y.Clear();
            c.K1 = 1; c.B1 = 0; c.Fitted = false; c.MaxDev = 0;
            if (c.Grid != null) c.Grid.Rows.Clear();
            if (c.Plot != null) c.Plot.Invalidate();
        }

        private void ApplyAo(CalPage c, bool afterCal)
        {
            if (c.Sig == null) return;
            double act = 0;
            if (c.ActualEdit != null) double.TryParse(c.ActualEdit.Text.Trim(), out act);
            double k = afterCal ? c.K1 : c.K0;
            double b = afterCal ? c.B1 : c.B0;
            double raw = Math.Abs(k) < 1e-12 ? act : (act - b) / k;
            VarBus.Set("AO输出." + c.Sig.Name, raw, c.Sig.Unit, "系统校准");
            App.Log("AO " + c.Sig.Name + (afterCal ? " [校准后] " : " [校准前] ") +
                "输出 " + raw.ToString("0.000"));
        }

        private void ReloadCoef()
        {
            CalibStore.Load();
            foreach (CalPage c in pages.Values)
            {
                if (c.Sig == null) continue;
                c.K0 = c.Sig.CalK == 0 ? 1 : c.Sig.CalK;
                c.B0 = c.Sig.CalB;
                if (c.K0Box != null) c.K0Box.Text = c.K0.ToString("0.000000");
                if (c.B0Box != null) c.B0Box.Text = c.B0.ToString("0.000000");
            }
            App.Log("已重新加载校准系数");
        }

        // ---------------- 底部按钮 ----------------
        private void StyleBottom()
        {
            Button load = FindBtn(this, "加载校准系数");
            AsButton(load, "加载系数");
            if (load != null)
            {
                // 底栏按钮下移到 552：原 546 压住内容区底边(550)，与说明文字挤在一起
                load.Location = new Point(664, 552);
                load.Click += delegate { ReloadCoef(); };
            }

            // 原文「返回上一层」是 hidden 控件（calib.txt：TF (hidden)），参考图上也没有这个键
            Button back = FindBtn(this, "返回上一层");
            if (back != null) back.Visible = false;

            Button quit = FindBtn(this, "退出");
            AsButton(quit, "退 出");
            if (quit != null)
            {
                quit.Location = new Point(800, 552);
                quit.Click += delegate { App.Log("校准界面：退出"); };
            }

            // 采集来源 / 信号规模：让现场一眼看出「采集值是实时采的，还是模拟的」
            srcLabel = new Label();
            srcLabel.Font = Ui.F;
            srcLabel.ForeColor = Color.FromArgb(90, 90, 90);
            srcLabel.BackColor = Ui.FpBg;
            srcLabel.Location = new Point(10, 552);
            srcLabel.Size = new Size(640, 48);
            srcLabel.UseCompatibleTextRendering = false;
            this.Controls.Add(srcLabel);
            srcLabel.Text = SourceText();
        }

        private static string SourceText()
        {
            return "采集值来源：" + PxiLink.StatusText() +
                "    可校准：AI " + IoConfig.Ai.Count + " / DI " + IoConfig.Di.Count +
                " / AO " + IoConfig.Ao.Count + " / DO " + IoConfig.Do.Count +
                "\r\n操作：选信号 → 输实际值 →「添加」满3组 →「线性拟合」→「保存系数」";
        }

        // ---------------- 实时刷新 ----------------
        public void RefreshValues()
        {
            foreach (CalPage c in pages.Values)
            {
                if (c.Kind == "AI" || c.Kind == "AO") UpdateAnalog(c);
                else UpdateSwitch(c);
            }
            if (srcLabel != null) srcLabel.Text = SourceText();
        }

        private void UpdateAnalog(CalPage c)
        {
            if (c.Sig == null) return;
            double v;
            if (!VarBus.TryGetDouble(c.Sig.Name, out v))
            {
                if (string.IsNullOrEmpty(c.Sig.ParamName) || !VarBus.TryGetDouble(c.Sig.ParamName, out v))
                    v = 0;
            }
            if (c.AcqBox != null)
            {
                if (c.Kind == "AI")
                {
                    // 全局量是「已按原系数校准」的工程值，采集值取反算前的原始工程值，
                    // 否则拟合会二次校准
                    double raw = Math.Abs(c.K0) < 1e-12 ? v : (v - c.B0) / c.K0;
                    c.AcqBox.Text = raw.ToString("0.000");
                    if (c.CalBox != null) c.CalBox.Text = v.ToString("0.000");
                    return;
                }
                c.AcqBox.Text = v.ToString("0.000");
            }
            if (c.CalBox == null || c.Kind != "AO") return;
            double act = v;
            if (c.ActualEdit != null) double.TryParse(c.ActualEdit.Text.Trim(), out act);
            double k = c.Fitted ? c.K1 : c.K0;
            double b = c.Fitted ? c.B1 : c.B0;
            c.CalBox.Text = (Math.Abs(k) < 1e-12 ? act : (act - b) / k).ToString("0.000");
        }

        private void UpdateSwitch(CalPage c)
        {
            for (int i = 0; i < c.Leds.Count; i++)
            {
                bool on;
                if (!VarBus.TryGetBool(c.LedSigs[i].Name, out on)) on = false;
                Color want = on ? Ui.FpLedOn : Ui.FpLedOff;
                if (c.Leds[i].BackColor != want) c.Leds[i].BackColor = want;
                if (i < c.StateLabels.Count && c.StateLabels[i] != null)
                    c.StateLabels[i].Text = on ? "1" : "0";
            }
        }

        // ---------------- 拟合曲线（原工程 LabVIEW 深色 XY 图） ----------------
        private static void DrawPlot(CalPage c, Graphics g, int W, int H)
        {
            g.Clear(Color.FromArgb(8, 8, 8));
            int L = 52, R = 12, T = 10, B = 26;
            int pw = W - L - R, ph = H - T - B;
            if (pw < 20 || ph < 20) return;

            double x0, x1, y0, y1;
            if (c.X.Count == 0)
            {
                x0 = 0; x1 = 3; y0 = 0; y1 = 3;
            }
            else
            {
                double minx, maxx, miny, maxy;
                PlotBounds(c, out minx, out maxx, out miny, out maxy);
                double px = (maxx - minx) * 0.12, py = (maxy - miny) * 0.12;
                if (px <= 0) px = 0.1;
                if (py <= 0) py = 0.1;
                x0 = minx - px; x1 = maxx + px;
                y0 = miny - py; y1 = maxy + py;
            }
            if (Math.Abs(x1 - x0) < 1e-9) x1 = x0 + 1;
            if (Math.Abs(y1 - y0) < 1e-9) y1 = y0 + 1;

            Rectangle pr = new Rectangle(L, T, pw, ph);
            using (Pen grid = new Pen(Color.FromArgb(56, 64, 56)))
            using (Pen axis = new Pen(Color.FromArgb(150, 150, 150)))
            using (Pen fitPen = new Pen(Color.FromArgb(235, 235, 40), 1.6f))
            using (Pen dotPen = new Pen(Color.FromArgb(120, 235, 120), 1.2f))
            using (Pen postPen = new Pen(Color.FromArgb(255, 150, 40), 1.2f))
            using (Font f = new Font("Microsoft YaHei", 12f, FontStyle.Regular, GraphicsUnit.Pixel))
            using (Font f2 = new Font("Microsoft YaHei", 11f, FontStyle.Regular, GraphicsUnit.Pixel))
            using (Brush br = new SolidBrush(Color.FromArgb(225, 225, 225)))
            using (Brush brDim = new SolidBrush(Color.FromArgb(170, 215, 170)))
            {
                g.DrawRectangle(axis, pr);
                for (int i = 0; i <= 5; i++)
                {
                    int gx = L + pw * i / 5;
                    int gy = T + ph * i / 5;
                    if (i > 0 && i < 5)
                    {
                        g.DrawLine(grid, gx, T, gx, T + ph);
                        g.DrawLine(grid, L, gy, L + pw, gy);
                    }
                    string svx = (x0 + (x1 - x0) * i / 5.0).ToString("0.###");
                    string svy = (y1 - (y1 - y0) * i / 5.0).ToString("0.###");
                    SizeF mx = g.MeasureString(svx, f);
                    SizeF my = g.MeasureString(svy, f);
                    g.DrawString(svx, f, br, gx - mx.Width / 2f, T + ph + 3);
                    g.DrawString(svy, f, br, L - my.Width - 3, gy - my.Height / 2f);
                }

                Region old = g.Clip;
                g.SetClip(pr);
                if (c.Fitted)
                {
                    float ax = Px(pr, x0, x1, x0);
                    float ay = Py(pr, y0, y1, c.K1 * x0 + c.B1);
                    float bx = Px(pr, x0, x1, x1);
                    float by = Py(pr, y0, y1, c.K1 * x1 + c.B1);
                    g.DrawLine(fitPen, ax, ay, bx, by);
                }
                // 拟合前：实测点；拟合后：按 y=K*x+B 复算的点（原工程 ⑤）
                for (int i = 0; i < c.X.Count; i++)
                {
                    float dx = Px(pr, x0, x1, c.X[i]);
                    float dy = Py(pr, y0, y1, c.Y[i]);
                    g.DrawEllipse(dotPen, dx - 2.5f, dy - 2.5f, 5, 5);
                    if (c.Fitted)
                    {
                        float fy = Py(pr, y0, y1, c.K1 * c.X[i] + c.B1);
                        g.DrawEllipse(postPen, dx - 1.8f, fy - 1.8f, 3.6f, 3.6f);
                    }
                }
                g.Clip = old;

                // 图例 + 校验结果（K、B、拟合后最大偏差）
                g.DrawString(c.Fitted ? "● 拟合前    — 拟合后" : "● 拟合前", f, brDim, L + 6, T + 4);
                if (c.Fitted)
                {
                    double fs = c.Sig == null ? 0 : Math.Abs(c.Sig.SensorMax - c.Sig.SensorMin);
                    string cal = "K=" + c.K1.ToString("0.000000") + "  B=" + c.B1.ToString("0.000000") +
                        "  校验：最大偏差 ±" + c.MaxDev.ToString("0.000") +
                        (fs > 0 ? "（" + (c.MaxDev / fs * 100).ToString("0.00") + "%FS）" : "");
                    g.DrawString(cal, f2, brDim, L + 6, T + 22);
                }
            }
        }

        private static void PlotBounds(CalPage c, out double minx, out double maxx, out double miny, out double maxy)
        {
            minx = double.MaxValue; maxx = double.MinValue;
            miny = double.MaxValue; maxy = double.MinValue;
            for (int i = 0; i < c.X.Count; i++)
            {
                if (c.X[i] < minx) minx = c.X[i];
                if (c.X[i] > maxx) maxx = c.X[i];
                if (c.Y[i] < miny) miny = c.Y[i];
                if (c.Y[i] > maxy) maxy = c.Y[i];
            }
            if (c.Fitted)
            {
                double ya = c.K1 * minx + c.B1, yb = c.K1 * maxx + c.B1;
                if (ya < miny) miny = ya;
                if (ya > maxy) maxy = ya;
                if (yb < miny) miny = yb;
                if (yb > maxy) maxy = yb;
            }
        }

        private static float Px(Rectangle r, double x0, double x1, double v)
        {
            return (float)(r.Left + (v - x0) / (x1 - x0) * r.Width);
        }

        private static float Py(Rectangle r, double y0, double y1, double v)
        {
            return (float)(r.Bottom - (v - y0) / (y1 - y0) * r.Height);
        }

        // ---------------- 控件辅助 ----------------
        // 分组框：直接画在页面上（不再用不透明面板，避免不同环境下面板盖住里面的控件）
        private static void Cluster(Control host, string title, int x, int y, int w, int h)
        {
            host.Paint += delegate(object s, PaintEventArgs e)
            {
                Rectangle r = new Rectangle(x, y, w, h);
                using (Pen pen = new Pen(Ui.Sh)) e.Graphics.DrawRectangle(pen, r);
                using (Pen hi = new Pen(Ui.Hi)) e.Graphics.DrawLine(hi, r.Left + 1, r.Bottom - 1, r.Right - 1, r.Bottom - 1);
                using (Brush bg = new SolidBrush(Ui.Face))
                using (Brush br = new SolidBrush(Ui.Nav))
                {
                    SizeF sz = e.Graphics.MeasureString(title, Ui.FS);
                    e.Graphics.FillRectangle(bg, x + 8, y - 10, sz.Width + 6, sz.Height + 2);
                    e.Graphics.DrawString(title, Ui.FS, br, x + 11, y - 10);
                }
            };
        }

        private static Label Field(Control host, int x, int y, int w)
        {
            Label l = new Label();
            l.Location = new Point(x, y);
            l.Size = new Size(w, 22);
            l.Font = Ui.FS;
            l.ForeColor = Ui.Text;
            l.BackColor = Color.White;
            l.BorderStyle = BorderStyle.Fixed3D;
            l.TextAlign = ContentAlignment.MiddleLeft;
            l.Padding = new Padding(3, 0, 0, 0);
            l.UseCompatibleTextRendering = false;
            host.Controls.Add(l);
            return l;
        }

        // 数字显示框：LabVIEW 凹陷白底
        private static Label StyleDigital(Control root, string tag, string init)
        {
            Label v = FindCtl<Label>(root, tag);
            if (v == null) return null;
            v.BorderStyle = BorderStyle.Fixed3D;
            v.BackColor = Color.White;
            v.ForeColor = Ui.Text;
            v.Font = new Font("Microsoft YaHei", 12f, FontStyle.Bold, GraphicsUnit.Pixel);
            v.TextAlign = ContentAlignment.MiddleRight;
            v.Padding = new Padding(0, 0, 4, 0);
            v.Text = init;
            Control box = v.Parent;
            if (box != null)
            {
                foreach (Control ch in box.Controls)
                {
                    Label cap = ch as Label;
                    if (cap != null && cap != v) cap.Font = Ui.F;
                }
            }
            return v;
        }

        // 改数字框左侧的标题文字（Tag 保持不变，仍用于定位）
        private static void SetCaption(Label v, string text)
        {
            if (v == null || v.Parent == null) return;
            foreach (Control ch in v.Parent.Controls)
            {
                Label cap = ch as Label;
                if (cap != null && cap != v)
                {
                    cap.Text = text;
                    // 按新标题重排数值框，避免长标签把数值挤成两行
                    Size need = TextRenderer.MeasureText(text, cap.Font);
                    int cw = Math.Min(need.Width + 6, 92);
                    cap.Width = cw;
                    v.Left = cw + 2;
                    v.Width = v.Parent.Width - cw - 2;
                    return;
                }
            }
        }

        private static TextBox AddEditor(Label v, string init)
        {
            if (v == null || v.Parent == null) return null;
            TextBox tb = new TextBox();
            tb.Font = v.Font;
            tb.TextAlign = HorizontalAlignment.Right;
            // 与原工程一致：可输入框也带 3D 边框；单行 TextBox 高度固定，用 Multiline 才能跟只读框对齐
            tb.BorderStyle = BorderStyle.Fixed3D;
            tb.Multiline = true;
            tb.BackColor = v.BackColor;
            tb.ForeColor = Color.Black;
            tb.Text = init;
            tb.Location = v.Location;
            tb.Size = new Size(v.Width, v.Height);
            v.Parent.Controls.Add(tb);
            tb.BringToFront();
            v.Visible = false;
            return tb;
        }

        // 经典灰命令按钮
        private static void AsButton(Button b, string text)
        {
            if (b == null) return;
            // 校准页所有布尔控件都是命令键：强制按「凸起按钮」画，不能画成指示灯
            LedButton lb = b as LedButton;
            if (lb != null) { lb.KeyButton = true; lb.Round = false; lb.On = false; }
            b.Controls.Clear();
            b.Text = text;
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 1;
            b.FlatAppearance.BorderColor = Ui.Sh;
            b.BackColor = Color.FromArgb(233, 233, 233);
            b.ForeColor = Ui.Text;
            b.Font = Ui.F;
            b.TextAlign = ContentAlignment.MiddleCenter;
            b.UseVisualStyleBackColor = false;
        }

        private static string Fmt(double v)
        {
            return v.ToString("0.###");
        }

        private static Button FindBtn(Control root, string key)
        {
            foreach (Control c in root.Controls)
            {
                if (c is Button && key.Equals(c.Tag)) return (Button)c;
                Button b = FindBtn(c, key);
                if (b != null) return b;
            }
            return null;
        }

        private static T FindCtl<T>(Control root, string key) where T : Control
        {
            foreach (Control c in root.Controls)
            {
                if (c is T && key.Equals(c.Tag)) return (T)c;
                T r = FindCtl<T>(c, key);
                if (r != null) return r;
            }
            return null;
        }

        // ------------------------------------------------------------
        // 按前面板几何表逐项核对：表里有、页面上没有的控件就地补齐。
        // 这样即使某个控件名在几何表里被漏掉/过滤，页面也不会只剩空的分组框。
        // ------------------------------------------------------------
        private static void Ensure(Control pg, string spec, int dx, int dy)
        {
            FpItem[] items = Fp.Parse(spec);
            for (int i = 0; i < items.Length; i++)
            {
                FpItem it = items[i];
                if (string.IsNullOrEmpty(it.Label)) continue;
                if (it.Cls == "stdClust" || it.Cls == "stdCluster" ||
                    it.Cls == "radioClust" || it.Cls == "radioCluster" || it.Cls == "stdCont") continue;
                if (HasTag(pg, it.Label)) continue;
                FpItem copy = new FpItem(it.Cls, it.Label, it.X + dx, it.Y + dy, it.W, it.H);
                Control c = Fp.Make(copy);
                if (c == null) continue;
                pg.Controls.Add(c);
                App.Log("系统校准：补齐缺失控件 " + it.Label);
            }
        }

        private static bool HasTag(Control root, string tag)
        {
            foreach (Control c in root.Controls)
            {
                if (c.Tag != null && tag.Equals(c.Tag)) return true;
                if (HasTag(c, tag)) return true;
            }
            return false;
        }

        // ------------------------------------------------------------
        // 原工程 ⑦：板卡号/通道号来自数据库，越界必须拦下来
        // ------------------------------------------------------------
        private static bool CheckBoard(CalPage c)
        {
            SignalDef s = c.Sig;
            // 「N/C」是数据库里表示「未接板卡」的软件量（math001 这类公式信号），不能校准
            if (string.IsNullOrEmpty(s.Board) || s.Board.Trim().Length == 0 ||
                s.Board.Trim().Equals("N/C", StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show("数据库板卡号有误！", "系统校准");
                return false;
            }
            int ch, max = -1;
            if (!int.TryParse(s.Channel.Trim(), out ch) || ch < 0)
            {
                MessageBox.Show("数据库板卡通道有误！", "系统校准");
                return false;
            }
            for (int i = 0; i < c.Items.Count; i++)
            {
                SignalDef t = c.Items[i];
                if (t.Board != s.Board) continue;
                int v;
                if (int.TryParse(t.Channel.Trim(), out v) && v > max) max = v;
            }
            if (max >= 0 && ch > max)
            {
                MessageBox.Show("数据库板卡通道有误！", "系统校准");
                return false;
            }
            return true;
        }

        // ------------------------------------------------------------
        // 原工程 ⑥：新 K/B 写回后下发 RT，让实时值立刻用新系数。
        // 本机没有 RT（PxiLink 未连接）时只是记日志，不影响本地生效。
        // ------------------------------------------------------------
        private static void PushCoefToRt(CalPage c)
        {
            bool ao = c.Kind == "AO";
            PxiLink.CmdType cmd = ao ? PxiLink.CmdType.AOCheck : PxiLink.CmdType.AICheck;
            PxiLink.MsgStatus start = ao ? PxiLink.MsgStatus.AOCorrectStatrt : PxiLink.MsgStatus.AICorrectStatrt;
            PxiLink.MsgStatus finish = ao ? PxiLink.MsgStatus.AOCorrectFinish : PxiLink.MsgStatus.AICorrectFinish;
            string m1, m2;
            bool ok1 = PxiLink.SendCmd(cmd, PxiLink.SysTag.DevCtrl, start, out m1);
            bool ok2 = PxiLink.SendCmd(cmd, PxiLink.SysTag.DevCtrl, finish, out m2);
            App.Log("校准系数下发 RT：" + c.Sig.SignalId + " K=" + c.K1.ToString("0.000000") +
                " B=" + c.B1.ToString("0.000000") + " → " +
                (ok1 && ok2 ? "已发送" : "未发送") + "（" + m1 + " / " + m2 + "）");
        }
    }
}
