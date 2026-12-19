using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace ProductCtrl
{
    // ============================================================
    // 新版界面（新协议：2019 / 2034）—— 照原工程「RIU 总线主界面」版式复刻
    // ------------------------------------------------------------
    // 用户要求：
    //   · 新界面必须和原来的 RIU 界面差不多（同一个壳、同一套件），不能另画一套表格；
    //   · 原来 RIU 界面里旧通讯/旧协议的内容，替换成现在的 2019 或 2034 新协议（429）；
    //   · 2019 与 2034 是两个版本 → 各出一个新界面：
    //         new NewRiuPanel("2019")  → J4900-2019-A
    //         new NewRiuPanel("2034")  → 2034全电台
    //   信号与位定义全部取自 Access 库「429协议信号表 / 429信号位定义表」（改库重启生效）。
    //
    // 版式（与老 RiuMainPanel 相同坐标体系 1920×986）：
    //   顶栏：产品运转测控标题 + 右上「试验状态」灯（点击启停）+「试验时间」
    //   主体：左 1682×948 选项卡 + 右列「协议版本 / 状态文本 / 故障文本 / 运行日志 /
    //         APSC参数显示 / 退出」
    //   页签：① 429RX_指令与模拟量（信号灯列表 + RX离散位 + 接收状态 + 接收参数/接收字表
    //            子页 + 接收统计 + 发送字条 + 底栏 年/月/日·时/分/秒·发送·电压设置·
    //            供电电压/电流·APSC电源·数据包确认字）
    //         ② 429TX_模拟量（名称+数值框网格，同老界面「显示模拟量」+ 发送字表）
    //         ③ 429TX_状态字（状态字 32 位逐位灯格，同老界面「状态字」页）
    //         ④ 429TX_故障字（维护/故障字列表 + 32 位逐位灯格，同老界面「故障字」页）
    //         ⑤ 429_信号定义（新协议 429 信号总表）
    //         ⑥ 429_位定义（逐字 1~32 位说明表）
    // ============================================================
    public class NewRiuPanel : Panel
    {
        // --ntab=页号 / --nsub=内层子页号：界面核对时直接切到指定页签
        public static int StartTab = 0;
        public static int StartSub = 0;
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        private readonly string protoKey;    // 2019 / 2034
        private readonly string proto = "";  // 429协议名（J4900-2019-A / 2034全电台）
        private readonly string protoTitle = "";
        private readonly string protoShort = "";

        private List<ArincSignal> all = new List<ArincSignal>();
        private List<ArincSignal> rx = new List<ArincSignal>();
        private List<ArincSignal> tx = new List<ArincSignal>();
        private List<ArincSignal> txAnalog = new List<ArincSignal>();
        private List<ArincSignal> txStatus = new List<ArincSignal>();
        private List<ArincSignal> txFault = new List<ArincSignal>();

        private readonly ToolTip tip = new ToolTip();
        private TabControl tabs, subTabs;

        // ---- 顶栏 / 右列 ----
        private LedButton ledTest, ledParamShow, btnExit, ledPower, btnSend, ledComm;
        private Label labTestTime, labProtoVer, labConfirm, labVolt, labCurr, labVoltSetBox;
        private TextBox tbStatus, tbFault, tbLog, tbVoltSet;
        private int lastLogLen = -1, lastClockKey = -1, tick;
        private long lastRightVer = -1;

        // ---- 底栏 ----
        private Label[] dtDate = new Label[3];
        private Label[] dtTime = new Label[3];
        private Label labSendCount, labRxValid2, labTxCount2;

        // ---- 第 1 页（429RX_指令与模拟量）----
        private Label labRxStrip;
        private Panel txStripBlock;
        private List<SigItem> rxItems = new List<SigItem>();
        private List<SigItem> rxStateItems = new List<SigItem>();
        private List<LedRef> rxDiscLeds = new List<LedRef>();
        private List<Label> rxParamVals = new List<Label>();
        private List<string> rxParamSuffix = new List<string>();
        private Label[] statBoxes = new Label[6];
        private DataGridView rxGrid;
        private Aircraft429SendPanel sendPanel;
        private DateTime sendFlash = DateTime.MinValue;
        private int lastRxGot, lastRxValid, lastRxCount;

        // ---- 第 1 页右侧子页「显示模拟量」----
        private List<Label> subAnalogVals = new List<Label>();
        private List<string> subAnalogSuffix = new List<string>();

        // ---- 第 2 页（429TX_发送字表）----
        private DataGridView txTable;

        // ---- 第 3 页（429TX_状态字）----
        private List<LedRef> statusLeds = new List<LedRef>();
        private List<Label> statusRawLabels = new List<Label>();

        // ---- 第 4 页（429TX_故障字）----
        private DataGridView faultList;
        private int faultSel = 0;
        private List<LedRef> faultLeds = new List<LedRef>();
        private List<Label> faultBitDescs = new List<Label>();
        private Label labFaultDetail, labFaultTitle;

        // ---- 第 5 页（429_信号定义）----
        private DataGridView sigTable;

        // ---- 第 6 页（429_位定义）----
        private DataGridView wordList, bitTable;
        private int bitSel = -1;
        private Label labBitTitle;

        // ---- 版本缓存 ----
        private long lastRxVer = -1, lastTxVer = -1, lastTxAnalogVer = -1, lastTxTableVer = -1;
        private long lastStatusVer = -1, lastFaultVer = -1, lastSigTableVer = -1;
        private bool lastActive;   // 当前面板对应的协议是否为系统当前生效协议（真切换）

        private sealed class SigItem
        {
            public ArincSignal Sig;
            public LedButton Lamp;
            public Label Text;
            public Label State;
            public string LastState = "";
        }

        private sealed class LedRef
        {
            public ArincSignal Sig;
            public int Bit;
            public LedButton Lamp;
        }

        public NewRiuPanel(string keyOrName)
        {
            protoKey = (keyOrName ?? "2019").Trim();
            NewProtocolVersions.Ensure();
            foreach (NewProtocolVersion v in NewProtocolVersions.Items)
            {
                if (v.Key == protoKey || v.Name == protoKey || v.Proto429 == protoKey)
                {
                    protoKey = v.Key; proto = v.Proto429; protoTitle = v.Name; protoShort = v.Key;
                    break;
                }
            }
            if (proto.Length == 0)
            {
                if (protoKey.IndexOf("2034") >= 0)
                { protoKey = "2034"; proto = "2034全电台"; protoTitle = "2034全电台（2034新版）"; protoShort = "2034"; }
                else
                { protoKey = "2019"; proto = "J4900-2019-A"; protoTitle = "J4900-2019-A（2019新版）"; protoShort = "2019"; }
            }
            if (!ProtocolRepo.Loaded) { string m; ProtocolRepo.Load(out m); }
            Classify();
            BackColor = Ui.Face;
            Size = new Size(1920, 986);
            Build();
            if (StartTab > 0 && StartTab < tabs.TabPages.Count) tabs.SelectedIndex = StartTab;
            lastActive = (ProtocolRepo.ActiveProtocol == proto);
            RefreshAll();
        }

        public string ProtocolKey { get { return protoKey; } }
        public string ProtocolName { get { return proto; } }

        // 灯控件设置（转发 Ui.SetLed：按亮/灭切换底色）
        private static void SetLed(Control c, bool on) { Ui.SetLed(c, on); }

        private void Classify()
        {
            all = ProtocolRepo.SignalsOf(proto);
            rx = ProtocolRepo.SignalsOf(proto, "RX");
            tx = ProtocolRepo.SignalsOf(proto, "TX");
            txAnalog.Clear(); txStatus.Clear(); txFault.Clear();
            for (int i = 0; i < tx.Count; i++)
            {
                ArincSignal s = tx[i];
                if (IsAnalogSignal(s)) txAnalog.Add(s);
                else if (s.Name != null && (s.Name.IndexOf("状态字") >= 0 || s.Name.IndexOf("回传") >= 0)) txStatus.Add(s);
                else txFault.Add(s);
            }
        }

        // ============================================================
        // 版面搭建
        // ============================================================
        private void Build()
        {
            Fp.Title(this, "产品运转测控 · " + protoShort + "界面", 18f, 2, Ui.Nav);

            // ---------- 顶栏右：试验状态灯（点击启停）+ 试验时间 ----------
            ledTest = new LedButton();
            ledTest.Round = true;
            // 整个灯落在顶栏 25px 内（页签条从 y=26 起），避免压住页签上沿
            ledTest.Location = new Point(1500, 0); ledTest.Size = new Size(140, 25);
            ledTest.Font = Ui.FS; ledTest.BackColor = Ui.FpLedOff;
            ledTest.Text = "未开始试验"; ledTest.Cursor = Cursors.Hand;
            ledTest.Click += delegate { TestSession.Toggle(); };
            Controls.Add(ledTest);

            Label tCap = Ui.Label("试验时间", 1752, 2, 150, 22);
            Controls.Add(tCap);
            labTestTime = Box(1752, 24, 150, 22, 1);
            Controls.Add(labTestTime);

            // ---------- 右列：协议版本 / 状态文本 / 故障文本 / 运行日志 / APSC参数显示 / 退出 ----------
            Label pv;
            Panel pb = NumBox("协议版本", 1706, 46, 180, 54, 2, out pv);
            labProtoVer = pv;
            labProtoVer.Font = Ui.FS;
            labProtoVer.Text = proto;
            tip.SetToolTip(labProtoVer, protoTitle);
            Controls.Add(pb);

            tbStatus = TextArea("状态文本", 1700, 102, 188, 220);
            tbFault = TextArea("故障文本", 1700, 330, 188, 144);
            tbLog = TextArea("运行日志", 1700, 482, 188, 412);

            ledParamShow = new LedButton();
            ledParamShow.Round = true;
            ledParamShow.Location = new Point(1712, 900); ledParamShow.Size = new Size(160, 32);
            ledParamShow.Font = Ui.FS; ledParamShow.BackColor = Ui.FpLedOff;
            ledParamShow.Text = "APSC参数显示"; ledParamShow.Cursor = Cursors.Hand;
            ledParamShow.Click += delegate
            {
                bool on;
                VarBus.TryGetBool("APSC参数显示", out on);
                VarBus.Set("APSC参数显示", !on);
            };
            Controls.Add(ledParamShow);

            btnExit = new LedButton();
            btnExit.KeyButton = true;
            btnExit.Location = new Point(1712, 938); btnExit.Size = new Size(160, 36);
            btnExit.Font = Ui.F; btnExit.BackColor = Ui.FpLedOff;
            btnExit.Text = "退出"; btnExit.Cursor = Cursors.Hand;
            btnExit.Click += delegate { if (this.FindForm() != null) this.FindForm().Close(); };
            Controls.Add(btnExit);

            // ---------- 主体选项卡（与老界面同位置同尺寸）----------
            tabs = new TabControl();
            tabs.Location = new Point(8, 26);
            tabs.Size = new Size(1682, 948);
            tabs.Font = Ui.FS;
            string[] names = { "429RX_下发字与设定", "429TX_回传字表", "429TX_状态字", "429TX_故障字", "429_信号定义", "429_位定义" };
            int itemW = (tabs.Width - 10) / names.Length - 6;
            if (itemW < 80) itemW = 80;
            Controls.Add(tabs);
            for (int i = 0; i < names.Length; i++)
            {
                TabPage pg = new TabPage(names[i]);
                pg.BackColor = Ui.Face;
                pg.Padding = new Padding(0);
                tabs.TabPages.Add(pg);
            }
            Fp.StyleTabs(tabs, itemW, Ui.TabH);
            BuildRxPage(tabs.TabPages[0]);
            BuildTxTablePage(tabs.TabPages[1]);
            BuildStatusPage(tabs.TabPages[2]);
            BuildFaultPage(tabs.TabPages[3]);
            BuildSignalTablePage(tabs.TabPages[4]);
            BuildBitTablePage(tabs.TabPages[5]);
            tabs.SelectedIndexChanged += delegate { RefreshCurrentTab(true); };
        }

        // ---------- 第 1 页：429RX_指令与模拟量（对应老界面「命令与模拟量」页）----------
        private void BuildRxPage(TabPage pg)
        {
            ledComm = new LedButton();
            ledComm.Round = true;
            ledComm.Location = new Point(24, 34); ledComm.Size = new Size(180, 34);
            ledComm.Font = Ui.FS; ledComm.BackColor = Ui.FpLedOff;
            ledComm.Text = "通讯状态(429)";
            pg.Controls.Add(ledComm);

            // --- 左上：429 飞机侧下发字列表（RX 类：飞机/EICU→APU ECU；同老界面 飞机发送给APU的数据）---
            Panel rxBlock = Block(12, 86, 774, 418, "429RX 下发字（飞机→APU，本机发送）");
            pg.Controls.Add(rxBlock);
            labRxStrip = new Label();
            labRxStrip.Location = new Point(4, 24); labRxStrip.Size = new Size(rxBlock.Width - 12, 30);
            labRxStrip.Font = Ui.FB; labRxStrip.BackColor = Color.FromArgb(226, 232, 238);
            labRxStrip.ForeColor = Ui.Text; labRxStrip.TextAlign = ContentAlignment.MiddleLeft;
            labRxStrip.Padding = new Padding(8, 0, 0, 0);
            labRxStrip.UseCompatibleTextRendering = false;
            labRxStrip.Text = "接收状态<RX>：就绪";
            rxBlock.Controls.Add(labRxStrip);

            // 单列竖排：灯 + 标号名称（整名不截断）+ 当前值框（原「接收参数」子页的 RX 数值挪到这里）
            int nRx = rx.Count;
            int rowRx = nRx > 0 ? (rxBlock.Height - 62) / nRx : 30;
            if (rowRx > 46) rowRx = 46;
            if (rowRx < 30) rowRx = 30;
            int valW = 180;
            for (int i = 0; i < nRx; i++)
            {
                int y = 58 + i * rowRx;
                ArincSignal s = rx[i];
                LedButton lamp = MakeLamp(8, y + (rowRx - 18) / 2);
                rxBlock.Controls.Add(lamp);
                Label l = Ui.Label("", 36, y + (rowRx - Ui.LabelH) / 2, rxBlock.Width - 36 - valW - 16, Ui.LabelH);
                l.Font = Ui.FS;
                string full = s.LabelOct + " " + s.Name;
                l.Text = FitText(full, l.Font, l.Width - 2);
                tip.SetToolTip(l, full + " · RX · 范围 " + FormatRange(s.Range) + UnitSuffix(s));
                l.Cursor = Cursors.Hand; lamp.Cursor = Cursors.Hand;
                int idx = i;
                EventHandler pick = delegate { PickRx(idx); };
                l.Click += pick; lamp.Click += pick;
                rxBlock.Controls.Add(l);
                Label val = Box(rxBlock.Width - valW - 8, y + (rowRx - 26) / 2, valW, 26, 1);
                val.Text = "--";
                val.Cursor = Cursors.Hand;
                val.Click += pick;
                rxBlock.Controls.Add(val);
                rxParamVals.Add(val);
                rxParamSuffix.Add(UnitSuffix(s));
                tip.SetToolTip(val, full + " · 当前接收值");
                SigItem it = new SigItem();
                it.Sig = s; it.Lamp = lamp; it.Text = l;
                rxItems.Add(it);
            }

            // --- 左中：429RX 离散量（取 RX 离散字中有效位定义）---
            List<LedRef> disc = new List<LedRef>();
            for (int i = 0; i < rx.Count; i++)
            {
                ArincSignal s = rx[i];
                if (IsAnalogSignal(s)) continue;
                for (int bit = 1; bit <= 32; bit++)
                {
                    string d = s.Bits[bit];
                    if (!IsMeaningfulBit(d)) continue;
                    LedRef r = new LedRef();
                    r.Sig = s; r.Bit = bit;
                    disc.Add(r);
                }
            }
            Panel discBlock = Block(20, 512, 372, 240, "429RX 离散指令位（下发）");
            pg.Controls.Add(discBlock);
            int dcols = disc.Count > 8 ? 2 : 1;
            if (dcols > disc.Count) dcols = Math.Max(1, disc.Count);
            int drows = (disc.Count + dcols - 1) / Math.Max(1, dcols);
            int dbw = (discBlock.Width - 10) / dcols - 4;
            int drh = 26;
            if (drows > 0 && (discBlock.Height - 30) / drows < drh) drh = (discBlock.Height - 30) / drows;
            if (drh < 22) drh = 22;
            for (int i = 0; i < disc.Count; i++)
            {
                LedRef r = disc[i];
                int c = i / Math.Max(1, drows), rr = i % Math.Max(1, drows);
                int x = 4 + c * (dbw + 4), y = 26 + rr * drh;
                LedButton lamp = MakeLamp(x + 2, y + (drh - 18) / 2);
                discBlock.Controls.Add(lamp);
                Label l = Ui.Label("", x + 24, y, dbw - 26, Ui.LabelH);
                l.Font = Ui.FS;
                string full = BitDesc(r.Sig, r.Bit);
                l.Text = FitText(full, l.Font, l.Width - 2);
                tip.SetToolTip(l, r.Sig.Name + " · 位" + r.Bit + "：" + full);
                discBlock.Controls.Add(l);
                r.Lamp = lamp;
                rxDiscLeds.Add(r);
            }
            if (disc.Count == 0)
            {
                Label none = Ui.Label("（本协议 RX 字无离散位定义）", 6, 28, 340, Ui.LabelH);
                none.Font = Ui.FS; none.ForeColor = Ui.Sub;
                discBlock.Controls.Add(none);
            }

            // --- 中间：429RX 下发状态（每个 RX 字一行：灯 + 标号名称 + 状态）---
            Panel stateBlock = Block(426, 512, 366, 240, "429RX 下发状态（校验/SSM）");
            pg.Controls.Add(stateBlock);
            int srh = 26;
            if (nRx > 0 && (stateBlock.Height - 30) / nRx < srh) srh = (stateBlock.Height - 30) / nRx;
            if (srh < 22) srh = 22;
            for (int i = 0; i < nRx; i++)
            {
                ArincSignal s = rx[i];
                int y = 26 + i * srh;
                LedButton lamp = MakeLamp(6, y + (srh - 16) / 2);
                stateBlock.Controls.Add(lamp);
                Label l = Ui.Label("", 30, y, 236, Ui.LabelH);
                l.Font = Ui.FS;
                string full = s.LabelOct + " " + s.Name;
                l.Text = FitText(full, l.Font, l.Width - 2);
                tip.SetToolTip(l, full);
                stateBlock.Controls.Add(l);
                Label st = Ui.Label("", 272, y, 88, Ui.LabelH);
                st.Font = Ui.FS; st.ForeColor = Ui.Sub;
                stateBlock.Controls.Add(st);
                SigItem it = new SigItem();
                it.Sig = s; it.Lamp = lamp; it.Text = l; it.State = st; it.LastState = "";
                rxStateItems.Add(it);
            }

            // --- 右：子选项卡「显示模拟量 / 接收字表」（同老界面 上传模拟量/发送参数 位置）---
            subTabs = new TabControl();
            subTabs.Location = new Point(806, 78); subTabs.Size = new Size(861, 592);
            subTabs.Font = Ui.FS;
            pg.Controls.Add(subTabs);
            TabPage sp1 = new TabPage("显示模拟量");
            sp1.BackColor = Ui.Face; sp1.Padding = new Padding(0);
            TabPage sp2 = new TabPage("接收字表");
            sp2.BackColor = Ui.Face; sp2.Padding = new Padding(0);
            TabPage sp3 = new TabPage("发送参数");
            sp3.BackColor = Ui.Face; sp3.Padding = new Padding(0);
            subTabs.TabPages.Add(sp1); subTabs.TabPages.Add(sp2); subTabs.TabPages.Add(sp3);
            Fp.StyleTabs(subTabs, 140, 28);
            BuildAnalogSubPage(sp1);
            BuildRxGridPage(sp2);
            sendPanel = new Aircraft429SendPanel(proto);
            sendPanel.Dock = DockStyle.Fill;
            sp3.Controls.Add(sendPanel);
            if (StartSub > 0 && StartSub < subTabs.TabPages.Count) subTabs.SelectedIndex = StartSub;

            // --- 429接收统计（同老界面 APSC包头信息 位置）---
            Panel statBlock = Block(832, 674, 756, 84, "429接收统计");
            pg.Controls.Add(statBlock);
            string[] caps = { "接收字数", "有效字数", "校验错", "超限字数", "SSM异常", "无数据" };
            int scw = (statBlock.Width - 12) / 6;
            for (int i = 0; i < 6; i++)
            {
                int x = 6 + i * scw;
                Label c = Ui.Label(caps[i], x, 26, scw - 8, 20);
                c.Font = Ui.FS;
                statBlock.Controls.Add(c);
                Label v = Box(x + 2, 46, scw - 14, 26, 0);
                v.Text = "0";
                statBlock.Controls.Add(v);
                statBoxes[i] = v;
            }

            // --- 429RX 下发字条（标号表头 + 当前值一行）---
            txStripBlock = Block(20, 770, 1330, 80, "429RX 下发字条（标号 / 当前值）");
            txStripBlock.Paint += delegate(object s, PaintEventArgs e) { PaintTxStrip(e.Graphics, (Control)s); };
            pg.Controls.Add(txStripBlock);

            // --- 右下两个数值框（同老界面 左/右ATS引气伺服阀 位置）---
            Label v1;
            pg.Controls.Add(NumBox("RX已下发字数", 1370, 776, 140, 54, 0, out v1));
            labRxValid2 = v1; labRxValid2.Text = "0/0";
            Label v2;
            pg.Controls.Add(NumBox("TX已回传字数", 1520, 776, 140, 54, 0, out v2));
            labTxCount2 = v2; labTxCount2.Text = "0/0";

            // --- 底栏：年/月/日 + 时/分/秒 + 发送字数 + 发送 + 电压设置 + 供电电压/电流 + APSC电源 + 数据包确认字 ---
            BuildBottomBar(pg);
        }

        // 同老界面「显示模拟量」：名称在上、数值框在下，4 列铺满；列数按条数自动取（少则 2 列更饱满）
        private void BuildAnalogSubPage(TabPage sp)
        {
            Panel blk = Block(5, 6, 845, 540, "显示模拟量（429TX 模拟量，APU→飞机）");
            sp.Controls.Add(blk);
            int n = txAnalog.Count;
            int cols = n <= 8 ? 1 : (n <= 16 ? 2 : 4);
            if (cols > n) cols = Math.Max(1, n);
            int rows = (n + cols - 1) / Math.Max(1, cols);
            if (rows < 1) rows = 1;
            int cw = (blk.Width - 16) / cols;
            int rh = (blk.Height - 36) / rows;
            if (rh > 62) rh = 62;
            if (rh < 42) rh = 42;
            for (int i = 0; i < n; i++)
            {
                int c = i % cols, r = i / cols;
                int x = 10 + c * cw, y = 32 + r * rh;
                ArincSignal s = txAnalog[i];
                Label name = Ui.Label("", x + 4, y, cw - 16, Ui.LabelH);
                name.Font = Ui.FS;
                string full = s.LabelOct + "  " + s.Name;
                name.Text = FitText(full, name.Font, name.Width - 2);
                tip.SetToolTip(name, full + " · 范围 " + FormatRange(s.Range) + UnitSuffix(s));
                blk.Controls.Add(name);
                Label val = Box(x + 8, y + 25, cw - 30, 26, 1);
                val.Text = "--";
                blk.Controls.Add(val);
                subAnalogVals.Add(val);
                subAnalogSuffix.Add(UnitSuffix(s));
            }
        }

        private void BuildRxGridPage(TabPage sp)
        {
            string[] headers = { "标号", "信号名称", "当前值", "单位", "SSM", "原始字(HEX)", "校验", "更新时间" };
            float[] wts = { 58, 176, 80, 98, 62, 112, 56, 84 };
            bool[] ctr = { true, false, true, true, true, true, true, true };
            rxGrid = MakeGrid(5, 8, 847, 540, headers, wts, ctr);
            sp.Controls.Add(rxGrid);
            for (int i = 0; i < rx.Count; i++)
            {
                ArincSignal s = rx[i];
                rxGrid.Rows.Add(s.LabelOct, s.Name, "", CompactUnit(CleanUnit(s.Unit)), "", "", "", "");
            }
            rxGrid.ClearSelection();
            if (rxGrid.Rows.Count > 0) rxGrid.CurrentCell = null;
        }

        private void BuildBottomBar(TabPage pg)
        {
            // 年/月/日
            Panel dc = Cluster("年/月/日", 8, 852, 240, 56);
            pg.Controls.Add(dc);
            Panel dci = (Panel)dc.Tag;
            int cw = (240 - 4) / 3;
            int dh = Math.Max(20, dci.Height - 3);
            for (int i = 0; i < 3; i++)
            {
                Label b = Box(2 + i * cw, 1, cw - 6, dh, 0);
                b.Text = "00";
                dci.Controls.Add(b);
                dtDate[i] = b;
            }
            // 时/分/秒
            Panel tc = Cluster("时/分/秒", 254, 852, 240, 56);
            pg.Controls.Add(tc);
            Panel tci = (Panel)tc.Tag;
            for (int i = 0; i < 3; i++)
            {
                Label b = Box(2 + i * cw, 1, cw - 6, dh, 0);
                b.Text = "00";
                tci.Controls.Add(b);
                dtTime[i] = b;
            }
            // 发送字数（对应老界面 附加数据段<RIU4B> 位置）
            Panel sc = Cluster("发送字数", 496, 856, 160, 48);
            pg.Controls.Add(sc);
            Label scv = Box(2, 1, 156, 22, 0);
            scv.Font = Ui.FS; scv.Text = "0";
            ((Panel)sc.Tag).Controls.Add(scv);
            labSendCount = scv;

            // 发送<429>（同老界面 发送<RIU4B>）
            btnSend = new LedButton();
            btnSend.KeyButton = true;
            btnSend.Text = "发送"; btnSend.Font = Ui.FS;
            btnSend.Location = new Point(662, 864); btnSend.Size = new Size(60, 32);
            btnSend.BackColor = Ui.Face; btnSend.Cursor = Cursors.Hand;
            btnSend.Click += delegate { OnSendClick(); };
            pg.Controls.Add(btnSend);

            // 电压设置（可输入，同老界面）
            Label setV;
            Panel vset = NumBox("电压设置", 730, 852, 140, 56, 1, out setV);
            pg.Controls.Add(vset);
            // 底下那层数值框同步显示设定值（文本框在上层负责输入；截图/遮挡时也能看到当前设定）
            labVoltSetBox = setV;
            setV.Font = Ui.FV; setV.TextAlign = ContentAlignment.MiddleRight;
            setV.Text = Devices.Power.SetVoltage.ToString("0.00", Inv);
            tbVoltSet = new TextBox();
            tbVoltSet.Font = Ui.FV; tbVoltSet.TextAlign = HorizontalAlignment.Right;
            tbVoltSet.BorderStyle = BorderStyle.Fixed3D;
            tbVoltSet.TabStop = false;   // 不抢初始焦点（点选后仍可输入）
            tbVoltSet.Text = Devices.Power.SetVoltage.ToString("0.00", Inv);
            tbVoltSet.Bounds = new Rectangle(0, 28, 140, 28);
            vset.Controls.Add(tbVoltSet);
            tbVoltSet.BringToFront();
            tbVoltSet.KeyDown += delegate(object s, KeyEventArgs e) { if (e.KeyCode == Keys.Enter) ApplyVoltSet(); };
            tbVoltSet.Leave += delegate { ApplyVoltSet(); };

            // APSC供电电压(V) / APSC供电电流(A)
            Label lv;
            pg.Controls.Add(NumBox("APSC供电电压(V)", 876, 852, 144, 56, 1, out lv));
            labVolt = lv; labVolt.Text = "0.00 V";
            Label lc;
            pg.Controls.Add(NumBox("APSC供电电流(A)", 1026, 852, 144, 56, 1, out lc));
            labCurr = lc; labCurr.Text = "0.00 A";

            // APSC电源（同老界面）：点击先确认「是否打开28V供电？/是否给产品下电？」，
            // 取消回写按钮与状态栏；确认后执行 28V 上下电（复刻原 电源按钮交互.vi）
            ledPower = new LedButton();
            ledPower.Round = true;
            ledPower.Location = new Point(1176, 864); ledPower.Size = new Size(120, 36);
            ledPower.Font = Ui.FS; ledPower.BackColor = Ui.FpLedOff;
            ledPower.Text = ApscPowerFlow.PowerCaption(Devices.Power.Output); ledPower.Cursor = Cursors.Hand;
            ledPower.Click += delegate
            {
                ApscPowerFlow.Toggle(
                    delegate(string q) { return ApscPowerFlow.Confirm(this, q); },
                    delegate(string m) { ApscPowerFlow.NotifyStatus(this, m); },
                    delegate
                    {
                        ledPower.Text = ApscPowerFlow.PowerCaption(Devices.Power.Output);
                        SetLed(ledPower, Devices.Power.Output);
                    });
            };
            pg.Controls.Add(ledPower);

            // 数据包确认字
            Label conf;
            pg.Controls.Add(NumBox("数据包确认字", 1300, 852, 180, 56, 0, out conf));
            labConfirm = conf; labConfirm.Text = "--";
        }

        // ---------- 第 2 页：429TX_发送字表（全部 TX 字：模拟量 / 状态字 / 故障维护字）----------
        private void BuildTxTablePage(TabPage pg)
        {
            Panel tb = Block(16, 40, 1640, 860, "429TX 回传字表（APU→飞机，ECU 回传，本机接收）");
            pg.Controls.Add(tb);
            string[] headers = { "标号", "信号名称", "类别", "当前值", "单位", "范围", "分辨率", "周期ms", "原始字(HEX)" };
            float[] wts = { 54, 214, 68, 96, 100, 140, 84, 58, 116 };
            bool[] ctr = { true, false, true, true, true, false, true, true, true };
            txTable = MakeGrid(2, 26, 1636, 830, headers, wts, ctr);
            tb.Controls.Add(txTable);
            for (int i = 0; i < tx.Count; i++)
            {
                ArincSignal s = tx[i];
                int r = txTable.Rows.Add(s.LabelOct, s.Name, CategoryOf(s), s.RawWord == 0 ? "--" : FmtValue(s),
                    CompactUnit(CleanUnit(s.Unit)), FormatRange(s.Range), FormatLsb(s.Lsb), s.Period,
                    s.RawWord == 0 ? "" : "0x" + s.RawWord.ToString("X8"));
                txTable.Rows[r].Tag = s;
            }
            txTable.ClearSelection();
            if (txTable.Rows.Count > 0) txTable.CurrentCell = null;
        }

        private string CategoryOf(ArincSignal s)
        {
            for (int i = 0; i < txAnalog.Count; i++) if (txAnalog[i] == s) return "模拟量";
            for (int i = 0; i < txStatus.Count; i++) if (txStatus[i] == s) return "状态字";
            return "故障/维护";
        }

        // ---------- 第 3 页：429TX_状态字（同老界面「状态字」页：32 位逐位灯格）----------
        private void BuildStatusPage(TabPage pg)
        {
            Panel blk = Block(16, 40, 1640, 860, "429TX 状态字（逐位显示，绿色=置位）");
            pg.Controls.Add(blk);
            int n = txStatus.Count;
            if (n == 0)
            {
                Label none = Ui.Label("（本协议无状态字）", 12, 36, 400, Ui.LabelH);
                none.Font = Ui.FS; none.ForeColor = Ui.Sub;
                blk.Controls.Add(none);
                return;
            }
            int cw = (blk.Width - 16) / n;
            if (cw > 420) cw = 420;   // 同老界面状态字单列宽（字少时不把一列拉得过宽）
            int y0 = 84;
            int rh = (blk.Height - y0 - 6) / 32;
            if (rh > 24) rh = 24;
            if (rh < 20) rh = 20;
            for (int w = 0; w < n; w++)
            {
                ArincSignal s = txStatus[w];
                int x = 8 + w * cw;
                Label h = Ui.Label("", x + 4, 26, cw - 10, 24);
                h.Font = Ui.FB; h.ForeColor = Ui.Nav;
                string ht = s.Name + "（" + s.LabelOct + "）";
                h.Text = FitText(ht, h.Font, h.Width - 2);
                tip.SetToolTip(h, ht + " · TX 状态字");
                blk.Controls.Add(h);
                Label raw = Ui.Label("", x + 4, 50, cw - 10, 22);
                raw.Font = Ui.FS; raw.ForeColor = Ui.Sub;
                raw.Text = "原始字 0x00000000  SSM -  置位 0/32";
                blk.Controls.Add(raw);
                statusRawLabels.Add(raw);
                for (int bit = 1; bit <= 32; bit++)
                {
                    int y = y0 + (bit - 1) * rh;
                    LedButton lamp = MakeLamp(x + 8, y + (rh - 16) / 2);
                    blk.Controls.Add(lamp);
                    Label d = Ui.Label("", x + 28, y, cw - 36, Ui.LabelH);
                    d.Font = Ui.FS;
                    string full = BitDesc(s, bit);
                    if (full.Length == 0) full = "—";
                    d.Text = FitText(full, d.Font, d.Width - 2);
                    tip.SetToolTip(d, s.Name + " · 位" + bit + "：" + full);
                    blk.Controls.Add(d);
                    LedRef r = new LedRef();
                    r.Sig = s; r.Bit = bit; r.Lamp = lamp;
                    statusLeds.Add(r);
                }
            }
        }

        // ---------- 第 4 页：429TX_故障字（同老界面「故障字」页：左列表 + 32 位灯格）----------
        private void BuildFaultPage(TabPage pg)
        {
            Panel lb = Block(12, 40, 330, 860, "故障 / 维护字");
            pg.Controls.Add(lb);
            string[] headers = { "标号", "名称", "置位" };
            float[] wts = { 56, 196, 52 };
            bool[] ctr = { true, false, true };
            faultList = MakeGrid(2, 26, 326, 830, headers, wts, ctr);
            lb.Controls.Add(faultList);
            for (int i = 0; i < txFault.Count; i++)
                faultList.Rows.Add(txFault[i].LabelOct, txFault[i].Name, "0");
            faultList.MultiSelect = false;
            faultList.SelectionChanged += delegate { OnFaultSelChanged(); };

            Panel rb = Block(352, 40, 1304, 860, "故障字位定义（1~32 位，绿色=置位）");
            labFaultTitle = (Label)rb.Tag;
            pg.Controls.Add(rb);
            labFaultDetail = Ui.Label("", 8, 26, 1280, 24);
            labFaultDetail.Font = Ui.FS; labFaultDetail.ForeColor = Ui.Sub;
            rb.Controls.Add(labFaultDetail);

            int cw = (rb.Width - 16) / 2;
            int y0 = 58;
            int rh = (rb.Height - y0 - 6) / 16;
            if (rh > 48) rh = 48;
            for (int i = 0; i < 32; i++)
            {
                int col = i / 16, row = i % 16;
                int x = 8 + col * cw, y = y0 + row * rh;
                Label bn = Ui.Label((i + 1).ToString("00"), x + 4, y + (rh - 22) / 2, 30, 22);
                bn.Font = Ui.FS; bn.ForeColor = Ui.Sub; bn.TextAlign = ContentAlignment.MiddleRight;
                rb.Controls.Add(bn);
                LedButton lamp = MakeLamp(x + 40, y + (rh - 16) / 2);
                rb.Controls.Add(lamp);
                Label d = Ui.Label("", x + 62, y + (rh - 22) / 2, cw - 70, 22);
                d.Font = Ui.FS;
                rb.Controls.Add(d);
                LedRef r = new LedRef();
                r.Bit = i + 1; r.Lamp = lamp;
                faultLeds.Add(r);
                faultBitDescs.Add(d);
            }
            if (txFault.Count > 0)
            {
                faultSel = 0;
                ApplyFaultWord(txFault[0]);
                faultList.Rows[0].Selected = true;
            }
            else
            {
                SetText(labFaultDetail, "（本协议无故障/维护字）");
            }
        }

        private void OnFaultSelChanged()
        {
            if (faultList == null || txFault.Count == 0) return;
            int r = faultList.CurrentRow == null ? -1 : faultList.CurrentRow.Index;
            if (r < 0 || r >= txFault.Count) return;
            faultSel = r;
            ApplyFaultWord(txFault[r]);
            UpdateFaultLeds();
        }

        private void ApplyFaultWord(ArincSignal s)
        {
            SetText(labFaultTitle, "故障字位定义 － " + s.Name + "（" + s.LabelOct + "）");
            for (int i = 0; i < 32; i++)
            {
                LedRef r = faultLeds[i];
                r.Sig = s;
                string full = BitDesc(s, i + 1);
                if (full.Length == 0) full = "—";
                Label d = faultBitDescs[i];
                SetText(d, FitText(full, d.Font, d.Width - 2));
                tip.SetToolTip(d, s.Name + " · 位" + (i + 1) + "：" + full);
            }
        }

        private void UpdateFaultLeds()
        {
            if (txFault.Count == 0) return;
            if (faultSel < 0 || faultSel >= txFault.Count) faultSel = 0;
            ArincSignal s = txFault[faultSel];
            SetText(labFaultDetail, s.RawWord == 0
                ? s.Name + "（" + s.LabelOct + "） · 未收到数据（协议未激活或未收发）"
                : s.Name + "（" + s.LabelOct + "） · 原始字 0x" + s.RawWord.ToString("X8") +
                  " · 置位 " + BitCount(s.RawWord) + "/32");
            for (int i = 0; i < 32; i++)
                SetLed(faultLeds[i].Lamp, (s.RawWord & (1u << i)) != 0);
        }

        // ---------- 第 5 页：429_信号定义 ----------
        private void BuildSignalTablePage(TabPage pg)
        {
            string[] headers = { "方向", "标号", "信号名称", "范围", "单位", "分辨率", "周期ms", "码制", "信号类型", "源", "目标", "当前值" };
            float[] wts = { 44, 46, 190, 136, 96, 76, 58, 60, 62, 78, 186, 74 };
            bool[] ctr = { true, true, false, false, true, true, true, true, true, false, false, true };
            sigTable = MakeGrid(16, 40, 1640, 860, headers, wts, ctr);
            pg.Controls.Add(sigTable);
            for (int i = 0; i < all.Count; i++)
            {
                ArincSignal s = all[i];
                int r = sigTable.Rows.Add(s.Direction, s.LabelOct, s.Name, FormatRange(s.Range),
                    CompactUnit(CleanUnit(s.Unit)), FormatLsb(s.Lsb), s.Period, CleanDash(s.Code), CleanDash(s.SigType),
                    CleanDash(s.Source), CleanDash(s.Target), "");
                sigTable.Rows[r].Tag = s;
            }
            sigTable.ClearSelection();
            if (sigTable.Rows.Count > 0) sigTable.CurrentCell = null;
        }

        // ---------- 第 6 页：429_位定义（左选字，右看 1~32 位说明）----------
        private void BuildBitTablePage(TabPage pg)
        {
            Panel lb = Block(12, 40, 330, 860, "信号字列表");
            pg.Controls.Add(lb);
            string[] headers = { "方向", "标号", "信号名称" };
            float[] wts = { 44, 54, 200 };
            bool[] ctr = { true, true, false };
            wordList = MakeGrid(2, 26, 326, 830, headers, wts, ctr);
            lb.Controls.Add(wordList);
            for (int i = 0; i < all.Count; i++)
                wordList.Rows.Add(all[i].Direction, all[i].LabelOct, all[i].Name);
            wordList.MultiSelect = false;
            wordList.SelectionChanged += delegate { OnWordSelChanged(); };

            Panel rb = Block(352, 40, 1304, 860, "位定义（1~32 位）");
            labBitTitle = (Label)rb.Tag;
            pg.Controls.Add(rb);
            string[] bh = { "位", "位说明" };
            float[] bw = { 44, 1240 };
            bool[] bc = { true, false };
            bitTable = MakeGrid(2, 26, 1300, 830, bh, bw, bc);
            bitTable.RowTemplate.Height = 24;
            bitTable.ColumnHeadersHeight = 30;
            bitTable.DefaultCellStyle.Font = Ui.FS;
            bitTable.ColumnHeadersDefaultCellStyle.Font = Ui.FB;
            rb.Controls.Add(bitTable);
            if (all.Count > 0)
            {
                bitSel = -1;
                wordList.Rows[0].Selected = true;
                OnWordSelChanged();
            }
        }

        private void OnWordSelChanged()
        {
            if (wordList == null || wordList.CurrentRow == null) return;
            int r = wordList.CurrentRow.Index;
            if (r < 0 || r >= all.Count) return;
            if (r == bitSel && bitTable.Rows.Count == 32) return;
            bitSel = r;
            ArincSignal s = all[r];
            bitTable.Rows.Clear();
            for (int bit = 1; bit <= 32; bit++)
            {
                string d = BitDesc(s, bit);
                bitTable.Rows.Add(bit.ToString("00"), d.Length == 0 ? "—" : d);
            }
            SetText(labBitTitle, "位定义 － " + s.Direction + " " + s.LabelOct + " " + s.Name + "（1~32 位）");
        }

        // ============================================================
        // 小构件（与老界面 LabVIEW 风格一致）
        // ============================================================
        private Panel Block(int x, int y, int w, int h, string title)
        {
            Panel p = new Panel();
            p.Location = new Point(x, y); p.Size = new Size(w, h);
            p.BackColor = Ui.Face;
            Label t = new Label();
            t.Text = title; t.Font = Ui.F; t.ForeColor = Ui.Nav; t.BackColor = Color.Transparent;
            t.Location = new Point(8, 0); t.Size = new Size(Math.Max(20, w - 12), Ui.LabelH);
            t.TextAlign = ContentAlignment.MiddleLeft; t.UseCompatibleTextRendering = false;
            p.Controls.Add(t);
            p.Tag = t;
            p.Paint += delegate(object s, PaintEventArgs e)
            {
                Control c = (Control)s;
                if (c.Width < 8) return;
                using (Pen pen = new Pen(Ui.Sh2)) e.Graphics.DrawLine(pen, 0, Ui.LabelH - 1, c.Width, Ui.LabelH - 1);
                using (SolidBrush b = new SolidBrush(Ui.Nav)) e.Graphics.FillRectangle(b, 0, 0, 3, Ui.LabelH - 1);
            };
            return p;
        }

        private Label Box(int x, int y, int w, int h, int align)
        {
            Label l = new Label();
            l.Location = new Point(x, y); l.Size = new Size(w, h);
            l.Font = Ui.FV; l.BackColor = Ui.FieldBg; l.ForeColor = Ui.Text;
            l.BorderStyle = BorderStyle.Fixed3D;
            l.TextAlign = align == 1 ? ContentAlignment.MiddleRight
                        : (align == 2 ? ContentAlignment.MiddleLeft : ContentAlignment.MiddleCenter);
            l.Padding = align == 1 ? new Padding(0, 0, 4, 0) : (align == 2 ? new Padding(4, 0, 0, 0) : new Padding(0));
            l.UseCompatibleTextRendering = false;
            l.Text = "";
            return l;
        }

        // 名称在上、凹陷数值框在下的数值控件（同 Fp.Num 的 capTop 排法）
        private Panel NumBox(string caption, int x, int y, int w, int h, int align, out Label val)
        {
            Panel p = new Panel();
            p.Location = new Point(x, y); p.Size = new Size(w, h);
            p.BackColor = Ui.Face;
            Label cap = new Label();
            cap.Text = caption; cap.Font = Ui.F; cap.ForeColor = Ui.Text;
            cap.BackColor = Color.Transparent; cap.UseCompatibleTextRendering = false;
            cap.Location = new Point(0, 0); cap.Size = new Size(w, 26);
            cap.TextAlign = ContentAlignment.MiddleLeft;
            p.Controls.Add(cap);
            // 名称与数值框之间留 2px 空隙，数值框至少 24 高，缩放后文字上下不被裁
            val = Box(0, 28, w, Math.Max(24, h - 28), align);
            p.Controls.Add(val);
            return p;
        }

        // 同老界面 stdClust 矮簇（标题在上 + 蚀刻内框）
        private Panel Cluster(string caption, int x, int y, int w, int h)
        {
            Panel g = new Panel();
            g.Location = new Point(x, y); g.Size = new Size(w, h); g.BackColor = Ui.Face;
            Label t = new Label();
            t.Text = caption; t.Font = Ui.FS; t.ForeColor = Ui.Nav; t.BackColor = Ui.Face;
            t.Location = new Point(4, 0); t.Size = new Size(w - 8, 24);
            t.TextAlign = ContentAlignment.MiddleLeft; t.UseCompatibleTextRendering = false;
            g.Controls.Add(t);
            Panel inner = new Panel();
            inner.Location = new Point(0, 24); inner.Size = new Size(w, h - 24); inner.BackColor = Ui.Face;
            inner.Paint += delegate(object s, PaintEventArgs e)
            {
                Control ip = (Control)s;
                Ui.Etch(e.Graphics, ip.Width, ip.Height);
            };
            g.Controls.Add(inner);
            g.Tag = inner;
            return g;
        }

        // 同老界面 indArr（标题在上 + 只读多行文本框）
        private TextBox TextArea(string caption, int x, int y, int w, int h)
        {
            Panel box = new Panel();
            box.Location = new Point(x, y); box.Size = new Size(w, h); box.BackColor = Ui.Face;
            Label cap = new Label();
            cap.Text = caption; cap.Font = Ui.F; cap.ForeColor = Ui.Text;
            cap.BackColor = Color.Transparent; cap.UseCompatibleTextRendering = false;
            cap.Location = new Point(0, 0); cap.Size = new Size(w, 26);
            box.Controls.Add(cap);
            TextBox t = new TextBox();
            t.Location = new Point(0, 28); t.Size = new Size(w, h - 28);
            t.Multiline = true; t.ScrollBars = ScrollBars.Vertical; t.ReadOnly = true;
            t.Font = Ui.FS; t.BorderStyle = BorderStyle.Fixed3D;
            t.BackColor = Color.White; t.ForeColor = Ui.Text;
            box.Controls.Add(t);
            Controls.Add(box);
            return t;
        }

        private LedButton MakeLamp(int x, int y)
        {
            LedButton b = new LedButton();
            b.Round = true;
            b.Text = "";
            b.Location = new Point(x, y); b.Size = new Size(18, 18);
            b.BackColor = Ui.FpLedOff;
            return b;
        }

        private DataGridView MakeGrid(int x, int y, int w, int h, string[] headers, float[] weights, bool[] center)
        {
            DataGridView g = new DataGridView();
            g.Location = new Point(x, y); g.Size = new Size(w, h);
            g.ReadOnly = true;
            g.AllowUserToAddRows = false; g.AllowUserToDeleteRows = false;
            g.AllowUserToResizeRows = false; g.RowHeadersVisible = false;
            g.BackgroundColor = Color.White; g.BorderStyle = BorderStyle.Fixed3D;
            g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            g.EnableHeadersVisualStyles = false;
            g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            g.ColumnHeadersHeight = 32;
            g.ColumnHeadersDefaultCellStyle.BackColor = Ui.Head;
            g.ColumnHeadersDefaultCellStyle.ForeColor = Ui.Nav;
            g.ColumnHeadersDefaultCellStyle.SelectionBackColor = Ui.Head;
            g.ColumnHeadersDefaultCellStyle.SelectionForeColor = Ui.Nav;
            g.ColumnHeadersDefaultCellStyle.Font = Ui.FB;
            g.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            g.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.False;
            g.DefaultCellStyle.Font = Ui.FS;
            g.DefaultCellStyle.ForeColor = Ui.Text;
            g.DefaultCellStyle.BackColor = Color.White;
            g.DefaultCellStyle.SelectionBackColor = Color.FromArgb(206, 228, 247);
            g.DefaultCellStyle.SelectionForeColor = Ui.Text;
            g.DefaultCellStyle.WrapMode = DataGridViewTriState.False;
            g.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 249, 250);
            g.GridColor = Color.FromArgb(222, 222, 222);
            g.RowTemplate.Height = 28;
            g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            g.ShowCellToolTips = true;
            for (int i = 0; i < headers.Length; i++)
            {
                DataGridViewColumn col = new DataGridViewTextBoxColumn();
                col.HeaderText = headers[i];
                col.FillWeight = weights != null && i < weights.Length ? weights[i] : 100;
                col.MinimumWidth = 24;
                col.SortMode = DataGridViewColumnSortMode.NotSortable;
                col.DefaultCellStyle.Alignment = (center != null && i < center.Length && center[i])
                    ? DataGridViewContentAlignment.MiddleCenter : DataGridViewContentAlignment.MiddleLeft;
                col.DefaultCellStyle.Padding = new Padding(4, 0, 4, 0);
                g.Columns.Add(col);
            }
            return g;
        }

        // ============================================================
        // 刷新
        // ============================================================
        public void RefreshAll()
        {
            lastRxVer = lastTxVer = lastTxAnalogVer = lastTxTableVer = -1;
            lastStatusVer = lastFaultVer = lastSigTableVer = -1;
            lastActive = (ProtocolRepo.ActiveProtocol == proto);
            RefreshChrome();
            RefreshCurrentTab(true);
        }

        public void RefreshValues()
        {
            tick++;
            try
            {
                if (sendPanel != null && !sendPanel.IsDisposed) sendPanel.RefreshLive();
                if (tick == 1 && tabs != null && tabs.CanFocus) tabs.Select();
                // 当前生效协议变化（协议版本真切换/界面切换）→ 清各页缓存，整页按激活状态重刷
                bool act = (ProtocolRepo.ActiveProtocol == proto);
                if (act != lastActive)
                {
                    lastActive = act;
                    lastRxVer = lastTxVer = lastTxAnalogVer = lastTxTableVer = -1;
                    lastStatusVer = lastFaultVer = lastSigTableVer = -1;
                    RefreshChrome();
                    RefreshCurrentTab(true);
                    return;
                }
                RefreshChrome();
                RefreshCurrentTab(false);
            }
            catch (Exception ex)
            {
                if (tick % 50 == 1) App.CrashLog("新版界面刷新异常", ex);
            }
        }

        private void RefreshChrome()
        {
            // 顶栏：试验状态灯 + 试验时间
            bool on;
            if (VarBus.TryGetBool("试验状态", out on))
            {
                SetLed(ledTest, on);
                SetText(ledTest, on ? "试验中" : "未开始试验");
            }
            object raw = VarBus.Get("试验时间");
            string ts = "--:--:--";
            if (raw is double)
            {
                double sec = (double)raw; if (sec < 0) sec = 0;
                ts = TimeSpan.FromSeconds(sec).ToString("hh\\:mm\\:ss");
            }
            else if (raw is int)
            {
                int sec = (int)raw; if (sec < 0) sec = 0;
                ts = TimeSpan.FromSeconds(sec).ToString("hh\\:mm\\:ss");
            }
            SetText(labTestTime, ts);

            // 右列
            SetText(labProtoVer, proto);
            UpdateRightText();

            if (VarBus.TryGetBool("APSC参数显示", out on)) SetLed(ledParamShow, on);
            double d;
            SetText(labVolt, VarBus.TryGetDouble("APSC供电电压(V)", out d) ? d.ToString("0.00", Inv) + " V" : "0.00 V");
            double d2;
            SetText(labCurr, VarBus.TryGetDouble("APSC供电电流(A)", out d2) ? d2.ToString("0.00", Inv) + " A" : "0.00 A");
            if (VarBus.TryGetBool("APSC电源", out on)) SetLed(ledPower, on);
            if (ledPower != null)
            {
                string cap = ApscPowerFlow.PowerCaption(Devices.Power.Output);
                if (ledPower.Text != cap) ledPower.Text = cap;
            }
            if (ledParamShow != null)
            {
                string pcap = ApscPowerFlow.ParamCaption(on);
                if (VarBus.TryGetBool("APSC参数显示", out on)) pcap = ApscPowerFlow.ParamCaption(on);
                if (ledParamShow.Text != pcap) ledParamShow.Text = pcap;
            }
            string cs;
            SetText(labConfirm, VarBus.TryGet("数据包确认字", out cs) && cs.Length > 0 ? cs : "0.00");

            // 底栏系统时钟（年/月/日 · 时/分/秒）
            DateTime n = DateTime.Now;
            int key = n.DayOfYear * 86400 + n.Hour * 3600 + n.Minute * 60 + n.Second;
            if (key != lastClockKey)
            {
                lastClockKey = key;
                SetText(dtDate[0], n.Year.ToString("0000"));
                SetText(dtDate[1], n.Month.ToString("00"));
                SetText(dtDate[2], n.Day.ToString("00"));
                SetText(dtTime[0], n.Hour.ToString("00"));
                SetText(dtTime[1], n.Minute.ToString("00"));
                SetText(dtTime[2], n.Second.ToString("00"));
            }
        }

        private void UpdateRightText()
        {
            long rv = SumVer(rx);
            string allLog = App.InitLog;
            if (allLog == null) allLog = "";
            if (rv == lastRightVer && allLog.Length == lastLogLen) return;
            lastRightVer = rv;

            int got = 0, valid = 0, pErr = 0, sErr = 0, over = 0;
            DateTime latest = DateTime.MinValue;
            for (int i = 0; i < rx.Count; i++)
            {
                ArincSignal s = rx[i];
                if (s.RawWord == 0) continue;
                got++;
                if (!s.ParityOk) pErr++;
                else if (s.SSM != 3) sErr++;
                if (Valid(s)) valid++;
                if (IsOverRange(s)) over++;
                if (s.UpdateTime > latest) latest = s.UpdateTime;
            }
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            sb.Append("RX 下发 ").Append(got).Append("/").Append(rx.Count).Append(" 字\r\n");
            sb.Append("有效 ").Append(valid).Append(" 校验 ").Append(pErr).Append("\r\n");
            sb.Append("SSM异 ").Append(sErr).Append(" 超限 ").Append(over).Append("\r\n");
            sb.Append("TX 回传 ").Append(tx.Count).Append(" 字\r\n");
            sb.Append("模拟 ").Append(txAnalog.Count).Append(" 状态 ").Append(txStatus.Count).Append("\r\n");
            sb.Append("故障 ").Append(txFault.Count).Append("\r\n");
            sb.Append("协议 ").Append(proto).Append("\r\n");
            if (latest != DateTime.MinValue) sb.Append("更新 ").Append(latest.ToString("HH:mm:ss"));
            SetText(tbStatus, sb.ToString());
            tbStatus.SelectionStart = 0;

            // 故障文本：故障/维护字里置位且有位说明的位
            System.Text.StringBuilder fb = new System.Text.StringBuilder();
            int total = 0, shown = 0;
            for (int i = 0; i < txFault.Count; i++)
            {
                ArincSignal s = txFault[i];
                uint w = s.RawWord;
                if (w == 0) continue;
                for (int bit = 1; bit <= 32; bit++)
                {
                    if ((w & (1u << (bit - 1))) == 0) continue;
                    if (BitDesc(s, bit).Length == 0) continue;
                    total++;
                    if (shown < 8)
                    {
                        if (shown > 0) fb.Append("\r\n");
                        fb.Append(s.Name).Append(" 位").Append(bit);
                        shown++;
                    }
                }
            }
            if (total == 0) fb.Append("无故障位置位");
            else if (total > shown) fb.Append("\r\n…共 ").Append(total).Append(" 项");
            SetText(tbFault, fb.ToString());
            tbFault.SelectionStart = 0;

            // 运行日志：取初始化/运行日志末尾若干行
            if (allLog.Length != lastLogLen)
            {
                lastLogLen = allLog.Length;
                string[] lines = allLog.Replace("\r\n", "\n").Split('\n');
                List<string> keep = new List<string>();
                for (int i = Math.Max(0, lines.Length - 30); i < lines.Length; i++)
                    if (lines[i].Trim().Length > 0) keep.Add(lines[i]);
                SetText(tbLog, string.Join("\r\n", keep.ToArray()));
                tbLog.SelectionStart = tbLog.Text.Length;
                tbLog.ScrollToCaret();
            }
        }

        private void RefreshCurrentTab(bool force)
        {
            if (tabs == null) return;
            int i = tabs.SelectedIndex;
            if (i == 0) RefreshRxPage(force);
            else if (i == 1) RefreshTxTable(force);
            else if (i == 2) RefreshStatusPage(force);
            else if (i == 3) RefreshFaultPage(force);
            else if (i == 4) RefreshSignalTable(force);
        }

        private void RefreshRxPage(bool force)
        {
            long v = SumVer(rx), tv = SumVer(tx);
            if (!force && v == lastRxVer && tv == lastTxVer) return;
            bool rxChanged = force || v != lastRxVer;
            bool txChanged = force || tv != lastTxVer;
            lastRxVer = v; lastTxVer = tv;

            int got = 0, valid = 0, pErr = 0, sErr = 0, over = 0, txGot = 0;
            for (int i = 0; i < rx.Count; i++)
            {
                ArincSignal s = rx[i];
                if (s.RawWord == 0) continue;
                got++;
                if (!s.ParityOk) pErr++;
                else if (s.SSM != 3) sErr++;
                if (Valid(s)) valid++;
                if (IsOverRange(s)) over++;
            }
            for (int i = 0; i < tx.Count; i++) if (tx[i].RawWord != 0) txGot++;
            lastRxGot = got; lastRxValid = valid; lastRxCount = rx.Count;

            bool active = (ProtocolRepo.ActiveProtocol == proto);
            ChanStatus st = CommHub.Arinc429.Status;
            SetLed(ledComm, active && st.Opened && !st.Failed && (st.Tx > 0 || got > 0) && (st.Rx > 0 || txGot > 0));

            // 下发状态条（发送按钮点亮后短暂显示发送结果；本协议未生效时显示未激活提示）
            if (!active)
            {
                string cur = ProtocolState.IsNew ? ProtocolState.NewName
                           : "老协议（" + CommHub.ProtocolVersionDisplayName() + "）";
                SetText(labRxStrip, "本界面协议未激活：当前生效 " + cur + "（系统→协议版本选择 可切换）");
                Color bgx = Color.FromArgb(255, 245, 204);
                if (labRxStrip.BackColor != bgx) labRxStrip.BackColor = bgx;
            }
            else if (DateTime.Now < sendFlash)
            {
                SetText(labRxStrip, "RX 下发状态<429>：已下发 " + got + " 个飞机侧字（" + protoShort + "，人工/时间/采集转发）");
                Color bg0 = Color.FromArgb(204, 236, 204);
                if (labRxStrip.BackColor != bg0) labRxStrip.BackColor = bg0;
            }
            else
            {
                SetText(labRxStrip, "RX 下发状态：已组字 " + got + "/" + rx.Count + " 字（有效 " + valid + "）");
                Color bg = (got > 0 && valid == rx.Count) ? Color.FromArgb(204, 236, 204)
                         : (got > 0 ? Color.FromArgb(255, 245, 204) : Color.FromArgb(226, 232, 238));
                if (labRxStrip.BackColor != bg) labRxStrip.BackColor = bg;
            }

            if (rxChanged)
            {
                for (int i = 0; i < rxItems.Count; i++)
                    SetLed(rxItems[i].Lamp, Valid(rxItems[i].Sig));
                for (int i = 0; i < rxDiscLeds.Count; i++)
                {
                    LedRef r = rxDiscLeds[i];
                    SetLed(r.Lamp, r.Sig.RawWord != 0 && (r.Sig.RawWord & (1u << (r.Bit - 1))) != 0);
                }
                for (int i = 0; i < rxStateItems.Count; i++)
                {
                    SigItem it = rxStateItems[i];
                    ArincSignal s = it.Sig;
                    SetLed(it.Lamp, Valid(s));
                    string stt; Color fc;
                    if (s.RawWord == 0) { stt = "无数据"; fc = Ui.Sub; }
                    else if (!s.ParityOk) { stt = "校验错"; fc = Ui.Err; }
                    else if (s.SSM != 3) { stt = s.SsmText; fc = Ui.Warn; }
                    else { stt = "正常"; fc = Ui.Ok; }
                    if (it.LastState != stt)
                    {
                        it.LastState = stt;
                        SetText(it.State, stt);
                        it.State.ForeColor = fc;
                    }
                }
                for (int i = 0; i < rxParamVals.Count && i < rx.Count; i++)
                {
                    ArincSignal s = rx[i];
                    if (s.RawWord == 0) { SetText(rxParamVals[i], "--"); continue; }
                    string sp = ArincCodec.SpecialText(s, s.RawWord, s.Value);
                    SetText(rxParamVals[i], sp != null ? sp : FmtValue(s) + rxParamSuffix[i]);
                }
                for (int i = 0; i < rx.Count && i < rxGrid.Rows.Count; i++)
                {
                    ArincSignal s = rx[i];
                    DataGridViewRow row = rxGrid.Rows[i];
                    SetCell(row.Cells[2], FmtRxText(s));
                    SetCell(row.Cells[4], s.RawWord == 0 ? "无数据" : s.SsmText);
                    SetCell(row.Cells[5], s.RawWord == 0 ? "" : "0x" + s.RawWord.ToString("X8"));
                    SetCell(row.Cells[6], s.RawWord == 0 ? "" : (s.ParityOk ? "正常" : "错误"));
                    SetCell(row.Cells[7], s.UpdateTime == DateTime.MinValue ? "" : s.UpdateTime.ToString("HH:mm:ss"));
                    Color ssmC = s.RawWord == 0 ? Ui.Sub : (s.SSM == 3 ? Ui.Ok : (s.SSM == 0 ? Ui.Err : Ui.Warn));
                    if (row.Cells[4].Style.ForeColor != ssmC) row.Cells[4].Style.ForeColor = ssmC;
                }
                SetText(statBoxes[0], got.ToString());
                SetText(statBoxes[1], valid.ToString());
                SetText(statBoxes[2], pErr.ToString());
                SetText(statBoxes[3], over.ToString());
                SetText(statBoxes[4], sErr.ToString());
                SetText(statBoxes[5], (rx.Count - got).ToString());
            }
            SetText(labRxValid2, got.ToString() + "/" + rx.Count);
            SetText(labTxCount2, txGot.ToString() + "/" + tx.Count);
            SetText(labSendCount, got.ToString() + "/" + rx.Count);
            if (txChanged)
            {
                // 右子页「显示模拟量」：TX 回传模拟量数值（未激活/未收到显示 --）
                for (int i = 0; i < subAnalogVals.Count && i < txAnalog.Count; i++)
                    SetText(subAnalogVals[i], (txAnalog[i].RawWord == 0 ? "--" : FmtValue(txAnalog[i])) + subAnalogSuffix[i]);
            }
            if (sendPanel != null) sendPanel.RefreshLive();
            if (txStripBlock != null) txStripBlock.Invalidate();
        }

        private void RefreshTxTable(bool force)
        {
            long vt = SumVer(tx);
            if (!force && vt == lastTxTableVer) return;
            lastTxTableVer = vt;
            for (int i = 0; i < txTable.Rows.Count; i++)
            {
                DataGridViewRow row = txTable.Rows[i];
                ArincSignal s = row.Tag as ArincSignal;
                if (s == null) continue;
                SetCell(row.Cells[3], s.RawWord == 0 ? "--" : FmtValue(s));
                SetCell(row.Cells[8], s.RawWord == 0 ? "" : "0x" + s.RawWord.ToString("X8"));
            }
        }

        private void RefreshStatusPage(bool force)
        {
            long v = SumVer(txStatus);
            if (!force && v == lastStatusVer) return;
            lastStatusVer = v;
            for (int i = 0; i < statusLeds.Count; i++)
            {
                LedRef r = statusLeds[i];
                SetLed(r.Lamp, (r.Sig.RawWord & (1u << (r.Bit - 1))) != 0);
            }
            for (int w = 0; w < txStatus.Count && w < statusRawLabels.Count; w++)
            {
                ArincSignal s = txStatus[w];
                if (s.RawWord == 0)
                    SetText(statusRawLabels[w], "未收到数据（协议未激活或未收发）");
                else
                    SetText(statusRawLabels[w], "原始字 0x" + s.RawWord.ToString("X8") + "  SSM " + s.SsmText +
                        "  置位 " + BitCount(s.RawWord) + "/32");
            }
        }

        private void RefreshFaultPage(bool force)
        {
            long v = SumVer(txFault);
            if (!force && v == lastFaultVer) return;
            lastFaultVer = v;
            for (int i = 0; i < txFault.Count && i < faultList.Rows.Count; i++)
                SetCell(faultList.Rows[i].Cells[2], BitCount(txFault[i].RawWord).ToString());
            UpdateFaultLeds();
        }

        private void RefreshSignalTable(bool force)
        {
            long v = SumVer(all);
            if (!force && v == lastSigTableVer) return;
            lastSigTableVer = v;
            for (int i = 0; i < all.Count && i < sigTable.Rows.Count; i++)
                SetCell(sigTable.Rows[i].Cells[11], all[i].RawWord == 0 ? "--" : FmtValue(all[i]));
        }

        // ============================================================
        // 交互
        // ============================================================
        private void PickRx(int idx)
        {
            if (idx < 0 || idx >= rx.Count) return;
            if (subTabs != null && subTabs.TabPages.Count > 1) subTabs.SelectedIndex = 1;
            if (rxGrid != null && idx < rxGrid.Rows.Count)
            {
                rxGrid.ClearSelection();
                rxGrid.CurrentCell = rxGrid.Rows[idx].Cells[1];
                rxGrid.Rows[idx].Selected = true;
            }
        }

        private void OnSendClick()
        {
            int n; bool sim; string msg;
            bool ok = CommHub.Arinc429.SendNow(out n, out sim, out msg);
            sendFlash = DateTime.Now.AddSeconds(3);
            App.Log("429下发（" + protoTitle + "）：RX 字 " + n + " 个（飞机→APU，" +
                (sim ? "模拟/未写板卡" : "已写发送通道") + "）" + (ok ? "" : " 失败:" + msg));
            if (sendPanel != null) sendPanel.RefreshLive();
            lastRxVer = -1;
            RefreshRxPage(true);
        }

        private void ApplyVoltSet()
        {
            if (tbVoltSet == null || tbVoltSet.IsDisposed) return;
            double v;
            if (!double.TryParse(tbVoltSet.Text.Trim(), out v) || v < 0 || v > 40)
            {
                SetText(tbVoltSet, Devices.Power.SetVoltage.ToString("0.00", Inv));
                SetText(labVoltSetBox, Devices.Power.SetVoltage.ToString("0.00", Inv));
                return;
            }
            SetText(labVoltSetBox, v.ToString("0.00", Inv));
            if (Math.Abs(v - Devices.Power.SetVoltage) < 0.0001) return;
            Devices.Power.SetVoltage = v;
            if (Devices.Power.Output) Devices.Power.Apply();
            VarBus.Set("电压设置", v, "V", "人工设定");
            App.Log("电压设置 " + v.ToString("0.00", Inv) + " V" + (Devices.Power.Output ? "（已下发）" : "（待上电下发）"));
        }

        // 发送字条（同老界面 RIU4B发送报文 的 40 列格）：表头=标号，数据行=当前值
        private void PaintTxStrip(Graphics g, Control c)
        {
            int n = rx.Count;
            if (n <= 0) return;
            int x0 = 2, y0 = 24, rowH1 = 22, rowH2 = 30;
            int cw = (c.Width - 4) / n;
            int gridW = cw * n;
            if (gridW < 10) return;
            using (SolidBrush wb = new SolidBrush(Color.White)) g.FillRectangle(wb, x0, y0, gridW, rowH1 + rowH2);
            using (Pen gp = new Pen(Color.FromArgb(210, 210, 210)))
            {
                g.DrawRectangle(gp, x0, y0, gridW - 1, rowH1 + rowH2 - 1);
                g.DrawLine(gp, x0, y0 + rowH1 - 1, x0 + gridW, y0 + rowH1 - 1);
                for (int i = 1; i < n; i++) g.DrawLine(gp, x0 + i * cw, y0, x0 + i * cw, y0 + rowH1 + rowH2 - 1);
            }
            using (Font fh = new Font("Microsoft YaHei", 12f, FontStyle.Regular, GraphicsUnit.Pixel))
            using (Font fv = new Font("Microsoft YaHei", 12f, FontStyle.Regular, GraphicsUnit.Pixel))
            using (StringFormat sf = new StringFormat())
            using (SolidBrush bh = new SolidBrush(Ui.Sub))
            using (SolidBrush bv = new SolidBrush(Ui.Text))
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                sf.FormatFlags = StringFormatFlags.NoWrap;
                sf.Trimming = StringTrimming.EllipsisCharacter;
                for (int i = 0; i < n; i++)
                {
                    ArincSignal s = rx[i];
                    Rectangle rh = new Rectangle(x0 + i * cw, y0, cw, rowH1);
                    Rectangle rv = new Rectangle(x0 + i * cw, y0 + rowH1, cw, rowH2);
                    g.SetClip(rh);
                    g.DrawString(s.LabelOct, fh, bh, rh, sf);
                    g.SetClip(rv);
                    string sp = ArincCodec.SpecialText(s, s.RawWord, s.Value);
                    g.DrawString(s.RawWord == 0 ? "--" : (sp != null ? sp : FmtStrip(s)), fv, bv, rv, sf);
                }
                g.ResetClip();
            }
        }

        // ============================================================
        // 数据显示/格式化工具
        // ============================================================
        private static void SetText(Control c, string t)
        {
            if (c == null || c.IsDisposed) return;
            if (t == null) t = "";
            if (c.Text != t) c.Text = t;
        }

        private static void SetCell(DataGridViewCell cell, string t)
        {
            if (cell == null) return;
            object cur = cell.Value;
            string cs = cur == null ? "" : cur.ToString();
            if (cs != t) cell.Value = t;
        }

        private static long SumVer(List<ArincSignal> list)
        {
            long v = 0;
            for (int i = 0; i < list.Count; i++) v += list[i].Version;
            return v;
        }

        private static bool Valid(ArincSignal s)
        {
            return s.RawWord != 0 && s.ParityOk && s.SSM == 3;
        }

        private static int BitCount(uint w)
        {
            int n = 0;
            while (w != 0) { n += (int)(w & 1); w >>= 1; }
            return n;
        }

        private static string FitText(string t, Font f, int maxW)
        {
            if (string.IsNullOrEmpty(t)) return "";
            if (maxW < 12) return "";
            if (TextRenderer.MeasureText(t, f).Width <= maxW) return t;
            string s = t;
            while (s.Length > 1 && TextRenderer.MeasureText(s + "…", f).Width > maxW)
                s = s.Substring(0, s.Length - 1);
            return s + "…";
        }

        private static bool IsAnalogSignal(ArincSignal s)
        {
            string r = (s.Range ?? "").Trim();
            if (r.Length == 0 || r == "/" || r == "-" || r == "无") return false;
            bool digit = false, sep = false;
            for (int i = 0; i < r.Length; i++)
            {
                char ch = r[i];
                if (ch >= '0' && ch <= '9') digit = true;
                if (ch == '~' || ch == '～' || ch == '至' || ch == '-') sep = true;
            }
            return digit && sep;
        }

        private static bool ParseRange(string r, out double lo, out double hi)
        {
            lo = 0; hi = 0;
            if (string.IsNullOrEmpty(r)) return false;
            string t = r.Replace('至', '～').Replace('~', '～');
            int i = t.IndexOf('～');
            if (i <= 0) return false;
            string a = t.Substring(0, i).Trim(), b = t.Substring(i + 1).Trim();
            return double.TryParse(a, NumberStyles.Any, Inv, out lo) &&
                   double.TryParse(b, NumberStyles.Any, Inv, out hi) && hi > lo;
        }

        private static bool IsOverRange(ArincSignal s)
        {
            double lo, hi;
            if (!ParseRange(s.Range, out lo, out hi)) return false;
            double v = s.Value;
            if (double.IsNaN(v) || double.IsInfinity(v)) return false;
            double eps = Math.Abs(hi - lo) * 0.001 + 1e-9;
            return v < lo - eps || v > hi + eps;
        }

        private static string FmtValue(ArincSignal s)
        {
            double v = s.Value;
            if (double.IsNaN(v) || double.IsInfinity(v)) return "--";
            double a = Math.Abs(v);
            if (a == 0) return "0";
            if (a >= 100000) return v.ToString("0.0E+0", Inv);
            if (a >= 1000) return v.ToString("0", Inv);
            if (a >= 100) return v.ToString("0.0", Inv);
            if (a >= 1) return v.ToString("0.00", Inv);
            return v.ToString("0.000", Inv);
        }

        // RX 下发字界面文本：时间/日期/离散字走专用文本（HH:mm:ss / yyyy-MM-dd / 置位 n），模拟量走数值
        private static string FmtRxText(ArincSignal s)
        {
            if (s.RawWord == 0) return "--";
            string sp = ArincCodec.SpecialText(s, s.RawWord, s.Value);
            if (sp != null) return sp;
            return FmtValue(s);
        }

        private static string FmtStrip(ArincSignal s)
        {
            double v = s.Value;
            if (double.IsNaN(v) || double.IsInfinity(v)) return "";
            double a = Math.Abs(v);
            if (a >= 10000) return v.ToString("0", Inv);
            if (a >= 100) return v.ToString("0", Inv);
            if (a >= 10) return v.ToString("0.#", Inv);
            return v.ToString("0.##", Inv);
        }

        private static string CleanDash(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            string t = s.Trim();
            if (t == "/" || t == "无" || t == "-" || t == "—") return "";
            return t;
        }

        private static string CleanUnit(string u)
        {
            if (string.IsNullOrEmpty(u)) return "";
            string t = u.Trim();
            if (t == "/" || t == "无" || t == "-" || t == "—") return "";
            return t;
        }

        private static string CompactUnit(string u)
        {
            if (string.IsNullOrEmpty(u) || u.Length <= 8) return u;
            if (u.IndexOf("年的个位") >= 0 || u.IndexOf("月的个位") >= 0 || u.IndexOf("日的个位") >= 0)
                return "年/月/日各位";
            if (u.IndexOf("时的个位") >= 0 || u.IndexOf("分的个位") >= 0 || u.IndexOf("秒的个位") >= 0)
                return "时/分/秒各位";
            return u.Substring(0, 7) + "…";
        }

        private static string UnitSuffix(ArincSignal s)
        {
            string u = CompactUnit(CleanUnit(s.Unit));
            if (u.Length == 0) return "";
            return " " + u;
        }

        private static string FormatRange(string s)
        {
            if (string.IsNullOrEmpty(s)) return "—";
            string t = s.Trim();
            if (t == "/" || t == "-" || t == "无") return "—";
            char[] seps = { '~', '～' };
            int k = t.IndexOfAny(seps);
            if (k > 0)
            {
                string a = ShortNum(t.Substring(0, k));
                string b = ShortNum(t.Substring(k + 1));
                return a + " ~ " + b;
            }
            return ShortNum(t);
        }

        private static string ShortNum(string s)
        {
            string t = s.Trim().Replace('−', '-');
            double d;
            if (t.Length > 0 && double.TryParse(t, NumberStyles.Float, Inv, out d))
            {
                if (Math.Abs(d) < 1e-9) return "0";
                if (Math.Abs(d) >= 1e-4 && Math.Abs(d) < 1e15)
                    return d.ToString("0.#####", Inv);
                return d.ToString("0.#####E+0", Inv);
            }
            return t;
        }

        private static string FormatLsb(double lsb)
        {
            if (double.IsNaN(lsb) || double.IsInfinity(lsb) || lsb <= 0) return "";
            if (Math.Abs(lsb) >= 1e-4 && Math.Abs(lsb) < 1e9)
                return lsb.ToString("0.######", Inv);
            return lsb.ToString("0.#####E+0", Inv);
        }

        private static string BitDesc(ArincSignal s, int bit)
        {
            if (s == null || bit < 1 || bit > 32) return "";
            string d = s.Bits[bit];
            if (d == null) return "";
            d = d.Trim();
            if (d == "Spare") return "备用";
            if (d == "Parity" || d == "奇校验位" || d == "奇偶校验位") return "奇校验位";
            return d;
        }

        // 把 RX 离散字里「真正的离散位说明」挑出来（标号/SDI/SSM/校验/BCD 各位/BNR 数据位不要）
        private static bool IsMeaningfulBit(string d)
        {
            if (string.IsNullOrEmpty(d)) return false;
            d = d.Trim();
            if (d.Length == 0 || d == "0" || d == "1") return false;
            if (d == "标号" || d == "SDI" || d == "SSM" || d == "Spare" || d == "Parity" ||
                d == "奇校验位" || d == "奇偶校验位" || d == "符号" || d == "符号位" || d == "数据") return false;
            if (d.IndexOf("LSB") >= 0 || d.IndexOf("MSB") >= 0) return false;
            if (d.StartsWith("数据位") || d.StartsWith("符号位") || d.IndexOf("奇校验") >= 0 ||
                d.IndexOf("显示颜色") >= 0) return false;
            if (d.StartsWith("Date_") || d == "Seconds" || d == "Minutes" || d == "Hours") return false;
            if (d.StartsWith("ARINC_Mach") || d.StartsWith("Total_")) return false;
            return true;
        }
    }
}
