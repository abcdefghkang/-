using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace ProductCtrl
{
    // ============================================================
    // 统一通讯界面：八条链路 + 链路状态总览 + 自检，全部集中于此
    //   RIU4B / RIU4C / ARINC429 / 下位机TCP / 电源 / 光盾 / 起动电机 / 共享变量
    //   每路上=可编辑配置(通讯调试下沉到此)+中=实时解析+下=日志
    //   429 页直接嵌入现有 Comm429FaithfulPanel（不重写）
    //   「链路状态总览」页整合了原独立 CoreWindow 的全部内容：
    //     链路状态表 / 产品上行数据 / 429 信号 / 趋势曲线 / 通讯日志 / 运行日志
    // ============================================================
    public sealed class CommCenterForm : Form
    {
        private TabControl tabs;
        private System.Windows.Forms.Timer timer;
        private long lastLogLen = -1;

        private Label[] states = new Label[7];
        private DataGridView[] grids = new DataGridView[7];
        private TextBox[] logs = new TextBox[7];
        private Dictionary<Control, string> editKeys;      // TextBox -> 参数 key
        private Dictionary<string, TextBox> editBoxes;     // key -> TextBox（全部页）
        private TextBox shieldLeftBox, shieldRightBox;     // 光盾 ATS 电流写入输入

        private DataGridView overviewGrid;
        private Label overviewHead;
        private TabControl overviewTabs;
        private TextBox overviewLog;
        private readonly DataGridView gvProduct = new DataGridView();
        private readonly DataGridView gv429 = new DataGridView();
        private readonly TrendPanel trend = new TrendPanel();
        private readonly TextBox txtLog = new TextBox();
        private readonly List<RiuField> productFields = new List<RiuField>();
        private readonly List<ArincSignal> sig429 = new List<ArincSignal>();
        private readonly Font overviewStateFont = new Font("微软雅黑", 10F, FontStyle.Bold);
        private string overviewProtocol = "";
        private string logPath = "";
        private DateTime lastOverviewLog = DateTime.MinValue;
        private int overviewTick;
        private TextBox selfTestReport;
        private Label selfTestHint;
        private Panel banner;
        private Label bannerTitle, bannerDetail;
        private Button btnReconnect;
        private bool reconnecting;
        public int StartTab = 0;   // 供界面核对直接定位到指定页（如链路状态总览页）

        private const int P_RIU4B = 0, P_RIU4C = 1, P_429 = 2, P_TCP = 3, P_POWER = 4, P_SHIELD = 5;
        private const int P_MOTOR = 6, P_SV = 7;
        private const int P_OVERVIEW = 8, P_SELFTEST = 9;

        public CommCenterForm()
        {
            Text = "通讯界面 · 八条链路 / 链路状态总览 / 自检";
            // 按 1920×1080 设计、100% 不缩放；高度扣掉 40px 任务栏 = 1040，贴工作区左上角。
            // 与主窗体 FaithfulMainForm 同一基准，内容用 Dock/百分比自适应铺满。
            AutoScaleMode = AutoScaleMode.None;
            StartPosition = FormStartPosition.Manual;
            Location = Screen.PrimaryScreen.WorkingArea.Location;
            ClientSize = new Size(Ui.DESIGN_W, Ui.CONTENT_H);
            MinimumSize = new Size(1280, 720);
            BackColor = Ui.Face;
            Font = Ui.F;

            editKeys = new Dictionary<Control, string>();
            editBoxes = new Dictionary<string, TextBox>();

            tabs = new TabControl();
            tabs.Dock = DockStyle.Fill;
            tabs.Font = Ui.F;
            tabs.Controls.Add(BuildLinkPage("RIU4B（产品422·B）", P_RIU4B));
            tabs.Controls.Add(BuildLinkPage("RIU4C（产品422·C）", P_RIU4C));
            tabs.Controls.Add(Build429Page());
            tabs.Controls.Add(BuildLinkPage("下位机TCP（PXI采集）", P_TCP));
            tabs.Controls.Add(BuildLinkPage("程控电源（TDK）", P_POWER));
            tabs.Controls.Add(BuildLinkPage("光盾（Modbus）", P_SHIELD));
            tabs.Controls.Add(BuildLinkPage("起动电机（变频器）", P_MOTOR));
            tabs.Controls.Add(BuildLinkPage("共享变量（PSP）", P_SV));
            tabs.Controls.Add(BuildOverviewPage());
            tabs.Controls.Add(BuildSelfTestPage());
            Controls.Add(tabs);
            Controls.Add(BuildBanner());

            timer = new System.Windows.Forms.Timer();
            timer.Interval = 300;
            timer.Tick += delegate { RefreshAll(); };
            Load += delegate
            {
                LoadParams();
                if (StartTab > 0 && StartTab < tabs.TabPages.Count) tabs.SelectedIndex = StartTab;
                RefreshAll();
                timer.Start();
                // 单独打开通讯界面（无主窗体后台采集）时自动启动后台采集与初始化
                if (!CommHub.Started && !CommHub.Opening) CommHub.StartBackground();
            };
            FormClosed += delegate { timer.Stop(); timer.Dispose(); };
        }

        // ---------- 429：上方配置条（可编辑）+ 下方嵌入现成界面 ----------
        private TabPage Build429Page()
        {
            TabPage page = new TabPage("ARINC429（飞机侧）");
            page.BackColor = Ui.Face;
            page.Padding = new Padding(2);

            // 根布局必须设 100% 列宽：否则 TableLayoutPanel 按内容首选宽度（429 面板 1920）
            // 把列撑到 1920，超出 TabPage 可用宽（1908）→ 右侧「工作状态」和指示灯被裁掉 12px。
            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.ColumnCount = 1;
            root.RowCount = 2;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 88F));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            page.Controls.Add(root);

            GroupBox cfgBox = new GroupBox();
            cfgBox.Text = "429 通道配置（改后点「应用并重开通道」）　板卡 AEC429_PCI_88S3";
            cfgBox.Dock = DockStyle.Fill;
            cfgBox.Font = Ui.F;
            cfgBox.ForeColor = Ui.Nav;
            cfgBox.BackColor = Ui.Face;
            cfgBox.Padding = new Padding(8, 2, 8, 2);
            TableLayoutPanel f = new TableLayoutPanel();
            f.Dock = DockStyle.Left;
            f.Width = 860;
            f.ColumnCount = 2;
            f.RowCount = 0;
            for (int ci = 0; ci < 2; ci++) f.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            AddParamFields(f, P_429);
            cfgBox.Controls.Add(f);
            Button apply = MakeButton("应用并重开通道", 880, 18);
            apply.Click += delegate { ApplyParams(); };
            cfgBox.Controls.Add(apply);
            Button reset = MakeButton("恢复默认", 1032, 18);
            reset.Click += delegate { ResetParams(); };
            cfgBox.Controls.Add(reset);
            root.Controls.Add(cfgBox, 0, 0);

            Comm429FaithfulPanel p = new Comm429FaithfulPanel();
            p.Dock = DockStyle.Fill;
            root.Controls.Add(p, 0, 1);
            return page;
        }

        // ---------- 各路页：上配置 / 中解析 / 下日志 ----------
        private TabPage BuildLinkPage(string title, int idx)
        {
            TabPage page = new TabPage(title);
            page.BackColor = Ui.Face;
            page.Padding = new Padding(8);
            int slot = SlotOf(idx);

            // 配置区高度按参数行数自适应：RIU 两页10项(5行)高些，其余2~4项矮些，避免上方空旷
            int cfgH = (idx == P_RIU4B || idx == P_RIU4C) ? 186 : 112;

            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.RowCount = 3;
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, cfgH));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 58F));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 42F));
            page.Controls.Add(root);

            // 上：配置（可编辑参数 + 状态 + 应用按钮）
            GroupBox cfgBox = new GroupBox();
            cfgBox.Text = "通讯配置（可编辑，改后点「应用并重开通道」）";
            cfgBox.Dock = DockStyle.Fill;
            cfgBox.Font = Ui.F;
            cfgBox.ForeColor = Ui.Nav;
            cfgBox.BackColor = Ui.Face;
            cfgBox.Padding = new Padding(8, 4, 8, 4);

            // 参数区固定列宽（两列各 420，靠左紧凑），不再按百分比拉满整屏；
            // 右侧状态/按钮紧跟其后，TCP/电源这种只有 2 项的页也不会显得空旷。
            TableLayoutPanel cfgRoot = new TableLayoutPanel();
            cfgRoot.Dock = DockStyle.Fill;
            cfgRoot.ColumnCount = 2;
            cfgRoot.RowCount = 1;
            cfgRoot.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 860F));
            cfgRoot.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            cfgRoot.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            TableLayoutPanel fields = new TableLayoutPanel();
            fields.Dock = DockStyle.Fill;
            fields.ColumnCount = 2;
            fields.RowCount = 0;
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 420F));
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 420F));
            AddParamFields(fields, idx);
            cfgRoot.Controls.Add(fields, 0, 0);

            Panel rightPanel = new Panel();
            rightPanel.Dock = DockStyle.Fill;
            // 按钮行在上，状态文字在下（原来两者都在 y=0，状态第一行被按钮盖住）
            Panel btnBar = new Panel();
            btnBar.Dock = DockStyle.Top;
            btnBar.Height = 30;
            Button apply = MakeButton("应用并重开通道", 0, 1);
            apply.Click += delegate { ApplyParams(); };
            Button reset = MakeButton("恢复默认", 152, 1);
            reset.Click += delegate { ResetParams(); };
            btnBar.Controls.Add(apply);
            btnBar.Controls.Add(reset);
            if (idx == P_SHIELD)
            {
                // 原 产品参数监控.vi：左/右 ATS 力矩马达电流 → 光盾控制组包 → 0x10 写寄存器 1
                Label lc = new Label(); lc.Text = "左mA"; lc.SetBounds(258, 6, 40, 20); lc.Font = Ui.FS; lc.ForeColor = Ui.Text;
                shieldLeftBox = new TextBox(); shieldLeftBox.SetBounds(298, 3, 56, 23);
                Label rc = new Label(); rc.Text = "右mA"; rc.SetBounds(466, 6, 40, 20); rc.Font = Ui.FS; rc.ForeColor = Ui.Text;
                shieldRightBox = new TextBox(); shieldRightBox.SetBounds(506, 3, 56, 23);
                TextBox lb = shieldLeftBox, rb = shieldRightBox;
                Button wl = MakeButton("写左ATS", 358, 1);
                wl.Click += delegate { ShieldWriteFromBox(lb, true); };
                Button wr = MakeButton("写右ATS", 566, 1);
                wr.Click += delegate { ShieldWriteFromBox(rb, false); };
                btnBar.Controls.Add(lc); btnBar.Controls.Add(shieldLeftBox); btnBar.Controls.Add(wl);
                btnBar.Controls.Add(rc); btnBar.Controls.Add(shieldRightBox); btnBar.Controls.Add(wr);
            }
            if (idx == P_MOTOR)
            {
                // 原 起动电机启停控制.vi：0x6000 写 1 起动 / 5 停车
                Button ws = MakeButton("起动电机", 304, 1);
                ws.Click += delegate { MotorWrite(true); };
                Button wp = MakeButton("停车", 400, 1);
                wp.Click += delegate { MotorWrite(false); };
                btnBar.Controls.Add(ws); btnBar.Controls.Add(wp);
            }
            // 先加 Fill 状态、后加 Top 按钮条：Dock 按 z-order 逆序排，按钮条先占顶部 30px
            states[slot] = new Label();
            states[slot].Dock = DockStyle.Fill;
            states[slot].Font = Ui.FS;
            states[slot].ForeColor = Ui.Text;
            states[slot].UseCompatibleTextRendering = false;
            rightPanel.Controls.Add(states[slot]);
            rightPanel.Controls.Add(btnBar);
            cfgRoot.Controls.Add(rightPanel, 1, 0);

            cfgBox.Controls.Add(cfgRoot);
            root.Controls.Add(cfgBox, 0, 0);

            // 中：解析
            GroupBox parseBox = new GroupBox();
            parseBox.Text = "实时解析";
            parseBox.Dock = DockStyle.Fill;
            parseBox.Font = Ui.F;
            parseBox.ForeColor = Ui.Nav;
            parseBox.BackColor = Ui.Face;
            parseBox.Padding = new Padding(8, 6, 8, 6);
            grids[slot] = MakeGrid(idx);
            parseBox.Controls.Add(grids[slot]);
            root.Controls.Add(parseBox, 0, 1);

            // 下：日志
            GroupBox logBox = new GroupBox();
            logBox.Text = "运行日志";
            logBox.Dock = DockStyle.Fill;
            logBox.Font = Ui.F;
            logBox.ForeColor = Ui.Nav;
            logBox.BackColor = Ui.Face;
            logBox.Padding = new Padding(8, 6, 8, 6);
            logs[slot] = MakeLogBox();
            logBox.Controls.Add(logs[slot]);
            root.Controls.Add(logBox, 0, 2);

            return page;
        }

        private Button MakeButton(string text, int x, int y)
        {
            Button b = new Button();
            b.Text = text;
            b.SetBounds(x, y, text.Length > 6 ? 146 : 96, 28);
            b.Font = Ui.FS;
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderColor = Ui.Sh;
            b.BackColor = Color.FromArgb(233, 233, 233);
            b.ForeColor = Ui.Text;
            return b;
        }

        private TextBox MakeLogBox()
        {
            TextBox t = new TextBox();
            t.Dock = DockStyle.Fill;
            t.Multiline = true;
            t.ReadOnly = true;
            t.ScrollBars = ScrollBars.Vertical;
            t.Font = new Font("Consolas", 10f);
            t.BackColor = Color.White;
            t.ForeColor = Ui.Text;
            return t;
        }

        // 每路的可编辑参数项（标签|key）
        private void AddParamFields(TableLayoutPanel f, int idx)
        {
            string[] items;
            if (idx == P_RIU4B || idx == P_RIU4C)
            {
                string p = idx == P_RIU4B ? "riub" : "riuc";
                items = new string[] {
                    "串口号|" + p + ".com", "波特率|" + p + ".baud", "数据位|" + p + ".databits",
                    "校验(0无1奇2偶)|" + p + ".parity", "停止位|" + p + ".stop",
                    "接收MsgID|riu.rxmsgid", "接收帧长|riu.rxlen",
                    "发送MsgID|riu.txmsgid", "发送帧长|riu.txlen", "发送周期ms|riu.period" };
            }
            else if (idx == P_TCP) items = new string[] { "下位机IP|pxi.ip", "端口|pxi.port" };
            else if (idx == P_POWER) items = new string[] { "电源串口|power.com", "波特率|power.baud" };
            else if (idx == P_SHIELD) items = new string[] {
                "光盾串口|shield.com", "波特率|shield.baud", "从站地址|shield.slave",
                "寄存器基址|shield.regbase", "寄存器数量|shield.regcount" };
            else if (idx == P_MOTOR) items = new string[] {
                "电机串口|motor.com", "波特率|motor.baud", "校验(0无1奇2偶)|motor.parity",
                "停止位|motor.stop", "从站地址|motor.slave" };
            else if (idx == P_SV) items = new string[] { "PSP主机|sv.host" };
            else items = new string[] {
                "接收通道|a429.rxch", "发送通道|a429.txch", "发送周期|a429.period",
                "接收通道数|a429.rxcount", "发送通道数|a429.txcount" };

            int cols = Math.Max(1, f.ColumnCount);
            int rows = (items.Length + cols - 1) / cols;
            f.RowCount = rows;
            for (int r = 0; r < rows; r++) f.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
            Dictionary<string, string> defs = CommHub.DefaultValues();
            for (int i = 0; i < items.Length; i++)
            {
                string[] kv = items[i].Split('|');
                Panel row = new Panel();
                row.Dock = DockStyle.Fill;
                row.Margin = new Padding(2, 2, 6, 2);
                Label l = new Label();
                l.Text = kv[0]; l.SetBounds(0, 5, 118, 20);
                l.TextAlign = ContentAlignment.MiddleLeft;
                l.Font = Ui.FS; l.ForeColor = Ui.Text;
                TextBox tb = new TextBox();
                tb.SetBounds(120, 2, 120, 23);
                tb.Font = Ui.FS; tb.BorderStyle = BorderStyle.Fixed3D;
                tb.BackColor = Color.White; tb.ForeColor = Ui.Text;
                editKeys[tb] = kv[1];
                editBoxes[kv[1]] = tb;
                // 恢复"默认值"提示（原通讯调试窗有，下沉后不能丢）
                string dv;
                Label d = new Label();
                d.Text = "默认 " + (defs.TryGetValue(kv[1], out dv) ? dv : "-");
                d.SetBounds(244, 5, 140, 20);
                d.TextAlign = ContentAlignment.MiddleLeft;
                d.Font = Ui.FS; d.ForeColor = Ui.Sub;
                row.Controls.Add(l); row.Controls.Add(tb); row.Controls.Add(d);
                f.Controls.Add(row, i % cols, i / cols);
            }
        }

        private static int SlotOf(int pageIdx)
        {
            if (pageIdx == P_RIU4B) return 0;
            if (pageIdx == P_RIU4C) return 1;
            if (pageIdx == P_TCP) return 2;
            if (pageIdx == P_POWER) return 3;
            if (pageIdx == P_SHIELD) return 4;
            if (pageIdx == P_MOTOR) return 5;
            return 6; // SV
        }

        private DataGridView MakeGrid(int pageIdx)
        {
            DataGridView g = new DataGridView();
            g.Dock = DockStyle.Fill;
            g.ReadOnly = true;
            g.AllowUserToAddRows = false;
            g.RowHeadersVisible = false;
            g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            g.Font = new Font("微软雅黑", 10F);
            g.BackgroundColor = Color.White;
            g.GridColor = Ui.Line;
            g.RowTemplate.Height = 22;
            g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            g.ColumnHeadersHeight = 26;
            if (pageIdx == P_RIU4B || pageIdx == P_RIU4C)
            {
                g.Columns.Add("field", "信号名称"); g.Columns.Add("value", "值");
                g.Columns.Add("unit", "单位"); g.Columns.Add("src", "来源");
                g.Columns[0].FillWeight = 55; g.Columns[1].FillWeight = 20;
                g.Columns[2].FillWeight = 10; g.Columns[3].FillWeight = 15;
            }
            else if (pageIdx == P_TCP)
            {
                g.Columns.Add("type", "类型"); g.Columns.Add("name", "信号名称");
                g.Columns.Add("value", "工程值"); g.Columns.Add("unit", "单位"); g.Columns.Add("id", "信号ID");
                g.Columns[0].FillWeight = 8; g.Columns[1].FillWeight = 38; g.Columns[2].FillWeight = 18;
                g.Columns[3].FillWeight = 10; g.Columns[4].FillWeight = 26;
            }
            else if (pageIdx == P_POWER || pageIdx == P_MOTOR)
            {
                g.Columns.Add("item", "项目"); g.Columns.Add("value", "当前值");
                g.Columns.Add("set", "设定值"); g.Columns.Add("state", "状态");
                g.Columns[0].FillWeight = 35; g.Columns[1].FillWeight = 25;
                g.Columns[2].FillWeight = 25; g.Columns[3].FillWeight = 15;
            }
            else if (pageIdx == P_SV)
            {
                g.Columns.Add("name", "变量名称"); g.Columns.Add("value", "当前值");
                g.Columns.Add("type", "类型"); g.Columns.Add("url", "PSP 地址");
                g.Columns[0].FillWeight = 26; g.Columns[1].FillWeight = 20;
                g.Columns[2].FillWeight = 12; g.Columns[3].FillWeight = 42;
            }
            else if (pageIdx == P_SHIELD)
            {
                // 写入帧为长十六进制串，值列需更宽
                g.Columns.Add("reg", "寄存器 / 项目"); g.Columns.Add("value", "值"); g.Columns.Add("note", "说明");
                g.Columns[0].FillWeight = 28; g.Columns[1].FillWeight = 52; g.Columns[2].FillWeight = 20;
            }
            else
            {
                g.Columns.Add("reg", "寄存器"); g.Columns.Add("value", "值"); g.Columns.Add("note", "说明");
                g.Columns[0].FillWeight = 30; g.Columns[1].FillWeight = 25; g.Columns[2].FillWeight = 45;
            }
            return g;
        }

        // ---------- 链路状态总览页（整合原独立 CoreWindow 的全部内容） ----------
        // 上：协议/报文信息条 + 全链路状态表
        // 下：产品上行数据 / 429 信号 / 趋势曲线 / 通讯日志 / 运行日志
        private TabPage BuildOverviewPage()
        {
            TabPage page = new TabPage("链路状态总览");
            page.BackColor = Ui.Face;
            page.Padding = new Padding(8, 4, 8, 6);

            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.ColumnCount = 1;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            root.RowCount = 3;
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 46F));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 54F));
            page.Controls.Add(root);

            overviewHead = new Label();
            overviewHead.Dock = DockStyle.Fill;
            overviewHead.Font = Ui.FB;
            overviewHead.ForeColor = Ui.Nav;
            overviewHead.TextAlign = ContentAlignment.MiddleLeft;
            overviewHead.Padding = new Padding(4, 0, 0, 0);
            overviewHead.Text = "链路状态总览";
            root.Controls.Add(overviewHead, 0, 0);

            overviewGrid = new DataGridView();
            overviewGrid.Dock = DockStyle.Fill;
            overviewGrid.ReadOnly = true;
            overviewGrid.AllowUserToAddRows = false;
            overviewGrid.RowHeadersVisible = false;
            overviewGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            overviewGrid.Font = new Font("微软雅黑", 10F);
            overviewGrid.BackgroundColor = Color.White;
            overviewGrid.GridColor = Ui.Line;
            overviewGrid.RowTemplate.Height = 26;
            overviewGrid.ColumnHeadersHeight = 28;
            overviewGrid.Columns.Add("name", "链路");
            overviewGrid.Columns.Add("kind", "方式");
            overviewGrid.Columns.Add("endpoint", "参数(COM/IP)");
            overviewGrid.Columns.Add("state", "状态");
            overviewGrid.Columns.Add("rx", "收帧");
            overviewGrid.Columns.Add("tx", "发帧");
            overviewGrid.Columns.Add("err", "错帧");
            overviewGrid.Columns.Add("lost", "丢帧");
            overviewGrid.Columns.Add("detail", "错误/说明");
            int[] w = { 13, 8, 21, 9, 7, 7, 7, 7, 28 };
            for (int i = 0; i < w.Length; i++)
            {
                overviewGrid.Columns[i].FillWeight = w[i];
                overviewGrid.Columns[i].SortMode = DataGridViewColumnSortMode.NotSortable;
            }
            GroupBox tableBox = new GroupBox();
            tableBox.Text = "全链路状态（原 VI 全部通讯口）";
            tableBox.Dock = DockStyle.Fill;
            tableBox.Font = Ui.F;
            tableBox.ForeColor = Ui.Nav;
            tableBox.BackColor = Ui.Face;
            tableBox.Padding = new Padding(6, 4, 6, 6);
            tableBox.Controls.Add(overviewGrid);
            root.Controls.Add(tableBox, 0, 1);

            overviewTabs = new TabControl();
            overviewTabs.Dock = DockStyle.Fill;
            overviewTabs.Font = Ui.F;
            overviewLog = MakeLogBox();
            txtLog.Dock = DockStyle.Fill;
            txtLog.Multiline = true;
            txtLog.ReadOnly = true;
            txtLog.ScrollBars = ScrollBars.Both;
            txtLog.WordWrap = false;
            txtLog.Font = new Font("Consolas", 10f);
            txtLog.BackColor = Color.FromArgb(30, 32, 36);
            txtLog.ForeColor = Color.FromArgb(210, 214, 220);
            overviewTabs.Controls.Add(MakeOverviewSubPage("产品上行数据", gvProduct));
            overviewTabs.Controls.Add(MakeOverviewSubPage("429 信号", gv429));
            overviewTabs.Controls.Add(MakeOverviewSubPage("趋势曲线", trend));
            overviewTabs.Controls.Add(MakeOverviewSubPage("通讯日志", overviewLog));
            overviewTabs.Controls.Add(MakeOverviewSubPage("运行日志", txtLog));
            root.Controls.Add(overviewTabs, 0, 2);

            BuildOverviewTables();
            return page;
        }

        private static TabPage MakeOverviewSubPage(string title, Control content)
        {
            TabPage p = new TabPage(title);
            p.BackColor = Ui.Face;
            p.Padding = new Padding(4);
            content.Dock = DockStyle.Fill;
            p.Controls.Add(content);
            return p;
        }

        private void BuildOverviewTables()
        {
            gvProduct.ReadOnly = true;
            gvProduct.AllowUserToAddRows = false;
            gvProduct.RowHeadersVisible = false;
            gvProduct.BackgroundColor = Color.White;
            gvProduct.GridColor = Ui.Line;
            gvProduct.Font = new Font("微软雅黑", 9F);
            gvProduct.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            gvProduct.Columns.Add("sig", "信号");
            gvProduct.Columns.Add("val", "值");
            gvProduct.Columns.Add("unit", "单位");
            gvProduct.Columns.Add("type", "类型");
            gvProduct.Columns.Add("src", "来源");
            int[] pw = { 46, 22, 10, 10, 12 };
            for (int i = 0; i < pw.Length; i++) gvProduct.Columns[i].FillWeight = pw[i];

            gv429.ReadOnly = true;
            gv429.AllowUserToAddRows = false;
            gv429.RowHeadersVisible = false;
            gv429.BackgroundColor = Color.White;
            gv429.GridColor = Ui.Line;
            gv429.Font = new Font("微软雅黑", 9F);
            gv429.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            gv429.Columns.Add("dir", "方向");
            gv429.Columns.Add("label", "标号(OCT)");
            gv429.Columns.Add("name", "信号");
            gv429.Columns.Add("val", "值");
            gv429.Columns.Add("unit", "单位");
            gv429.Columns.Add("ssm", "SSM");
            int[] aw = { 10, 14, 44, 18, 8, 8 };
            for (int i = 0; i < aw.Length; i++) gv429.Columns[i].FillWeight = aw[i];

            trend.BackColor = Color.White;
            logPath = App.LogFilePath();
        }

        // ---------- 自检页 ----------
        private TabPage BuildSelfTestPage()
        {
            TabPage page = new TabPage("通讯自检");
            page.BackColor = Ui.Face;
            page.Padding = new Padding(8);
            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.RowCount = 2;
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            FlowLayoutPanel top = new FlowLayoutPanel();
            top.Dock = DockStyle.Fill;
            Button run = MakeButton("执行自检（20轮）", 0, 4);
            run.Width = 150;
            run.Font = Ui.FB;
            run.Click += delegate { RunSelfTest(); };
            selfTestHint = new Label();
            selfTestHint.Text = "逐通道打开/收发自检，结果同时写入 bin\\selftest.txt";
            selfTestHint.Font = Ui.FS;
            selfTestHint.ForeColor = Ui.Sub;
            selfTestHint.Padding = new Padding(8, 8, 0, 0);
            selfTestHint.AutoSize = true;
            top.Controls.Add(run); top.Controls.Add(selfTestHint);
            root.Controls.Add(top, 0, 0);
            selfTestReport = new TextBox();
            selfTestReport.Dock = DockStyle.Fill;
            selfTestReport.Multiline = true;
            selfTestReport.ReadOnly = true;
            selfTestReport.ScrollBars = ScrollBars.Both;
            selfTestReport.Font = new Font("Consolas", 10f);
            selfTestReport.BackColor = Color.White;
            selfTestReport.WordWrap = false;
            root.Controls.Add(selfTestReport, 0, 1);
            page.Controls.Add(root);
            return page;
        }

        // ---------- 顶部：通讯状态 + 「重新开始连接并正常通讯」 ----------
        private Panel BuildBanner()
        {
            banner = new Panel();
            banner.Dock = DockStyle.Top;
            banner.Height = 62;
            banner.BackColor = Color.FromArgb(245, 245, 245);
            banner.Padding = new Padding(8, 4, 8, 4);

            btnReconnect = new Button();
            btnReconnect.Text = "重新开始连接并正常通讯";
            btnReconnect.Dock = DockStyle.Right;
            btnReconnect.Width = 224;
            btnReconnect.Font = Ui.FB;
            btnReconnect.FlatStyle = FlatStyle.Flat;
            btnReconnect.FlatAppearance.BorderColor = Ui.Nav;
            btnReconnect.BackColor = Color.FromArgb(220, 232, 246);
            btnReconnect.ForeColor = Ui.Nav;
            btnReconnect.Click += delegate { ReconnectNow(); };

            Panel textPanel = new Panel();
            textPanel.Dock = DockStyle.Fill;
            bannerDetail = new Label();
            bannerDetail.Dock = DockStyle.Fill;
            bannerDetail.Font = Ui.FS;
            bannerDetail.TextAlign = ContentAlignment.MiddleLeft;
            bannerDetail.AutoEllipsis = true;
            bannerDetail.ForeColor = Ui.Sub;
            bannerTitle = new Label();
            bannerTitle.Dock = DockStyle.Top;
            bannerTitle.Height = 26;
            bannerTitle.Font = Ui.FB;
            bannerTitle.TextAlign = ContentAlignment.MiddleLeft;
            bannerTitle.AutoEllipsis = true;
            bannerTitle.ForeColor = Ui.Text;
            textPanel.Controls.Add(bannerDetail);
            textPanel.Controls.Add(bannerTitle);

            banner.Controls.Add(textPanel);
            banner.Controls.Add(btnReconnect);
            return banner;
        }

        private void RefreshBanner()
        {
            if (reconnecting || CommHub.Opening)
            {
                bannerTitle.Text = "正在初始化采集 / 重新连接…（后台执行，界面不卡顿）";
                bannerTitle.ForeColor = Ui.Nav;
                bannerDetail.Text = "按当前参数逐路打开 8 条通讯链路；成功的链路自动恢复采集";
                banner.BackColor = Color.FromArgb(238, 244, 252);
                btnReconnect.Enabled = false;
                return;
            }
            btnReconnect.Enabled = true;
            string ts = CommHub.LastInitTime == DateTime.MinValue ? "" : "（" + CommHub.LastInitTime.ToString("HH:mm:ss") + "）";
            int n = CommHub.FailedCount;
            if (n > 0)
            {
                banner.BackColor = Color.FromArgb(255, 238, 238);
                bannerTitle.ForeColor = Color.FromArgb(190, 30, 30);
                bannerTitle.Text = "通讯失败：" + n + "/" + CommHub.All.Length + " 路初始化或采集失败，已停止失败路采集" + ts;
                bannerDetail.ForeColor = Color.FromArgb(150, 30, 30);
                bannerDetail.Text = "失败链路：" + CommHub.FailedSummary() + "　→ 请检查设备/参数后点右侧按钮重新连接";
            }
            else if (!CommHub.Started && CommHub.LastInitTime == DateTime.MinValue)
            {
                banner.BackColor = Color.FromArgb(245, 245, 245);
                bannerTitle.ForeColor = Ui.Text;
                bannerTitle.Text = CommHub.InitStateText();
                bannerDetail.ForeColor = Ui.Sub;
                bannerDetail.Text = "点击右侧按钮开始连接并初始化采集";
            }
            else if (App.SimulateMode)
            {
                banner.BackColor = Color.FromArgb(245, 245, 245);
                bannerTitle.ForeColor = Ui.Text;
                bannerTitle.Text = "数据模拟模式（不依赖硬件，" + CommHub.All.Length + " 路仿真采集）" + ts;
                bannerDetail.ForeColor = Ui.Sub;
                bannerDetail.Text = "切换到「实时采集」后会重新初始化各条物理链路";
            }
            else
            {
                banner.BackColor = Color.FromArgb(236, 248, 240);
                bannerTitle.ForeColor = Color.FromArgb(20, 130, 60);
                bannerTitle.Text = CommHub.InitStateText() + ts;
                bannerDetail.ForeColor = Ui.Sub;
                bannerDetail.Text = "初始化采集成功，各在线链路正在正常收发；失败时仅停止对应路";
            }
        }

        private void ReconnectNow()
        {
            if (reconnecting) return;
            reconnecting = true;
            RefreshBanner();
            // 后台重连：成功后恢复采集，失败则继续显示「通讯失败」及失败链路，不卡界面
            CommHub.BeginReconnect(delegate(string report)
            {
                try
                {
                    BeginInvoke(new Action(delegate()
                    {
                        reconnecting = false;
                        LoadParams();
                        RefreshAll();
                    }));
                }
                catch { reconnecting = false; }
            });
        }

        private void RunSelfTest()
        {
            selfTestReport.Text = "正在后台逐通道自检，请稍候…";
            selfTestHint.Text = "自检中（不阻塞界面）";
            Thread th = new Thread(delegate()
            {
                string report;
                try { report = CommHub.Selftest(20); }
                catch (Exception ex)
                {
                    report = "自检异常：" + ex.Message;
                    App.CrashLog("通讯界面自检异常", ex);
                }
                try
                {
                    string path = System.IO.Path.Combine(App.ExeDir, "selftest.txt");
                    System.IO.File.WriteAllText(path, report, System.Text.Encoding.UTF8);
                }
                catch { }
                try
                {
                    BeginInvoke(new Action(delegate()
                    {
                        selfTestReport.Text = report;
                        selfTestHint.Text = "自检完成：" + DateTime.Now.ToString("HH:mm:ss") + "，报告已写入 bin\\selftest.txt";
                    }));
                }
                catch { }
            });
            th.IsBackground = true;
            th.Name = "CommCenterSelfTest";
            th.Start();
        }

        // ---------- 参数编辑：加载/应用/恢复 ----------
        private void LoadParams()
        {
            Dictionary<string, string> c = CommHub.CurrentValues();
            foreach (KeyValuePair<string, TextBox> kv in editBoxes)
            {
                string v;
                if (c.TryGetValue(kv.Key, out v)) kv.Value.Text = v;
            }
        }

        private void ApplyParams()
        {
            try
            {
                Dictionary<string, string> all = CommHub.CurrentValues();
                foreach (KeyValuePair<Control, string> kv in editKeys)
                    all[kv.Value] = ((TextBox)kv.Key).Text.Trim();
                string msg = CommHub.SaveOverrides(all, false);
                LoadParams();
                CommHub.BeginReconnect(null);
                MessageBox.Show(this, msg + "\r\n\r\n" + CommHub.All.Length + " 条通道正在后台按新参数重新连接并初始化采集，结果见顶部状态栏。",
                    "通讯配置", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                App.CrashLog("应用通讯参数异常", ex);
                MessageBox.Show(this, "应用通讯参数失败：" + ex.Message, "通讯配置", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void ResetParams()
        {
            if (MessageBox.Show(this, "确定删除覆盖配置、恢复全部默认值？", "恢复默认",
                    MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK) return;
            try
            {
                string msg = CommHub.ResetOverrides(false);
                LoadParams();
                CommHub.BeginReconnect(null);
                MessageBox.Show(this, msg + "\r\n\r\n" + CommHub.All.Length + " 条通道正在后台按默认参数重新连接并初始化采集。",
                    "通讯配置", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                App.CrashLog("恢复通讯默认参数异常", ex);
                MessageBox.Show(this, "恢复默认失败：" + ex.Message, "通讯配置", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        // ---------- 刷新 ----------
        private void RefreshAll()
        {
            try
            {
                RefreshBanner();
                RefreshStates();
                int p = tabs.SelectedIndex;
                if (p >= 0 && p <= P_SV && p != P_429) RefreshPage(p);
                else if (p == P_OVERVIEW) RefreshOverview();
                RefreshLogs();
            }
            catch { }
        }

        private void RefreshStates()
        {
            SetState(0, CommHub.Riu4B.Status);
            SetState(1, CommHub.Riu4C.Status);
            SetState(2, CommHub.Pxi.Status);
            SetState(3, CommHub.Power.Status);
            SetState(4, CommHub.Shield.Status);
            SetState(5, CommHub.Motor.Status);
            SetState(6, CommHub.SharedVar.Status);
        }

        private void SetState(int slot, ChanStatus s)
        {
            if (states[slot] == null) return;
            string st = s.StateText;
            // 压成两行：配置区矮（112px）时也能在两行内显示全
            states[slot].Text = "状态 " + st + "  收 " + s.Rx + " 发 " + s.Tx + " 错 " + s.Err + " 丢 " + s.Lost +
                (string.IsNullOrEmpty(s.LastError) ? "" : Environment.NewLine + "错误：" + s.LastError);
            states[slot].ForeColor = (s.Failed || s.Fault) ? Color.FromArgb(190, 30, 30) : Ui.Text;
        }

        private void RefreshOverview()
        {
            overviewTick++;
            try
            {
                RebuildOverviewRowsIfNeeded();
                RefreshOverviewHead();
                RefreshOverviewGrid();
                RefreshOverviewValues();
                if (DateTime.Now.Subtract(lastOverviewLog).TotalSeconds >= 1.0)
                {
                    lastOverviewLog = DateTime.Now;
                    RefreshOverviewLog();
                }
            }
            catch (Exception ex) { if (overviewTick % 20 == 1) App.CrashLog("链路状态总览刷新异常", ex); }
        }

        // 协议版本变化时重建信号行（只建一次，之后按 VarBus 值刷新，避免每拍重建控件）
        private void RebuildOverviewRowsIfNeeded()
        {
            string ver = CommHub.ProtocolVersion;
            if (ver == overviewProtocol && productFields.Count > 0) return;
            overviewProtocol = ver;
            productFields.Clear();
            sig429.Clear();
            gvProduct.Rows.Clear();
            gv429.Rows.Clear();

            int rxId = CommHub.Riu4B.RxMsgId;
            List<RiuField> fs = RiuProtocol.FieldsOf(rxId);
            // 先连续量（有量纲），再离散量（状态/故障位）
            for (int pass = 0; pass < 2; pass++)
            {
                for (int i = 0; i < fs.Count; i++)
                {
                    RiuField f = fs[i];
                    if (f.IsBit != (pass == 1)) continue;
                    if (IsHeader(f.Name)) continue;
                    productFields.Add(f);
                    string unit = (f.Unit == "/" || f.Unit == "无") ? "" : f.Unit;
                    string kind = f.IsBit ? "bit" : (f.Kind == "" ? "-" : f.Kind);
                    gvProduct.Rows.Add(f.Name, "", unit, kind, "RIU" + rxId);
                }
            }
            for (int i = 0; i < ProtocolRepo.Signals.Count; i++)
            {
                ArincSignal s = ProtocolRepo.Signals[i];
                sig429.Add(s);
                gv429.Rows.Add(s.Direction, s.LabelOct, s.Name, "", s.Unit, s.SsmText);
            }

            List<string> keys = new List<string>();
            for (int i = 0; i < productFields.Count && keys.Count < 10; i++)
            {
                if (productFields[i].IsBit) continue;
                keys.Add(productFields[i].Name);
            }
            trend.SetSeries(keys);
        }

        private void RefreshOverviewHead()
        {
            int online = 0, sim = 0, failed = 0;
            for (int i = 0; i < CommHub.All.Length; i++)
            {
                ChanStatus s = CommHub.All[i].Status;
                if (s.Failed || s.Fault || !s.Opened) failed++;
                else if (s.Simulated) sim++;
                else online++;
            }
            overviewHead.Text = string.Format(CultureInfo.InvariantCulture,
                "链路状态   协议版本 {0}   报文 {1}R/{2}T 帧长 {3}/{4}   在线 {5} / 模拟 {6} / 失败 {7} / 共 {8}   刷新 {9} 次   {10}",
                CommHub.ProtocolVersion, CommHub.Riu4B.RxMsgId, CommHub.Riu4B.TxMsgId,
                CommHub.Riu4B.RxLen, CommHub.Riu4B.TxLen,
                online, sim, failed, CommHub.All.Length, overviewTick, DateTime.Now.ToString("HH:mm:ss"));
            overviewHead.ForeColor = failed > 0 ? Color.FromArgb(190, 30, 30) : Ui.Nav;
        }

        private void RefreshOverviewGrid()
        {
            overviewGrid.Rows.Clear();
            IChannel[] all = CommHub.All;
            for (int i = 0; i < all.Length; i++)
            {
                ChanStatus s = all[i].Status;
                string detail = s.Detail;
                if (!string.IsNullOrEmpty(s.LastError))
                    detail += (detail.Length > 0 ? "；" : "") + s.LastError;
                overviewGrid.Rows.Add(new string[] {
                    string.IsNullOrEmpty(s.Kind) ? s.Name : s.Name + " [" + s.Kind + "]",
                    s.Kind, s.Endpoint, s.StateText,
                    s.Rx.ToString(), s.Tx.ToString(), s.Err.ToString(), s.Lost.ToString(),
                    detail
                });
                // 失败/未开=红，模拟=橙，在线=绿
                Color c = (s.Failed || s.Fault || !s.Opened) ? Color.FromArgb(190, 40, 40)
                    : (s.Simulated ? Color.FromArgb(200, 130, 20) : Color.FromArgb(20, 140, 70));
                overviewGrid.Rows[i].Cells[3].Style.ForeColor = c;
                overviewGrid.Rows[i].Cells[3].Style.Font = overviewStateFont;
            }
        }

        private void RefreshOverviewValues()
        {
            int rxId = CommHub.Riu4B.RxMsgId;
            for (int i = 0; i < productFields.Count && i < gvProduct.Rows.Count; i++)
                gvProduct.Rows[i].Cells[1].Value = OverviewFormat(VarBus.Get("RIU" + rxId + "." + productFields[i].Name));

            for (int i = 0; i < sig429.Count && i < gv429.Rows.Count; i++)
            {
                ArincSignal s = sig429[i];
                gv429.Rows[i].Cells[3].Value = s.Value.ToString("0.###", CultureInfo.InvariantCulture);
                gv429.Rows[i].Cells[5].Value = s.SsmText;
            }

            Dictionary<string, double> sample = new Dictionary<string, double>();
            for (int i = 0; i < trend.Series.Count; i++)
            {
                object v = VarBus.Get("RIU" + rxId + "." + trend.Series[i]);
                double d;
                if (v != null && double.TryParse(Convert.ToString(v, CultureInfo.InvariantCulture),
                        NumberStyles.Any, CultureInfo.InvariantCulture, out d))
                    sample[trend.Series[i]] = d;
            }
            trend.Push(sample);
        }

        private void RefreshOverviewLog()
        {
            try
            {
                if (string.IsNullOrEmpty(logPath) || !File.Exists(logPath))
                {
                    txtLog.Text = "（运行日志尚未生成：" + logPath + "）";
                    return;
                }
                string[] lines = File.ReadAllLines(logPath, Encoding.Default);
                int start = Math.Max(0, lines.Length - 200);
                StringBuilder sb = new StringBuilder();
                for (int i = start; i < lines.Length; i++) sb.AppendLine(lines[i]);
                txtLog.Text = sb.ToString();
                txtLog.SelectionStart = txtLog.Text.Length;
                txtLog.ScrollToCaret();
            }
            catch (Exception ex) { txtLog.Text = "运行日志读取失败：" + ex.Message; }
        }

        private static string OverviewFormat(object v)
        {
            if (v == null) return "";
            if (v is bool) return ((bool)v) ? "1" : "0";
            double d;
            if (double.TryParse(Convert.ToString(v, CultureInfo.InvariantCulture),
                    NumberStyles.Any, CultureInfo.InvariantCulture, out d))
                return d.ToString("0.###", CultureInfo.InvariantCulture);
            return Convert.ToString(v);
        }

        private void RefreshPage(int pageIdx)
        {
            int slot = SlotOf(pageIdx);
            DataGridView g = grids[slot];
            if (pageIdx == P_RIU4B || pageIdx == P_RIU4C) RefreshRiu(g, pageIdx == P_RIU4B ? CommHub.Riu4B : CommHub.Riu4C);
            else if (pageIdx == P_TCP) RefreshTcp(g);
            else if (pageIdx == P_POWER) RefreshPower(g);
            else if (pageIdx == P_SHIELD) RefreshShield(g);
            else if (pageIdx == P_MOTOR) RefreshMotor(g);
            else if (pageIdx == P_SV) RefreshSharedVars(g);
        }

        private void RefreshRiu(DataGridView g, Riu422Channel ch)
        {
            int msgId = ch.RxMsgId;
            if (msgId <= 0)
            {
                int m;
                int.TryParse(Cfg(CommHub.CurrentValues(), "riu.rxmsgid"), out m);
                msgId = m;
            }
            if (msgId <= 0) { g.Rows.Clear(); return; }
            string prefix = "RIU" + msgId + ".";
            List<RiuField> fs = RiuProtocol.FieldsOf(msgId);
            if (g.Rows.Count != fs.Count)
            {
                g.Rows.Clear();
                for (int i = 0; i < fs.Count; i++)
                {
                    RiuField f = fs[i];
                    if (IsHeader(f.Name)) continue;
                    g.Rows.Add(new string[] { f.Name, "0", f.Unit == null ? "" : f.Unit, "RIU" + msgId });
                }
            }
            for (int r = 0; r < g.Rows.Count; r++)
            {
                string name = Convert.ToString(g.Rows[r].Cells[0].Value);
                object raw = VarBus.Get(prefix + name);
                g.Rows[r].Cells[1].Value = raw == null ? "0" : FormatVal(raw);
            }
        }

        // PXI 采集解析：AI/DI/AO/DO 全部列出（原来只显示 AI，显示不全）
        private List<SignalDef> tcpSignals = null;
        private void RefreshTcp(DataGridView g)
        {
            if (tcpSignals == null)
            {
                tcpSignals = new List<SignalDef>();
                tcpSignals.AddRange(IoConfig.Ai);
                tcpSignals.AddRange(IoConfig.Di);
                tcpSignals.AddRange(IoConfig.Ao);
                tcpSignals.AddRange(IoConfig.Do);
            }
            if (g.Rows.Count != tcpSignals.Count)
            {
                g.Rows.Clear();
                for (int i = 0; i < tcpSignals.Count; i++)
                {
                    SignalDef s = tcpSignals[i];
                    g.Rows.Add(new string[] { SigType(s), s.Name, "0",
                        s.Unit == null ? "" : s.Unit, s.SignalId });
                }
            }
            for (int r = 0; r < g.Rows.Count && r < tcpSignals.Count; r++)
            {
                object raw = VarBus.Get(tcpSignals[r].Name);
                g.Rows[r].Cells[2].Value = raw == null ? "0" : FormatVal(raw);
            }
        }

        private static string SigType(SignalDef s)
        {
            if (IoConfig.Ai.Contains(s)) return "AI";
            if (IoConfig.Di.Contains(s)) return "DI";
            if (IoConfig.Ao.Contains(s)) return "AO";
            return "DO";
        }

        private void RefreshPower(DataGridView g)
        {
            if (g.Rows.Count == 0)
            {
                g.Rows.Add(new string[] { "供电电压", "0.00", "28.00 V", "" });
                g.Rows.Add(new string[] { "供电电流", "0.00", "5.00 A", "" });
                g.Rows.Add(new string[] { "输出状态", "关", "开", "" });
                g.Rows.Add(new string[] { "通讯状态", "", "", "" });
            }
            object v = VarBus.Get("APSC供电电压(V)");
            object a = VarBus.Get("APSC供电电流(A)");
            object on = VarBus.Get("APSC电源");
            g.Rows[0].Cells[1].Value = v == null ? "0.00" : FormatVal(v);
            g.Rows[1].Cells[1].Value = a == null ? "0.00" : FormatVal(a);
            g.Rows[2].Cells[1].Value = (on is bool && (bool)on) ? "开" : "关";
            g.Rows[3].Cells[1].Value = CommHub.Power.Status.Simulated ? "模拟/未连" : "在线";
        }

        // 光盾写入：原 产品参数监控.vi 左/右 ATS 力矩马达电流 Value Change 链
        private void ShieldWriteFromBox(TextBox box, bool left)
        {
            if (box == null) return;
            string key = left ? "左ATS力矩马达控制电流（mA）" : "右ATS力矩马达控制电流（mA）";
            double ma;
            if (!double.TryParse(box.Text.Trim(), out ma)) return;
            VarBus.Set(key, ma, "mA", "人工设定");
            string msg;
            CommHub.Shield.WriteCurrent(ma, key, out msg);
            if (shieldLeftBox != null && !shieldLeftBox.Focused)
                shieldLeftBox.Text = VarBus.TryGetDouble("左ATS力矩马达控制电流（mA）", out ma) ? ma.ToString("0.00") : "0.00";
            if (shieldRightBox != null && !shieldRightBox.Focused)
                shieldRightBox.Text = VarBus.TryGetDouble("右ATS力矩马达控制电流（mA）", out ma) ? ma.ToString("0.00") : "0.00";
            RefreshShield(grids[P_SHIELD]);
        }

        private void RefreshShield(DataGridView g)
        {
            int n = CommHub.Shield.ReadCount;
            int total = n + 5;   // 寄存器 + 左/右电流设定 + 写入原始值 + 写入帧 + 写入状态
            if (g.Rows.Count != total)
            {
                g.Rows.Clear();
                for (int i = 0; i < n; i++)
                    g.Rows.Add(new string[] { "寄存器" + (CommHub.Shield.ReadBase + i), "0", "Modbus 03 读" });
                g.Rows.Add(new string[] { "左ATS力矩马达控制电流（mA）", "0.00", "写寄存器 1 = mA×100" });
                g.Rows.Add(new string[] { "右ATS力矩马达控制电流（mA）", "0.00", "写寄存器 1 = mA×100" });
                g.Rows.Add(new string[] { "写入寄存器1原始值", "0", "0x10 写" });
                g.Rows.Add(new string[] { "最近写入帧", "", "含 CRC16" });
                g.Rows.Add(new string[] { "写入状态", "", "COM10" });
            }
            for (int r = 0; r < n; r++)
            {
                string key = "光盾.寄存器" + (CommHub.Shield.ReadBase + r);
                object raw = VarBus.Get(key);
                g.Rows[r].Cells[1].Value = raw == null ? "0" : FormatVal(raw);
            }
            string[] keys = { "左ATS力矩马达控制电流（mA）", "右ATS力矩马达控制电流（mA）",
                              "光盾.寄存器1", "光盾.写入帧", "光盾.写入状态" };
            for (int i = 0; i < keys.Length; i++)
            {
                object raw = VarBus.Get(keys[i]);
                g.Rows[n + i].Cells[1].Value = raw == null ? (i == 3 || i == 4 ? "" : "0") : FormatVal(raw);
            }
            double maL, maR;
            if (shieldLeftBox != null && !shieldLeftBox.Focused)
                shieldLeftBox.Text = VarBus.TryGetDouble(keys[0], out maL) ? maL.ToString("0.00") : "0.00";
            if (shieldRightBox != null && !shieldRightBox.Focused)
                shieldRightBox.Text = VarBus.TryGetDouble(keys[1], out maR) ? maR.ToString("0.00") : "0.00";
        }

        private void RefreshMotor(DataGridView g)
        {
            if (g.Rows.Count == 0)
            {
                g.Rows.Add(new string[] { "运行频率(Hz)", "0.00", "", "" });
                g.Rows.Add(new string[] { "设定频率(Hz)", "0.00", "", "" });
                g.Rows.Add(new string[] { "母线电压(V)", "0.0", "", "" });
                g.Rows.Add(new string[] { "输出电流(A)", "0.0", "", "" });
                g.Rows.Add(new string[] { "输出电压(V)", "0.0", "", "" });
                g.Rows.Add(new string[] { "反馈转速", "0", "", "" });
                g.Rows.Add(new string[] { "通讯状态", "", "", "" });
                g.Rows.Add(new string[] { "最近写帧(06)", "", "0x6000 控制字", "" });
                g.Rows.Add(new string[] { "写入状态", "", "起动=1 停车=5", "" });
                g.Rows.Add(new string[] { "写帧计数", "0", "", "" });
            }
            string[] keys = new string[] {
                "起动电机.运行频率(Hz)", "起动电机.设定频率(Hz)", "起动电机.母线电压(V)",
                "起动电机.输出电流(A)", "起动电机.输出电压(V)", "起动电机.反馈转速" };
            for (int r = 0; r < keys.Length; r++)
            {
                object v = VarBus.Get(keys[r]);
                g.Rows[r].Cells[1].Value = v == null ? "0" : FormatVal(v);
            }
            g.Rows[6].Cells[1].Value = CommHub.Motor.Status.Simulated ? "模拟/未连" : "在线";
            g.Rows[7].Cells[1].Value = Devices.Motor.LastWriteFrame;
            g.Rows[8].Cells[1].Value = Devices.Motor.LastWriteStatus;
            g.Rows[9].Cells[1].Value = Devices.Motor.WriteCount.ToString();
        }

        // 起动电机手动起停：原 起动电机启停控制.vi 的 0x6000 写控制字
        private void MotorWrite(bool start)
        {
            string msg;
            bool ok = Devices.Motor.WriteControl(start ? StarterMotor.CtrlStart : StarterMotor.CtrlStop,
                "起动电机控制", out msg);
            if (ok) { CommHub.Motor.Status.Tx++; App.Log("起动电机控制：" + msg); }
            VarBus.Set("起动电机.运行", start);
            if (start) VarBus.Set("起动电机.目标转速", Devices.Motor.Speed);
            else VarBus.Set("起动电机.目标转速", 0.0);
            RefreshMotor(grids[P_MOTOR]);
        }

        private bool svRowsBuilt = false;
        private void RefreshSharedVars(DataGridView g)
        {
            if (!svRowsBuilt)
            {
                g.Rows.Clear();
                List<SvDef> defs = SharedVars.Defs;
                for (int i = 0; i < defs.Count; i++)
                {
                    SvDef d = defs[i];
                    g.Rows.Add(new string[] { d.Name, "", d.Type.ToString(), SharedVars.PspUrlOf(d) });
                }
                svRowsBuilt = true;
            }
            for (int r = 0; r < g.Rows.Count && r < SharedVars.Defs.Count; r++)
            {
                object v = SharedVars.Read(SharedVars.Defs[r].Name);
                g.Rows[r].Cells[1].Value = v == null ? "" : FormatVal(v);
            }
        }

        private void RefreshLogs()
        {
            string all = App.InitLog == null ? "" : App.InitLog;
            if (all.Length == lastLogLen) return;
            lastLogLen = all.Length;
            string text = Tail(all, 3000);
            for (int i = 0; i < logs.Length; i++)
                if (logs[i] != null) { logs[i].Text = text; logs[i].SelectionStart = text.Length; logs[i].ScrollToCaret(); }
            if (overviewLog != null)
            {
                overviewLog.Text = text;
                overviewLog.SelectionStart = text.Length;
                overviewLog.ScrollToCaret();
            }
        }

        private static string Cfg(Dictionary<string, string> c, string key)
        {
            string v;
            return c.TryGetValue(key, out v) ? v : "-";
        }

        private static string FormatVal(object raw)
        {
            if (raw is double) return ((double)raw).ToString("0.###");
            if (raw is bool) return (bool)raw ? "1" : "0";
            return raw.ToString();
        }

        private static string Tail(string s, int max)
        {
            if (s.Length <= max) return s;
            return s.Substring(s.Length - max);
        }

        private static bool IsHeader(string name)
        {
            if (name.StartsWith("包头", StringComparison.Ordinal)) return true;
            if (name.IndexOf("校验和", StringComparison.Ordinal) >= 0) return true;
            if (name.IndexOf("帧计数", StringComparison.Ordinal) >= 0) return true;
            if (name.IndexOf("帧长度", StringComparison.Ordinal) >= 0) return true;
            if (name.IndexOf("包计数", StringComparison.Ordinal) >= 0) return true;
            if (name.IndexOf("包长度", StringComparison.Ordinal) >= 0) return true;
            if (name == "保留字" || name == "备份") return true;
            return false;
        }
    }
}
