using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace ProductCtrl
{
    // ============================================================
    // 429 通信（按 _工程解析报告\assets\m429main\panel.png 重建，1092x1116）
    //   顶部白色条：退出 / SN / 工作状态
    //   蓝色标题带：429通信
    //   左：发送参数选项卡（飞机发送给APU的数据 / 飞机状态与APUC故障字 /
    //       飞机操作命令字1APUCMD / 年月日 / 时分秒 / 其他参数 / 板卡参数 / 状态栏）
    //   右：接收列表框（标号 / 信号名称 / SSD / 参数值 / 单位 / SSM）
    // ============================================================
    public class Comm429FaithfulPanel : Panel
    {
        private static readonly Color PageBg = Ui.Face;
        private static readonly Color Band = Ui.Head;
        private static readonly Color FieldBg = Color.White;
        private static readonly Color Line = Ui.Line;

        private long lastVersion = 0;
        private Button ledState;
        private DataGridView list;
        private Label status;
        private Panel band, tabHead, page;
        private Label bandTitle, snCap, snBox, wsCap, rxCap;
        // 选中标号的 32 位解析 + 通讯日志
        private DataGridView bitGrid;
        private TextBox rxLog, txLog;
        private Label bitTitle, logTitle;
        private TabControl tabsRxTx, logTabs;
        private DataGridView txList;
        private readonly List<LogLine> rxLines = new List<LogLine>();
        private readonly List<LogLine> txLines = new List<LogLine>();
        private readonly Dictionary<ArincSignal, long> lastVer = new Dictionary<ArincSignal, long>();
        private DateTime lastLogFlush = DateTime.MinValue;
        private bool logDirty;
        // 用户在解析表里滚动/点击后暂停解析刷新，点选新标号时恢复
        private bool bitHold;
        private string bitBase = "选中标号的 32 位解析";
        // 老版 429-88 发送参数控件（绑定 Old429State.Inputs，改值即重新组 10 字并下发）
        private TextBox tbBleedDemand, tbBleedFlow, tbTat, tbAlt, tbMach, tbCas;
        private LedButton ledLost429, ledLostA, ledLostB, ledValve, ledEStop;
        private ComboBox cmbAir, cmbSsd, cmbSsm, cmbParity;
        private NumericUpDown spinYear, spinMonth, spinDay, spinHour, spinMinute, spinSecond;
        private NumericUpDown spinTxCh, spinRxCh, spinCardId;
        private bool syncUi;
        private bool builtOld;

        public Comm429FaithfulPanel()
        {
            this.BackColor = PageBg;
            // 1920×1080 屏扣掉任务栏后的工作客户区（1920×1009），运行期 1:1 不缩放
            this.Size = new Size(1920, 1009);
            Build();
            Arrange();
        }

        private void Build()
        {
            // ---- 标题带（经典灰渐变 + 深蓝字） ----
            // 右上不再放「退出」按钮（直接点窗口的叉关闭）；标题带顶到面板最上方，不留空带
            band = new Panel();
            band.Location = new Point(0, 0);
            band.Size = new Size(1092, 36);
            band.BackColor = Band;
            band.Paint += delegate(object s, PaintEventArgs e)
            {
                Panel bp = (Panel)s;
                using (System.Drawing.Drawing2D.LinearGradientBrush b = new System.Drawing.Drawing2D.LinearGradientBrush(
                    new Rectangle(0, 0, bp.Width, Math.Max(2, bp.Height)), Ui.TitleA, Ui.TitleB,
                    System.Drawing.Drawing2D.LinearGradientMode.Vertical))
                    e.Graphics.FillRectangle(b, 0, 0, bp.Width, bp.Height);
                using (Pen p = new Pen(Ui.Sh2)) e.Graphics.DrawLine(p, 0, bp.Height - 1, bp.Width, bp.Height - 1);
            };
            bandTitle = new Label();
            bandTitle.Text = "429通信";
            bandTitle.Font = Ui.FT;
            bandTitle.ForeColor = Ui.Nav;
            bandTitle.BackColor = Color.Transparent;
            bandTitle.Location = new Point(0, 0);
            bandTitle.Size = new Size(1092, 36);
            bandTitle.TextAlign = ContentAlignment.MiddleCenter;
            bandTitle.UseCompatibleTextRendering = true;
            band.Controls.Add(bandTitle);
            this.Controls.Add(band);

            // ---- SN / 工作状态（贴右摆放，坐标在 Arrange 里按面板宽度反算） ----
            snCap = Ui.Label("SN", 806, 44, 36, Ui.LabelH);
            this.Controls.Add(snCap);
            snBox = new Label();
            snBox.Location = new Point(842, 43);
            snBox.Size = new Size(145, 24);
            snBox.BackColor = FieldBg;
            snBox.ForeColor = Ui.Text;
            snBox.BorderStyle = BorderStyle.Fixed3D;
            snBox.TextAlign = ContentAlignment.MiddleLeft;
            snBox.Padding = new Padding(4, 0, 0, 0);
            snBox.Font = Ui.FS;
            snBox.Text = "x 00000000";
            snBox.UseCompatibleTextRendering = true;
            this.Controls.Add(snBox);

            // SN 白框右边 145 + 标签 68 + 灯 18，从面板右边缘反算，避免文字压字或被灯盖住
            wsCap = Ui.Label("工作状态", 996, 44, 68, Ui.LabelH);
            wsCap.Font = Ui.FS;
            this.Controls.Add(wsCap);
            ledState = new LedButton();
            ledState.Location = new Point(1066, 48);
            ledState.Size = new Size(18, 18);
            ledState.Text = "";
            ledState.BackColor = Ui.FpLedOff;
            ledState.TabStop = false;
            this.Controls.Add(ledState);

            // ---- 左：发送参数选项卡（页签贴住页面顶边，避免压住第一个分组标题） ----
            tabHead = new Panel();
            tabHead.Location = new Point(27, 42);
            tabHead.Size = new Size(104, Ui.TabH);
            tabHead.BackColor = Ui.Head;
            tabHead.BorderStyle = BorderStyle.None;
            tabHead.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen pen = new Pen(Ui.Sh)) e.Graphics.DrawRectangle(pen, 0, 0, tabHead.Width - 1, tabHead.Height - 1);
                using (Pen hi = new Pen(Ui.Hi)) e.Graphics.DrawLine(hi, 1, 1, tabHead.Width - 2, 1);
            };
            Label tl = new Label();
            tl.Text = "发送参数";
            tl.Font = Ui.FS;
            tl.ForeColor = Ui.Nav;
            tl.Location = new Point(7, 2);
            tl.Size = new Size(92, 26);
            tl.BackColor = Color.Transparent;
            tl.UseCompatibleTextRendering = true;
            tabHead.Controls.Add(tl);
            this.Controls.Add(tabHead);

            page = new Panel();
            page.Location = new Point(27, 73);
            page.Size = new Size(340, 845);
            page.BackColor = PageBg;
            page.BorderStyle = BorderStyle.None;
            page.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen pen = new Pen(Line)) e.Graphics.DrawRectangle(pen, 0, 0, page.Width - 1, page.Height - 1);
            };
            this.Controls.Add(page);

            BuildSendGroups(page);

            // ---- 右：接收 / 发送 两个标号列表（同一套列，页签切换） ----
            tabsRxTx = new TabControl();
            tabsRxTx.Location = new Point(391, 40);
            tabsRxTx.Size = new Size(765, 870);
            tabsRxTx.Font = Ui.F;
            tabsRxTx.DrawMode = TabDrawMode.OwnerDrawFixed;
            tabsRxTx.ItemSize = new Size(120, Ui.TabH);
            tabsRxTx.SizeMode = TabSizeMode.Fixed;
            tabsRxTx.Padding = new Point(0, 0);
            tabsRxTx.DrawItem += delegate(object s, DrawItemEventArgs e)
            {
                TabControl tc = (TabControl)s;
                if (e.Index < 0 || e.Index >= tc.TabPages.Count) return;
                bool sel = (tc.SelectedIndex == e.Index);
                Rectangle r = e.Bounds;
                using (SolidBrush b = new SolidBrush(sel ? Ui.Face : Ui.Head))
                    e.Graphics.FillRectangle(b, r);
                using (Pen p = new Pen(sel ? Ui.Sh : Ui.Sh2))
                    e.Graphics.DrawRectangle(p, r.Left, r.Top, r.Width - 1, r.Height - 1);
                using (Font f = new Font("Microsoft YaHei", 15f, sel ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel))
                using (SolidBrush tb = new SolidBrush(sel ? Ui.Nav : Ui.Sub))
                using (StringFormat sf = new StringFormat())
                {
                    sf.Alignment = StringAlignment.Center;
                    sf.LineAlignment = StringAlignment.Center;
                    e.Graphics.DrawString(tc.TabPages[e.Index].Text, f, tb, r, sf);
                }
            };
            list = MakeGrid();
            txList = MakeGrid();
            TabPage pRx = new TabPage("接收标号");
            pRx.BackColor = PageBg;
            list.Dock = DockStyle.Fill;
            pRx.Controls.Add(list);
            TabPage pTx = new TabPage("发送标号");
            pTx.BackColor = PageBg;
            txList.Dock = DockStyle.Fill;
            pTx.Controls.Add(txList);
            tabsRxTx.TabPages.Add(pRx);
            tabsRxTx.TabPages.Add(pTx);
            this.Controls.Add(tabsRxTx);
            list.SelectionChanged += delegate { bitHold = false; ShowBits(SelectedSignal()); };
            txList.SelectionChanged += delegate { bitHold = false; ShowBits(SelectedSignal()); };
            tabsRxTx.SelectedIndexChanged += delegate { bitHold = false; ShowBits(SelectedSignal()); };

            // ---- 下方左：选中标号的 32 位解析（位号 / 位含义 / 该位当前值） ----
            bitTitle = Ui.Label("选中标号的 32 位解析", 391, 0, 480, Ui.LabelH);
            bitTitle.ForeColor = Ui.Nav;
            bitTitle.Font = Ui.FB;
            this.Controls.Add(bitTitle);
            bitGrid = new DataGridView();
            bitGrid.ReadOnly = true;
            bitGrid.AllowUserToAddRows = false;
            bitGrid.AllowUserToDeleteRows = false;
            bitGrid.AllowUserToResizeRows = false;
            bitGrid.AllowUserToResizeColumns = false;
            bitGrid.RowHeadersVisible = false;
            bitGrid.MultiSelect = false;
            bitGrid.SelectionMode = DataGridViewSelectionMode.CellSelect;
            bitGrid.RowTemplate.Height = 22;
            bitGrid.ScrollBars = ScrollBars.Vertical;   // 只上下滚，不分左右两块
            bitGrid.ColumnHeadersHeight = 28;
            bitGrid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            bitGrid.BackgroundColor = Color.White;
            bitGrid.GridColor = Ui.Line;
            bitGrid.BorderStyle = BorderStyle.None;
            bitGrid.CellBorderStyle = DataGridViewCellBorderStyle.Single;
            bitGrid.EnableHeadersVisualStyles = false;
            bitGrid.Font = Ui.FS;
            bitGrid.ColumnHeadersDefaultCellStyle.Font = new Font("Microsoft YaHei", 14f, FontStyle.Bold, GraphicsUnit.Pixel);
            bitGrid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(237, 237, 237);
            bitGrid.ColumnHeadersDefaultCellStyle.ForeColor = Ui.Nav;
            bitGrid.DefaultCellStyle.BackColor = Color.White;
            bitGrid.DefaultCellStyle.ForeColor = Ui.Text;
            bitGrid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(217, 232, 255);
            bitGrid.DefaultCellStyle.SelectionForeColor = Ui.Text;
            // 单列竖排：位 / 位含义 / 值，一列往下看，多了就上下滚
            bitGrid.Columns.Add("b", "位号");
            bitGrid.Columns.Add("n", "位含义");
            bitGrid.Columns.Add("v", "值");
            int[] bw = { 90, 260, 100 };
            for (int i = 0; i < 3; i++) bitGrid.Columns[i].Width = bw[i];
            // 点了/滚了解析表就先不刷新它（其他地方照常刷新），点选新标号再恢复
            bitGrid.MouseDown += delegate { HoldBits(); };
            bitGrid.MouseWheel += delegate { HoldBits(); };
            this.Controls.Add(bitGrid);

            // ---- 下方：通讯日志（接收/发送各一份，页签切换） ----
            logTitle = Ui.Label("通讯日志", 391, 0, 120, Ui.LabelH);
            logTitle.ForeColor = Ui.Nav;
            logTitle.Font = Ui.FB;
            this.Controls.Add(logTitle);
            logTabs = new TabControl();
            logTabs.Font = Ui.F;
            logTabs.DrawMode = TabDrawMode.OwnerDrawFixed;
            logTabs.ItemSize = new Size(120, 26);
            logTabs.SizeMode = TabSizeMode.Fixed;
            logTabs.Padding = new Point(0, 0);
            logTabs.DrawItem += delegate(object s, DrawItemEventArgs e)
            {
                TabControl tc = (TabControl)s;
                if (e.Index < 0 || e.Index >= tc.TabPages.Count) return;
                bool sel = (tc.SelectedIndex == e.Index);
                Rectangle r = e.Bounds;
                using (SolidBrush b = new SolidBrush(sel ? Ui.Face : Ui.Head))
                    e.Graphics.FillRectangle(b, r);
                using (Pen p = new Pen(sel ? Ui.Sh : Ui.Sh2))
                    e.Graphics.DrawRectangle(p, r.Left, r.Top, r.Width - 1, r.Height - 1);
                using (Font f = new Font("Microsoft YaHei", 15f, sel ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel))
                using (SolidBrush tb = new SolidBrush(sel ? Ui.Nav : Ui.Sub))
                using (StringFormat sf = new StringFormat())
                {
                    sf.Alignment = StringAlignment.Center;
                    sf.LineAlignment = StringAlignment.Center;
                    e.Graphics.DrawString(tc.TabPages[e.Index].Text, f, tb, r, sf);
                }
            };
            rxLog = MakeLogBox();
            txLog = MakeLogBox();
            TabPage pRLog = new TabPage("接收日志");
            pRLog.BackColor = PageBg;
            rxLog.Dock = DockStyle.Fill;
            pRLog.Controls.Add(rxLog);
            TabPage pTLog = new TabPage("发送日志");
            pTLog.BackColor = PageBg;
            txLog.Dock = DockStyle.Fill;
            pTLog.Controls.Add(txLog);
            logTabs.TabPages.Add(pRLog);
            logTabs.TabPages.Add(pTLog);
            this.Controls.Add(logTabs);

            Rebuild();
        }

        private static TextBox MakeLogBox()
        {
            TextBox t = new TextBox();
            t.Multiline = true;
            t.ScrollBars = ScrollBars.Both;
            t.WordWrap = false;
            t.ReadOnly = true;
            t.BackColor = Color.White;
            t.ForeColor = Ui.Text;
            t.Font = Ui.FS;
            return t;
        }

        // 标号列表（接收/发送共用）
        private DataGridView MakeGrid()
        {
            DataGridView list = new DataGridView();
            list.ReadOnly = true;
            list.AllowUserToAddRows = false;
            list.AllowUserToDeleteRows = false;
            list.AllowUserToResizeRows = false;
            list.MultiSelect = false;
            list.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            list.RowHeadersVisible = true;
            list.RowHeadersWidth = 51;
            list.RowHeadersWidthSizeMode = DataGridViewRowHeadersWidthSizeMode.DisableResizing;
            list.RowTemplate.Height = 26;
            list.ColumnHeadersHeight = 32;
            list.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            list.BackgroundColor = Color.White;
            list.GridColor = Ui.Line;
            list.BorderStyle = BorderStyle.None;
            list.CellBorderStyle = DataGridViewCellBorderStyle.Single;
            list.EnableHeadersVisualStyles = false;
            list.Font = Ui.FS;
            list.ColumnHeadersDefaultCellStyle.Font = new Font("Microsoft YaHei", 14f, FontStyle.Bold, GraphicsUnit.Pixel);
            list.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(237, 237, 237);
            list.ColumnHeadersDefaultCellStyle.ForeColor = Ui.Nav;
            list.ColumnHeadersDefaultCellStyle.SelectionBackColor = Color.FromArgb(237, 237, 237);
            list.ColumnHeadersDefaultCellStyle.SelectionForeColor = Ui.Nav;
            list.RowHeadersDefaultCellStyle.BackColor = Color.FromArgb(237, 237, 237);
            list.RowHeadersDefaultCellStyle.ForeColor = Ui.Sub;
            list.RowHeadersDefaultCellStyle.Font = Ui.FS;
            list.DefaultCellStyle.BackColor = Color.White;
            list.DefaultCellStyle.ForeColor = Ui.Text;
            list.DefaultCellStyle.Font = Ui.FS;
            list.DefaultCellStyle.SelectionBackColor = Color.FromArgb(217, 232, 255);
            list.DefaultCellStyle.SelectionForeColor = Ui.Text;
            list.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
            list.Columns.Add("l", "标号");
            list.Columns.Add("n", "信号名称");
            list.Columns.Add("c", "SSD");
            list.Columns.Add("v", "参数值");
            list.Columns.Add("u", "单位");
            list.Columns.Add("s", "SSM");
            int[] cw = { 51, 300, 100, 110, 100, 80 };
            for (int i = 0; i < cw.Length; i++) list.Columns[i].Width = cw[i];
            return list;
        }

        // 按当前尺寸重排：标题带与接收列表随宽高伸展，SN/工作状态贴右，左侧分组保持原相对位置
        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Arrange();
        }

        private void Arrange()
        {
            if (list == null) return;
            int w = Width, h = Height;

            if (band != null) band.Width = w;
            if (bandTitle != null) bandTitle.Width = w;
            if (snCap != null) snCap.Left = w - 292;
            if (snBox != null) snBox.Left = w - 256;
            // 「工作状态」4 字在 15px 下需宽约 76：原来 68 会把末字「态」裁掉
            if (wsCap != null) { wsCap.Left = w - 108; wsCap.Width = 80; }
            if (ledState != null) ledState.Left = w - 26;

            if (page != null) page.Height = Math.Max(120, h - 73 - 14);

            // 右侧竖向三段：标号列表（上）+ 32 位解析（中）+ 通讯日志（下），后两段整宽，互不挤压
            int lx = 391;
            int lw = Math.Max(420, w - lx - 24);
            // 底部一条：32 位解析（左，窄，只用一段宽 + 横向滚动条）+ 通讯日志（右，尽可能宽）
            int blockH = 28 + 8 * 22 + 4;                  // 表头 + 8 行 + 边框
            int by = h - 14 - blockH;
            if (tabsRxTx != null) tabsRxTx.SetBounds(lx, 36, lw, Math.Max(180, by - 26 - 36));

            int bitW = Math.Max(420, (lw - 16) / 2);       // 解析与日志左右平分
            int logX = lx + bitW + 16;
            int logW = Math.Max(240, lw - bitW - 16);
            if (bitTitle != null) bitTitle.SetBounds(lx, by - 26, bitW, Ui.LabelH);
            if (bitGrid != null) bitGrid.SetBounds(lx, by, bitW, blockH);
            if (logTitle != null) logTitle.SetBounds(logX, by - 26, 120, Ui.LabelH);
            if (logTabs != null) logTabs.SetBounds(logX, by, logW, blockH);

            // 单列竖排三列：位 / 位含义 / 值（含义列吃满剩余宽度）
            if (bitGrid != null && bitGrid.Columns.Count == 3)
            {
                int bIdW = 90, bValW = 100;
                bitGrid.Columns[0].Width = bIdW;
                bitGrid.Columns[1].Width = Math.Max(120, bitW - bIdW - bValW - 28);
                bitGrid.Columns[2].Width = bValW;
            }

            // 名称列最多 430，剩下的宽度按比例分给 SSD / 参数值 / 单位 / SSM，避免某一列被拉得特别空
            int total = lw - 8 - 51 - 22;
            int idxW = 60, ssdW = 110, valW = 120, unitW = 110, ssmW = 90;
            int nameW = total - idxW - ssdW - valW - unitW - ssmW;
            if (nameW > 560)
            {
                int extra = nameW - 560;
                nameW = 560;
                ssdW += extra * 25 / 100;
                valW += extra * 30 / 100;
                unitW += extra * 25 / 100;
                ssmW += extra * 20 / 100;
            }
            if (nameW < 200) nameW = 200;
            DataGridView[] grids = new DataGridView[] { list, txList };
            for (int gi = 0; gi < grids.Length; gi++)
            {
                if (grids[gi] == null) continue;
                grids[gi].Columns[0].Width = idxW;
                grids[gi].Columns[1].Width = nameW;
                grids[gi].Columns[2].Width = ssdW;
                grids[gi].Columns[3].Width = valW;
                grids[gi].Columns[4].Width = unitW;
                grids[gi].Columns[5].Width = ssmW;
            }
            Invalidate(true);
        }

        // ---------------- 左侧 8 个发送参数分组 ----------------
        // 行距按 24px（文字 22px 行高 + 2px 间隙）重排，原来 22px 行距会让名称与下一行数值框相压
        private void BuildSendGroups(Control page)
        {
            // 1. 飞机发送给APU的数据
            Panel g1 = Group(page, "飞机发送给APU的数据", 16, 1, 308, 182);
            tbBleedDemand = SendRow(g1, "环控引气需求", "kg/h", 24);
            tbBleedFlow = SendRow(g1, "环控引气流量", "kg/h", 50);
            tbTat = SendRow(g1, "大气总温", "℃", 76);
            tbAlt = SendRow(g1, "气压高度", "m", 102);
            tbMach = SendRow(g1, "马赫数", "", 128);
            tbCas = SendRow(g1, "校准空速", "", 154);

            // 2. 飞机状态与APSC故障字
            Panel g2 = Group(page, "飞机状态与APSC故障字", 16, 191, 308, 160);
            ledLost429 = LedRow(g2, "ARINC429通讯丢失", 24);
            ledLostA = LedRow(g2, "ARINC429A通讯丢失", 52);
            ledLostB = LedRow(g2, "ARINC429B通讯丢失", 80);
            g2.Controls.Add(Ui.Label("空中/地面", 14, 108, 90, Ui.LabelH));
            cmbAir = Ui.Combo(new string[] { "空中", "地面" }, 14, 132, 140, 22);
            cmbAir.SelectedIndex = 0;
            cmbAir.SelectedIndexChanged += delegate { if (!syncUi) OnOldInputChanged(); };
            g2.Controls.Add(cmbAir);

            // 3. 飞机操作命令字1APUCMD
            Panel g3 = Group(page, "飞机操作命令字1APUCMD", 16, 359, 308, 82);
            ledValve = LedRow(g3, "引气调节阀", 26);
            ledEStop = LedRow(g3, "紧急停车", 54);

            // 4. 年月日
            Panel g4 = Group(page, "年月日", 16, 449, 308, 74);
            g4.Controls.Add(Ui.Label("年", 24, 18, 30, Ui.LabelH));
            g4.Controls.Add(Ui.Label("月", 86, 18, 30, Ui.LabelH));
            g4.Controls.Add(Ui.Label("日", 148, 18, 30, Ui.LabelH));
            spinYear = Spin(14, 42);
            spinMonth = Spin(76, 42);
            spinDay = Spin(138, 42);
            spinYear.ValueChanged += delegate { if (!syncUi) OnOldInputChanged(); };
            spinMonth.ValueChanged += delegate { if (!syncUi) OnOldInputChanged(); };
            spinDay.ValueChanged += delegate { if (!syncUi) OnOldInputChanged(); };
            g4.Controls.Add(spinYear);
            g4.Controls.Add(spinMonth);
            g4.Controls.Add(spinDay);

            // 5. 时分秒
            Panel g5 = Group(page, "时分秒", 16, 531, 308, 74);
            g5.Controls.Add(Ui.Label("时", 24, 18, 30, Ui.LabelH));
            g5.Controls.Add(Ui.Label("分", 86, 18, 30, Ui.LabelH));
            g5.Controls.Add(Ui.Label("秒", 148, 18, 30, Ui.LabelH));
            spinHour = Spin(14, 42);
            spinMinute = Spin(76, 42);
            spinSecond = Spin(138, 42);
            spinHour.ValueChanged += delegate { if (!syncUi) OnOldInputChanged(); };
            spinMinute.ValueChanged += delegate { if (!syncUi) OnOldInputChanged(); };
            spinSecond.ValueChanged += delegate { if (!syncUi) OnOldInputChanged(); };
            g5.Controls.Add(spinHour);
            g5.Controls.Add(spinMinute);
            g5.Controls.Add(spinSecond);

            // 6. 其他参数（三行：名称在上、下拉在下）
            Panel g6 = Group(page, "其他参数", 16, 613, 308, 172);
            g6.Controls.Add(Ui.Label("SSD", 14, 16, 60, Ui.LabelH));
            cmbSsd = Ui.Combo(new string[] { "ARINC429A", "ARINC429B" }, 14, 40, 170, 22);
            cmbSsd.SelectedIndex = 0;
            cmbSsd.SelectedIndexChanged += delegate { if (!syncUi) OnOldInputChanged(); };
            g6.Controls.Add(cmbSsd);
            g6.Controls.Add(Ui.Label("SSM", 14, 66, 60, Ui.LabelH));
            cmbSsm = Ui.Combo(new string[] { "正常", "故障", "无效", "测试" }, 14, 90, 170, 22);
            cmbSsm.SelectedIndex = 0;
            cmbSsm.SelectedIndexChanged += delegate { if (!syncUi) OnOldInputChanged(); };
            g6.Controls.Add(cmbSsm);
            g6.Controls.Add(Ui.Label("校验位", 14, 116, 70, Ui.LabelH));
            cmbParity = Ui.Combo(new string[] { "奇校验", "偶校验" }, 14, 140, 170, 22);
            cmbParity.SelectedIndex = 1;
            cmbParity.SelectedIndexChanged += delegate { if (!syncUi) OnOldInputChanged(); };
            g6.Controls.Add(cmbParity);

            // 7. 板卡参数（三个微调框 + 名称）
            Panel g7 = Group(page, "板卡参数", 16, 793, 308, 104);
            spinTxCh = Spin(14, 22);
            spinRxCh = Spin(14, 50);
            spinCardId = Spin(14, 78);
            spinTxCh.ValueChanged += delegate { if (!syncUi) OnOldInputChanged(); };
            spinRxCh.ValueChanged += delegate { if (!syncUi) OnOldInputChanged(); };
            spinCardId.ValueChanged += delegate { if (!syncUi) OnOldInputChanged(); };
            g7.Controls.Add(spinTxCh);
            g7.Controls.Add(Ui.Label("发送通道", 88, 24, 160, Ui.LabelH));
            g7.Controls.Add(spinRxCh);
            g7.Controls.Add(Ui.Label("接收通道", 88, 52, 160, Ui.LabelH));
            g7.Controls.Add(spinCardId);
            g7.Controls.Add(Ui.Label("CardId", 88, 80, 160, Ui.LabelH));

            // 8. 状态栏
            status = new Label();
            status.Location = new Point(16, 899);
            status.Size = new Size(308, 22);
            status.Font = Ui.FS;
            status.ForeColor = Ui.Nav;
            status.TextAlign = ContentAlignment.MiddleLeft;
            status.Text = "429 协议未载入";
            page.Controls.Add(status);
        }

        // 分组框：标题在框外上方，边框从 16px 开始（与 LabVIEW 簇一致）
        private Panel Group(Control host, string title, int x, int y, int w, int h)
        {
            Panel g = new Panel();
            g.Location = new Point(x, y);
            g.Size = new Size(w, h);
            g.BackColor = PageBg;
            g.Paint += delegate(object s, PaintEventArgs e)
            {
                Control ctl = (Control)s;
                using (Pen pen = new Pen(Line))
                    e.Graphics.DrawRectangle(pen, 0, 16, ctl.Width - 1, ctl.Height - 17);
            };
            Label t = new Label();
            t.Text = title;
            t.Font = Ui.FS;
            t.ForeColor = Ui.Nav;
            t.Location = new Point(6, 0);
            t.Size = new Size(w - 12, 20);   // 16 高会把 15px 字的上下裁掉
            t.TextAlign = ContentAlignment.MiddleLeft;
            t.BackColor = PageBg;
            t.UseCompatibleTextRendering = true;
            g.Controls.Add(t);
            host.Controls.Add(g);
            return g;
        }

        // 一行：左数值框 + 右名称（参考图 飞机发送给APU的数据）
        // 老 429-88「发送参数」是输入控件：做成可编辑文本框（白底凹陷），改值即组字发送
        private TextBox SendRow(Control host, string name, string unit, int y)
        {
            TextBox t = new TextBox();
            t.Location = new Point(10, y);
            t.Size = new Size(120, 22);
            t.BackColor = FieldBg;
            t.ForeColor = Ui.Text;
            t.BorderStyle = BorderStyle.Fixed3D;
            t.Font = Ui.FS;
            t.TextAlign = HorizontalAlignment.Left;
            t.Text = "0";
            t.TextChanged += delegate { if (!syncUi) OnOldInputChanged(); };
            host.Controls.Add(t);
            host.Controls.Add(Ui.Label(name, 138, y, 162, 22));
            return t;
        }

        // 一行箭头指示灯 + 名称（老 429-88 为可点选的布尔输入：点一下亮/灭，写入对应发送字位）
        private LedButton LedRow(Control host, string name, int y)
        {
            LedButton led = new LedButton();
            led.Location = new Point(10, y);
            led.Size = new Size(26, 20);
            led.Text = "";
            led.BackColor = Ui.FpLedOff;
            led.TabStop = false;
            led.Cursor = Cursors.Hand;
            led.Click += delegate
            {
                led.On = !led.On;
                led.Invalidate();
                if (!syncUi) OnOldInputChanged();
            };
            host.Controls.Add(led);
            host.Controls.Add(Ui.Label(name, 44, y, 254, 22));
            return led;
        }

        // ---------------- 老 429-88 输入绑定 ----------------
        private static int ParseInt(string text, int def)
        {
            int v;
            return int.TryParse((text ?? "").Trim(), out v) ? v : def;
        }

        // 控件 → Old429State.Inputs，重新组 10 个发送字并立即写卡（未开卡则只组字刷新发送表）
        private void OnOldInputChanged()
        {
            if (syncUi) return;
            Old429Inputs i = Old429State.Inputs;
            i.BleedDemand = ParseInt(tbBleedDemand.Text, i.BleedDemand);
            i.BleedFlow = ParseInt(tbBleedFlow.Text, i.BleedFlow);
            i.Tat = ParseInt(tbTat.Text, i.Tat);
            i.Alt = ParseInt(tbAlt.Text, i.Alt);
            i.Mach = ParseInt(tbMach.Text, i.Mach);
            i.Cas = ParseInt(tbCas.Text, i.Cas);
            i.Lost429 = ledLost429.On;
            i.Lost429A = ledLostA.On;
            i.Lost429B = ledLostB.On;
            i.Ground = cmbAir.SelectedIndex == 1;
            i.Valve = ledValve.On;
            i.EStop = ledEStop.On;
            i.Year = (int)spinYear.Value;
            i.Month = (int)spinMonth.Value;
            i.Day = (int)spinDay.Value;
            i.Hour = (int)spinHour.Value;
            i.Minute = (int)spinMinute.Value;
            i.Second = (int)spinSecond.Value;
            i.Ssd = cmbSsd.SelectedIndex == 1 ? 1 : 0;
            switch (cmbSsm.SelectedIndex)
            {
                case 1: i.Ssm = 0; break;   // 故障
                case 2: i.Ssm = 1; break;   // 无效
                case 3: i.Ssm = 2; break;   // 测试
                default: i.Ssm = 3; break;  // 正常
            }
            i.Parity = cmbParity.SelectedIndex == 0 ? 1 : 0;   // 奇校验=1 偶校验=0
            i.TxChannel = Math.Min(7, (int)spinTxCh.Value);
            i.RxChannel = Math.Min(3, (int)spinRxCh.Value);
            i.CardId = (int)spinCardId.Value;
            if (!Old429.IsActive) return;
            int n; bool sim; string msg;
            if (CommHub.Arinc429.Status.Opened) CommHub.Arinc429.SendNow(out n, out sim, out msg);
            else Old429State.BuildTxWords();
        }

        // Old429State.Inputs → 控件（共享变量「引气流量」覆盖标号 49 等外部变化回显）
        private void SyncOldUi()
        {
            if (!Old429.IsActive || syncUi) return;
            if (tbBleedDemand == null) return;
            Old429Inputs i = Old429State.Inputs;
            syncUi = true;
            try
            {
                SetText(tbBleedDemand, i.BleedDemand.ToString());
                SetText(tbBleedFlow, i.BleedFlow.ToString());
                SetText(tbTat, i.Tat.ToString());
                SetText(tbAlt, i.Alt.ToString());
                SetText(tbMach, i.Mach.ToString());
                SetText(tbCas, i.Cas.ToString());
                ledLost429.On = i.Lost429;
                ledLostA.On = i.Lost429A;
                ledLostB.On = i.Lost429B;
                ledValve.On = i.Valve;
                ledEStop.On = i.EStop;
                if (cmbAir.SelectedIndex != (i.Ground ? 1 : 0)) cmbAir.SelectedIndex = i.Ground ? 1 : 0;
                SetSpin(spinYear, i.Year);
                SetSpin(spinMonth, i.Month);
                SetSpin(spinDay, i.Day);
                SetSpin(spinHour, i.Hour);
                SetSpin(spinMinute, i.Minute);
                SetSpin(spinSecond, i.Second);
                if (cmbSsd.SelectedIndex != (i.Ssd & 1)) cmbSsd.SelectedIndex = i.Ssd & 1;
                int ssmIdx = i.Ssm == 0 ? 1 : i.Ssm == 1 ? 2 : i.Ssm == 2 ? 3 : 0;
                if (cmbSsm.SelectedIndex != ssmIdx) cmbSsm.SelectedIndex = ssmIdx;
                int parIdx = i.Parity == 1 ? 0 : 1;
                if (cmbParity.SelectedIndex != parIdx) cmbParity.SelectedIndex = parIdx;
                SetSpin(spinTxCh, i.TxChannel);
                SetSpin(spinRxCh, i.RxChannel);
                SetSpin(spinCardId, i.CardId);
            }
            finally { syncUi = false; }
        }

        private static void SetText(TextBox t, string v)
        {
            if (t != null && t.Text != v) t.Text = v;
        }

        private static void SetSpin(NumericUpDown n, int v)
        {
            if (n == null) return;
            decimal want = v < (int)n.Minimum ? n.Minimum : v > (int)n.Maximum ? n.Maximum : v;
            if (n.Value != want) n.Value = want;
        }

        private static Label Box(string text, int x, int y, int w, int h)
        {
            Label l = new Label();
            l.Text = text;
            l.Location = new Point(x, y);
            l.Size = new Size(w, h);
            l.BackColor = FieldBg;
            l.ForeColor = Ui.Text;
            l.BorderStyle = BorderStyle.Fixed3D;
            l.TextAlign = ContentAlignment.MiddleLeft;
            l.Padding = new Padding(4, 0, 0, 0);
            l.Font = Ui.FS;
            l.UseCompatibleTextRendering = true;
            return l;
        }

        private static NumericUpDown Spin(int x, int y)
        {
            NumericUpDown n = new NumericUpDown();
            n.Location = new Point(x, y);
            n.Size = new Size(52, 22);
            n.Font = Ui.FS;
            n.ForeColor = Ui.Text;
            n.Minimum = 0;
            n.Maximum = 9999;
            n.Value = 0;
            return n;
        }

        // ---------------- 列表框 ----------------
        private void Rebuild()
        {
            if (list == null || txList == null) return;
            builtOld = Old429.IsActive;
            int n = FillGrid(list, "RX");
            int m = FillGrid(txList, "TX");
            status.Text = builtOld
                ? "老版 429-88：收 " + n + " 条 / 发 " + m + " 条"
                : "接收 " + n + " 条 / 发送 " + m + " 条（RX " + ProtocolRepo.CountRx +
                  " / TX " + ProtocolRepo.CountTx + "）";
            if (list.Rows.Count > 0) list.Rows[0].Selected = true;
            if (txList.Rows.Count > 0) txList.Rows[0].Selected = true;
            SyncOldUi();
            ShowBits(SelectedSignal());
        }

        // 老表标号十进制显示；新协议表标号八进制显示
        private static string GridLabel(ArincSignal s) { return s.OldTable ? s.Label.ToString() : s.LabelOct; }
        private static string SsdOf(ArincSignal s) { return s.OldTable ? (s.SsdText ?? "") : "ARINC429A"; }
        private static string ValText(ArincSignal s) { return s.OldTable ? (s.ValueText ?? "") : Fmt(s.Value); }

        // 按方向把标号填进对应列表，返回条数
        private static int FillGrid(DataGridView g, string dir)
        {
            g.Rows.Clear();
            List<ArincSignal> items = new List<ArincSignal>();
            if (Old429.IsActive)
            {
                // 老版 429-88：接收表 182 行（原 DataHander 表常量行序）/ 发送表 10 行（原 DataSender 表序）
                List<Old429Row> rows = dir == "RX" ? Old429State.RxRows : Old429State.TxRows;
                for (int i = 0; i < rows.Count; i++) items.Add(rows[i].Sig);
            }
            else
            {
                // 只显示当前激活协议的标号：Signals 同时含 2019/2034 两套，
                // 不过滤会把两个协议的标号混在一起，且当前协议外的值始终为空。
                string active = ProtocolRepo.ActiveProtocol;
                foreach (ArincSignal s in ProtocolRepo.Signals)
                    if (s.Direction == dir && (string.IsNullOrEmpty(active) || s.Protocol == active)) items.Add(s);
                items.Sort(delegate(ArincSignal a, ArincSignal b) { return a.Label.CompareTo(b.Label); });
            }
            foreach (ArincSignal s in items)
            {
                int i = g.Rows.Add(GridLabel(s), s.Name, SsdOf(s), ValText(s),
                    Unit(s.Unit), s.SsmText);
                g.Rows[i].Tag = s;
                g.Rows[i].HeaderCell.Value = (i + 1).ToString();
            }
            return items.Count;
        }

        private DataGridView ActiveGrid()
        {
            if (tabsRxTx != null && tabsRxTx.SelectedIndex == 1) return txList;
            return list;
        }

        private ArincSignal SelectedSignal()
        {
            DataGridView g = ActiveGrid();
            if (g == null || g.SelectedRows.Count == 0) return null;
            return g.SelectedRows[0].Tag as ArincSignal;
        }

        // 选中行 → 把该标号 32 位数据摊开：位号 / 位含义 / 该位当前 0-1
        private void ShowBits(ArincSignal s)
        {
            if (bitGrid == null) return;
            bitGrid.Rows.Clear();
            if (s == null)
            {
                if (bitTitle != null) bitTitle.Text = "选中标号的 32 位解析";
                return;
            }
            if (bitTitle != null)
            {
                bitBase = GridLabel(s) + " " + s.Name + "  0x" + s.RawWord.ToString("X8");
                bitTitle.Text = bitBase;
            }
            // 相邻同类型位归档成一条，单列自上而下排列，多了上下滚
            List<BitSeg> segs = GroupBits(s);
            int firstRow = 0;
            try { firstRow = bitGrid.FirstDisplayedScrollingRowIndex; }
            catch (Exception) { firstRow = 0; }
            if (firstRow < 0) firstRow = 0;

            bool same = (bitGrid.Rows.Count == segs.Count);
            if (!same)
            {
                bitGrid.Rows.Clear();
                for (int i = 0; i < segs.Count; i++) bitGrid.Rows.Add("", "", "");
            }
            // 只改单元格内容、不重建行，滚动位置不会被拉回顶部
            for (int i = 0; i < segs.Count; i++)
            {
                BitSeg g = segs[i];
                // 位号用「1」「14~29」这种写法，避免被误看成标号；值一律十进制
                string bits = g.First == g.Last
                    ? g.First.ToString()
                    : g.First + "~" + g.Last;
                string val = g.Val.ToString();
                DataGridViewRow row = bitGrid.Rows[i];
                if ((row.Cells[0].Value as string) != bits) row.Cells[0].Value = bits;
                if ((row.Cells[1].Value as string) != g.Name) row.Cells[1].Value = g.Name;
                if ((row.Cells[2].Value as string) != val) row.Cells[2].Value = val;
            }
            if (!same && firstRow > 0 && bitGrid.Rows.Count > 0)
            {
                try
                {
                    bitGrid.FirstDisplayedScrollingRowIndex = Math.Min(firstRow, bitGrid.Rows.Count - 1);
                }
                catch (Exception) { }
            }
        }

        private sealed class BitSeg
        {
            public int First, Last;
            public string Name;
            public long Val;      // 段内位值，First 为最低位
        }

        // 相邻同名位合并；「备用」「—」这类无名位合并成一段，值为高位在前的位串
        private static List<BitSeg> GroupBits(ArincSignal s)
        {
            // 32 位描述全都一样时（协议表里这类字只写了「标号」之类），当作没有意义的名字，统一按「备用」
            bool uniform = true;
            string first = BitName(s, 1);
            for (int b = 2; b <= 32; b++)
                if (BitName(s, b) != first) { uniform = false; break; }

            List<BitSeg> gs = new List<BitSeg>();
            for (int b = 1; b <= 32; b++)
            {
                string nm = uniform ? "备用" : BitName(s, b);
                BitSeg last = gs.Count > 0 ? gs[gs.Count - 1] : null;
                bool one = (BitVal(s, b) == "1");
                if (last != null && last.Name == nm)
                {
                    last.Last = b;
                    if (one) last.Val |= 1L << (b - last.First);
                }
                else
                {
                    BitSeg g = new BitSeg();
                    g.First = b;
                    g.Last = b;
                    g.Name = nm;
                    g.Val = one ? 1 : 0;
                    gs.Add(g);
                }
            }
            return gs;
        }

        private void HoldBits()
        {
            bitHold = true;
            if (bitTitle != null) bitTitle.Text = bitBase + "  （已暂停刷新，点选标号恢复）";
        }

        private static string BitText(int b) { return b.ToString(); }

        private static string BitName(ArincSignal s, int b)
        {
            string t = s.Bits[b];
            // 未定义 / 只写了 0-1 缺省值的位，统一叫「备用」
            if (string.IsNullOrEmpty(t)) return "备用";
            bool digits = true;
            for (int i = 0; i < t.Length; i++)
                if (t[i] < '0' || t[i] > '9') { digits = false; break; }
            if (digits) return "备用";
            // 协议表里这些字只把表头词抄到了位说明里，不算名称
            if (t == "标号" || t == "名称" || t == "信号名称" || t == "参数值" ||
                t == "单位" || t == "位" || t == "值" || t == "字段") return "备用";
            return t;
        }

        // ARINC429 位号 1 起算，bit1 为最低位
        private static string BitVal(ArincSignal s, int b)
        {
            return ((s.RawWord >> (b - 1)) & 1) != 0 ? "1" : "0";
        }

        private static string Unit(string u)
        {
            if (string.IsNullOrEmpty(u) || u == "/") return "";
            return u;
        }

        private static string Fmt(double v)
        {
            if (Math.Abs(v) >= 1000) return v.ToString("0");
            if (Math.Abs(v) >= 10) return v.ToString("0.00");
            return v.ToString("0.000");
        }

        // ---------------- 刷新 ----------------
        public void RefreshValues()
        {
            if (builtOld != Old429.IsActive) Rebuild();   // 协议切换（新协议↔老 429-88）后重填列表
            if (Old429.IsActive && snBox != null)
            {
                string snNow = "x " + Old429State.CardSN.ToString("X8");
                if (snBox.Text != snNow) snBox.Text = snNow;
            }
            if (VarBus.TotalVersion == lastVersion) return;
            lastVersion = VarBus.TotalVersion;

            RefreshGrid(list);
            RefreshGrid(txList);
            bool on;
            if (Old429.IsActive)
            {
                on = Old429State.WorkStatus;
                SyncOldUi();
            }
            else
            {
                on = !App.SimulateMode || ProtocolRepo.Signals.Count > 0;
            }
            ledState.BackColor = on ? Ui.FpLedOn : Ui.FpLedOff;

            // 选中标号的位值跟着刷新（原始字每次收到都会变）；解析表被用户滚动/点击过就先不动它
            if (bitHold && bitTitle != null)
            {
                bitTitle.Text = bitBase + "  （已暂停刷新，点选标号恢复）";
            }
            else if (!bitHold)
            {
                ShowBits(SelectedSignal());
            }
            AppendLog();
        }

        private static void RefreshGrid(DataGridView g)
        {
            if (g == null) return;
            foreach (DataGridViewRow row in g.Rows)
            {
                ArincSignal s = row.Tag as ArincSignal;
                if (s == null) continue;
                if (s.OldTable)
                {
                    string sd = s.SsdText ?? "";
                    if (row.Cells[2].Value as string != sd) row.Cells[2].Value = sd;
                }
                string v = ValText(s);
                if (row.Cells[3].Value as string != v) row.Cells[3].Value = v;
                string ss = s.SsmText;
                if (row.Cells[5].Value as string != ss) row.Cells[5].Value = ss;
                // SSM 非「正常」的行标红，便于一眼看出异常字
                Color want = s.SSM == 3 ? Color.Black : Color.Red;
                if (row.DefaultCellStyle.ForeColor != want) row.DefaultCellStyle.ForeColor = want;
            }
        }

        // 通讯日志：接收/发送各自一份，收到一帧（Version 变化）追加一行，节流刷新
        private void AppendLog()
        {
            CollectLog("RX", rxLines);
            CollectLog("TX", txLines);
            PruneLog(rxLines);
            PruneLog(txLines);
            if (!logDirty) return;
            if ((DateTime.Now - lastLogFlush).TotalMilliseconds < 300) return;
            lastLogFlush = DateTime.Now;
            logDirty = false;
            FlushLog(rxLines, rxLog);
            FlushLog(txLines, txLog);
        }

        private sealed class LogLine
        {
            public DateTime T;
            public string Text;
        }

        private void CollectLog(string dir, List<LogLine> lines)
        {
            if (Old429.IsActive)
            {
                List<Old429Row> rows = dir == "RX" ? Old429State.RxRows : Old429State.TxRows;
                for (int i = 0; i < rows.Count; i++) CollectLogOne(rows[i].Sig, dir, lines);
                return;
            }
            foreach (ArincSignal s in ProtocolRepo.Signals) CollectLogOne(s, dir, lines);
        }

        private void CollectLogOne(ArincSignal s, string dir, List<LogLine> lines)
        {
            if (s.Direction != dir) return;
            long old;
            bool has = lastVer.TryGetValue(s, out old);
            if (has && old == s.Version) return;
            lastVer[s] = s.Version;
            if (!has) return;
            string unit = Unit(s.Unit);
            LogLine ln = new LogLine();
            ln.T = DateTime.Now;
            ln.Text = "[" + ln.T.ToString("HH:mm:ss.fff") + "] "
                + GridLabel(s) + "  " + s.Name + " = " + ValText(s)
                + (unit.Length > 0 ? " " + unit : "")
                + "  SSM " + s.SsmText
                + "  0x" + s.RawWord.ToString("X8");
            lines.Add(ln);
            logDirty = true;
        }

        // 只保留最近一分钟的日志，更早的自动清掉
        private static void PruneLog(List<LogLine> lines)
        {
            DateTime cut = DateTime.Now.AddSeconds(-60);
            int n = 0;
            while (n < lines.Count && lines[n].T < cut) n++;
            if (n > 0) lines.RemoveRange(0, n);
            while (lines.Count > 400) lines.RemoveAt(0);
        }

        private static void FlushLog(List<LogLine> lines, TextBox box)
        {
            if (box == null) return;
            List<string> txt = new List<string>();
            for (int i = 0; i < lines.Count; i++) txt.Add(lines[i].Text);
            string text = string.Join("\r\n", txt.ToArray());
            if (box.Text == text) return;

            bool atBottom = IsAtBottom(box);
            int keepLine = 0;
            try { keepLine = box.GetLineFromCharIndex(box.SelectionStart); }
            catch (Exception) { keepLine = 0; }

            box.Text = text;
            if (atBottom)
            {
                box.SelectionStart = text.Length;
                box.ScrollToCaret();
            }
            else
            {
                // 用户自己往上翻过，就把视图停回原来那一行，不要跳回顶部
                int maxLine = Math.Max(0, box.Lines.Length - 1);
                int idx = box.GetFirstCharIndexFromLine(Math.Min(keepLine, maxLine));
                if (idx >= 0) { box.SelectionStart = idx; box.ScrollToCaret(); }
            }
        }

        // 视图是否已经贴在最后一行（贴底才自动跟随，否则保持用户当前滚动位置）
        private static bool IsAtBottom(TextBox b)
        {
            if (b == null || b.TextLength == 0) return true;
            Point p = new Point(2, Math.Max(2, b.ClientSize.Height - 4));
            int idx = b.GetCharIndexFromPosition(p);
            return idx >= b.TextLength - 4;
        }
    }
}
