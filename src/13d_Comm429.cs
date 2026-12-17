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
        private TextBox commLog;
        private Label bitTitle, logTitle;
        private readonly List<string> logLines = new List<string>();
        private readonly Dictionary<ArincSignal, long> lastVer = new Dictionary<ArincSignal, long>();
        private DateTime lastLogFlush = DateTime.MinValue;
        private bool logDirty;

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

            // ---- 右：接收列表框（随面板宽度、高度伸缩） ----
            rxCap = Ui.Label("接收", 391, 44, 60, Ui.LabelH);
            this.Controls.Add(rxCap);
            list = new DataGridView();
            list.Location = new Point(391, 70);
            list.Size = new Size(765, 840);
            list.ReadOnly = true;
            list.AllowUserToAddRows = false;
            list.AllowUserToDeleteRows = false;
            list.AllowUserToResizeRows = false;
            list.MultiSelect = false;
            list.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            list.RowHeadersVisible = true;
            list.RowHeadersWidth = 51;
            list.RowHeadersWidthSizeMode = DataGridViewRowHeadersWidthSizeMode.DisableResizing;
            list.RowTemplate.Height = 28;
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
            list.SelectionChanged += delegate { ShowBits(SelectedSignal()); };
            this.Controls.Add(list);

            // ---- 下方左：选中标号的 32 位解析（位号 / 位含义 / 该位当前值） ----
            bitTitle = Ui.Label("选中标号的 32 位解析", 391, 0, 460, Ui.LabelH);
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
            bitGrid.RowTemplate.Height = 24;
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
            bitGrid.Columns.Add("b1", "位");
            bitGrid.Columns.Add("n1", "位含义");
            bitGrid.Columns.Add("v1", "值");
            bitGrid.Columns.Add("b2", "位");
            bitGrid.Columns.Add("n2", "位含义");
            bitGrid.Columns.Add("v2", "值");
            int[] bw = { 42, 190, 44, 42, 190, 44 };
            for (int i = 0; i < bw.Length; i++) bitGrid.Columns[i].Width = bw[i];
            this.Controls.Add(bitGrid);

            // ---- 下方右：通讯日志（收到什么信号就一直往下刷） ----
            logTitle = Ui.Label("通讯日志", 0, 0, 100, Ui.LabelH);
            logTitle.ForeColor = Ui.Nav;
            logTitle.Font = Ui.FB;
            this.Controls.Add(logTitle);
            commLog = new TextBox();
            commLog.Multiline = true;
            commLog.ScrollBars = ScrollBars.Both;
            commLog.WordWrap = false;
            commLog.ReadOnly = true;
            commLog.BackColor = Color.White;
            commLog.ForeColor = Ui.Text;
            commLog.Font = Ui.FS;
            this.Controls.Add(commLog);

            Rebuild();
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
            if (snCap != null) snCap.Left = w - 286;
            if (snBox != null) snBox.Left = w - 250;
            if (wsCap != null) wsCap.Left = w - 96;
            if (ledState != null) ledState.Left = w - 26;

            if (page != null) page.Height = Math.Max(120, h - 73 - 14);

            // 右侧分三段：接收列表（上）+ 32 位解析（左下）+ 通讯日志（右下）
            int lx = 391;
            int lw = Math.Max(420, w - lx - 24);
            int topH = Math.Max(200, (int)((h - 120) * 0.55));
            list.SetBounds(lx, 70, lw, topH);

            int by = 70 + topH + 30;                       // 底部区顶（留一行标题）
            int bh = Math.Max(120, h - by - 14);
            int bitW = Math.Max(320, lw * 56 / 100);
            if (bitTitle != null) bitTitle.SetBounds(lx, by - 26, 460, Ui.LabelH);
            if (bitGrid != null) bitGrid.SetBounds(lx, by, bitW, bh);
            if (logTitle != null) logTitle.SetBounds(lx + bitW + 12, by - 26, 100, Ui.LabelH);
            if (commLog != null) commLog.SetBounds(lx + bitW + 12, by, Math.Max(200, lw - bitW - 12), bh);

            // 名称列最多 430，剩下的宽度按比例分给 SSD / 参数值 / 单位 / SSM，避免某一列被拉得特别空
            int total = list.Width - list.RowHeadersWidth - 22;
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
            list.Columns[0].Width = idxW;
            list.Columns[1].Width = nameW;
            list.Columns[2].Width = ssdW;
            list.Columns[3].Width = valW;
            list.Columns[4].Width = unitW;
            list.Columns[5].Width = ssmW;
            Invalidate(true);
        }

        // ---------------- 左侧 8 个发送参数分组 ----------------
        // 行距按 24px（文字 22px 行高 + 2px 间隙）重排，原来 22px 行距会让名称与下一行数值框相压
        private void BuildSendGroups(Control page)
        {
            // 1. 飞机发送给APU的数据（原图多出的一行「环控引气流量」与第二行重名，已去掉）
            Panel g1 = Group(page, "飞机发送给APU的数据", 16, 1, 308, 182);
            SendRow(g1, "环控引气需求", "kg/h", 24);
            SendRow(g1, "环控引气流量", "kg/h", 50);
            SendRow(g1, "大气总温", "℃", 76);
            SendRow(g1, "气压高度", "m", 102);
            SendRow(g1, "马赫数", "", 128);
            SendRow(g1, "校准空速", "", 154);

            // 2. 飞机状态与APSC故障字
            Panel g2 = Group(page, "飞机状态与APSC故障字", 16, 191, 308, 160);
            LedRow(g2, "ARINC429通讯丢失", 24);
            LedRow(g2, "ARINC429A通讯丢失", 52);
            LedRow(g2, "ARINC429B通讯丢失", 80);
            g2.Controls.Add(Ui.Label("空中/地面", 14, 108, 90, Ui.LabelH));
            ComboBox air = Ui.Combo(new string[] { "空中", "地面" }, 14, 132, 140, 22);
            g2.Controls.Add(air);

            // 3. 飞机操作命令字1APUCMD
            Panel g3 = Group(page, "飞机操作命令字1APUCMD", 16, 359, 308, 82);
            LedRow(g3, "引气调节阀", 26);
            LedRow(g3, "紧急停车", 54);

            // 4. 年月日
            Panel g4 = Group(page, "年月日", 16, 449, 308, 74);
            g4.Controls.Add(Ui.Label("年", 24, 18, 30, Ui.LabelH));
            g4.Controls.Add(Ui.Label("月", 86, 18, 30, Ui.LabelH));
            g4.Controls.Add(Ui.Label("日", 148, 18, 30, Ui.LabelH));
            g4.Controls.Add(Spin(14, 42));
            g4.Controls.Add(Spin(76, 42));
            g4.Controls.Add(Spin(138, 42));

            // 5. 时分秒
            Panel g5 = Group(page, "时分秒", 16, 531, 308, 74);
            g5.Controls.Add(Ui.Label("时", 24, 18, 30, Ui.LabelH));
            g5.Controls.Add(Ui.Label("分", 86, 18, 30, Ui.LabelH));
            g5.Controls.Add(Ui.Label("秒", 148, 18, 30, Ui.LabelH));
            g5.Controls.Add(Spin(14, 42));
            g5.Controls.Add(Spin(76, 42));
            g5.Controls.Add(Spin(138, 42));

            // 6. 其他参数（三行：名称在上、下拉在下）
            Panel g6 = Group(page, "其他参数", 16, 613, 308, 172);
            g6.Controls.Add(Ui.Label("SSD", 14, 16, 60, Ui.LabelH));
            g6.Controls.Add(Ui.Combo(new string[] { "ARINC429A", "ARINC429B" }, 14, 40, 170, 22));
            g6.Controls.Add(Ui.Label("SSM", 14, 66, 60, Ui.LabelH));
            g6.Controls.Add(Ui.Combo(new string[] { "正常", "故障", "无效", "测试" }, 14, 90, 170, 22));
            g6.Controls.Add(Ui.Label("校验位", 14, 116, 70, Ui.LabelH));
            g6.Controls.Add(Ui.Combo(new string[] { "奇校验", "偶校验" }, 14, 140, 170, 22));

            // 7. 板卡参数（三个微调框 + 名称）
            Panel g7 = Group(page, "板卡参数", 16, 793, 308, 104);
            g7.Controls.Add(Spin(14, 22));
            g7.Controls.Add(Ui.Label("发送通道", 88, 24, 160, Ui.LabelH));
            g7.Controls.Add(Spin(14, 50));
            g7.Controls.Add(Ui.Label("接收通道", 88, 52, 160, Ui.LabelH));
            g7.Controls.Add(Spin(14, 78));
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
        private void SendRow(Control host, string name, string unit, int y)
        {
            host.Controls.Add(Box(unit.Length == 0 ? "0" : "0 " + unit, 10, y, 120, 22));
            host.Controls.Add(Ui.Label(name, 138, y, 162, 22));
        }

        // 一行箭头指示灯 + 名称
        private void LedRow(Control host, string name, int y)
        {
            LedButton led = new LedButton();
            led.Location = new Point(10, y);
            led.Size = new Size(26, 20);
            led.Text = "";
            led.BackColor = Ui.FpLedOff;
            led.TabStop = false;
            host.Controls.Add(led);
            host.Controls.Add(Ui.Label(name, 44, y, 254, 22));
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
            if (list == null) return;
            list.Rows.Clear();
            List<ArincSignal> rx = new List<ArincSignal>();
            foreach (ArincSignal s in ProtocolRepo.Signals)
                if (s.Direction == "RX") rx.Add(s);
            rx.Sort(delegate(ArincSignal a, ArincSignal b) { return a.Label.CompareTo(b.Label); });
            int n = 0;
            foreach (ArincSignal s in rx)
            {
                // 参考图 SSD 列统一为 ARINC429A（列宽 51，显示为「ARINC4」）
                int i = list.Rows.Add(s.LabelOct, s.Name, "ARINC429A", Fmt(s.Value),
                    Unit(s.Unit), s.SsmText);
                list.Rows[i].Tag = s;
                list.Rows[i].HeaderCell.Value = (i + 1).ToString();
                n++;
            }
            status.Text = "接收 " + n + " 条（RX " + ProtocolRepo.CountRx +
                " / TX " + ProtocolRepo.CountTx + "）";
            if (list.Rows.Count > 0) list.Rows[0].Selected = true;
            ShowBits(SelectedSignal());
        }

        private ArincSignal SelectedSignal()
        {
            if (list == null || list.SelectedRows.Count == 0) return null;
            return list.SelectedRows[0].Tag as ArincSignal;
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
                bitTitle.Text = "标号 " + s.LabelOct + "  " + s.Name + "    WORD 0x" + s.RawWord.ToString("X8");
            for (int i = 0; i < 16; i++)
            {
                int b1 = i + 1, b2 = i + 17;
                bitGrid.Rows.Add(BitText(b1), BitName(s, b1), BitVal(s, b1),
                                 BitText(b2), BitName(s, b2), BitVal(s, b2));
            }
        }

        private static string BitText(int b) { return b.ToString("00"); }

        private static string BitName(ArincSignal s, int b)
        {
            string t = s.Bits[b];
            if (string.IsNullOrEmpty(t)) return "—";
            // 协议表里有些位只写了 0/1（缺省值），不是位名称，标为「备用」更直观
            bool digits = true;
            for (int i = 0; i < t.Length; i++)
                if (t[i] < '0' || t[i] > '9') { digits = false; break; }
            return digits ? "备用" : t;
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
            if (VarBus.TotalVersion == lastVersion) return;
            lastVersion = VarBus.TotalVersion;

            foreach (DataGridViewRow row in list.Rows)
            {
                ArincSignal s = row.Tag as ArincSignal;
                if (s == null) continue;
                string v = Fmt(s.Value);
                if (row.Cells[3].Value as string != v) row.Cells[3].Value = v;
                string ss = s.SsmText;
                if (row.Cells[5].Value as string != ss) row.Cells[5].Value = ss;
                // SSM 非「正常」的行标红，便于一眼看出异常字
                Color want = s.SSM == 3 ? Color.Black : Color.Red;
                if (row.DefaultCellStyle.ForeColor != want) row.DefaultCellStyle.ForeColor = want;
            }
            bool on = !App.SimulateMode || ProtocolRepo.Signals.Count > 0;
            ledState.BackColor = on ? Ui.FpLedOn : Ui.FpLedOff;

            // 选中标号的位值跟着刷新（钢板原始字每次收到都会变）
            ShowBits(SelectedSignal());
            AppendLog();
        }

        // 通讯日志：RX 信号每收到一帧（Version 变化）追加一行，节流刷新
        private void AppendLog()
        {
            foreach (ArincSignal s in ProtocolRepo.Signals)
            {
                if (s.Direction != "RX") continue;
                long old;
                bool has = lastVer.TryGetValue(s, out old);
                if (has && old == s.Version) continue;
                lastVer[s] = s.Version;
                if (!has) continue;
                string unit = Unit(s.Unit);
                logLines.Add("[" + DateTime.Now.ToString("HH:mm:ss.fff") + "] "
                    + s.LabelOct + "  " + s.Name + " = " + Fmt(s.Value)
                    + (unit.Length > 0 ? " " + unit : "")
                    + "   SSM " + s.SsmText
                    + "   WORD 0x" + s.RawWord.ToString("X8"));
                logDirty = true;
            }
            while (logLines.Count > 400) logLines.RemoveAt(0);
            if (!logDirty || commLog == null) return;
            if ((DateTime.Now - lastLogFlush).TotalMilliseconds < 300) return;
            lastLogFlush = DateTime.Now;
            logDirty = false;
            commLog.Text = string.Join("\r\n", logLines.ToArray());
            commLog.SelectionStart = commLog.Text.Length;
            commLog.ScrollToCaret();
        }
    }
}
