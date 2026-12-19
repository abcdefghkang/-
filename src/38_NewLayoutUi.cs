using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Text;
using System.Windows.Forms;

namespace ProductCtrl
{
    // ============================================================
    // 新版主界面（2019 / 2034）—— 1920x960 设计（适配 1920x1080 任务栏后客户区）
    //   配色：白底 + 蓝标题条（不用绿色）；自定义绘制分区面板；
    //   布局按参考照片：顶栏 / 命令按钮区 / 在线加载状态 + 状态字位灯块 + 数据包标识 / 接收报文 + 发送报文 + 未显示说明；
    //   各区域自动铺满页面（按内容数自适应网格/行距，无大片留白）。
    // ============================================================
    public sealed class NewLayoutPanel : Panel
    {
        public static int StartTab = 0;

        // ---------- 版面常量 ----------
        private const int HdrH = 30;       // 位灯块标题条高
        private const int SealHdrH = 34;   // 区块标题条高
        private const int Gap = 8;

        // ---------- 配色：柔和浅蓝灰底 + 白卡片 + 深蓝渐变标题 ----------
        private static readonly Color cPageBg = Color.FromArgb(235, 239, 245);
        private static readonly Color cGrpBody = Color.White;
        private static readonly Color cGrpHead = Color.FromArgb(26, 78, 122);
        private static readonly Color cGrpHead2 = Color.FromArgb(46, 112, 164);
        private static readonly Color cGrpBorder = Color.FromArgb(198, 210, 224);
        private static readonly Color cCellBg = Color.FromArgb(246, 249, 252);
        private static readonly Color cCellBorder = Color.FromArgb(208, 219, 231);
        private static readonly Color cHotBg = Color.FromArgb(255, 232, 128);
        private static readonly Color cHotText = Color.FromArgb(150, 30, 0);
        private static readonly Color cLed = Color.FromArgb(205, 48, 48);
        private static readonly Color cText = Color.FromArgb(28, 36, 46);
        private static readonly Color cSub = Color.FromArgb(108, 122, 138);
        private static readonly Color cBtnBg = Color.FromArgb(236, 243, 251);
        private static readonly Color cBtnBg2 = Color.FromArgb(220, 233, 247);
        private static readonly Color cBtnBorder = Color.FromArgb(150, 180, 212);
        private static readonly Color cBtnText = Color.FromArgb(26, 64, 106);

        // ---------- 字体 ----------
        private static readonly Font FTab = new Font("Microsoft YaHei", 20f, FontStyle.Bold, GraphicsUnit.Pixel);
        private static readonly Font FCap = new Font("Microsoft YaHei", 18f, FontStyle.Bold, GraphicsUnit.Pixel);
        private static readonly Font FBlock = new Font("Microsoft YaHei", 17f, FontStyle.Bold, GraphicsUnit.Pixel);
        private static readonly Font FBtn = new Font("Microsoft YaHei", 13.5f, FontStyle.Regular, GraphicsUnit.Pixel);
        private static readonly Font FLabel = new Font("Microsoft YaHei", 15f, FontStyle.Regular, GraphicsUnit.Pixel);

        private static readonly Dictionary<string, Font> dynFonts = new Dictionary<string, Font>();
        private static Font DynFont(bool bold, float px)
        {
            float v = (float)Math.Round(px * 2) / 2f;
            if (v < 11f) v = 11f;
            string key = (bold ? "b" : "r") + v.ToString("0.0");
            Font f;
            if (dynFonts.TryGetValue(key, out f)) return f;
            f = new Font("Microsoft YaHei", v, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
            dynFonts[key] = f;
            return f;
        }

        // ---------- 数据 ----------
        private string protoName = "";
        private string protoKey = "";
        private readonly List<ArincSignal> all = new List<ArincSignal>();
        private readonly List<ArincSignal> rxVals = new List<ArincSignal>();
        private readonly List<ArincSignal> txVals = new List<ArincSignal>();
        private readonly List<ArincSignal> stateWords = new List<ArincSignal>();
        private readonly List<ArincSignal> faultWords = new List<ArincSignal>();
        private readonly HashSet<ArincSignal> shown = new HashSet<ArincSignal>();
        private readonly List<ValRef> refs = new List<ValRef>();
        private Button btnUnshown;
        // ---- APSC 电源（首页）与通讯下发页 ----
        private static readonly System.Globalization.CultureInfo Inv = System.Globalization.CultureInfo.InvariantCulture;
        private PowerBtn btnPower;
        private TextBox tbVolt, txtFrame;
        private Label lblCmdStatus, lblHdrStatus;
        private RBox lblVolt, lblCurr, lblConfirm;
        private Label lblClock;
        private Label lblUnNote;
        private Aircraft429SendPanel sendPanel;

        private sealed class ValRef
        {
            public ArincSignal S;
            public Control L;
        }

        // ============================================================
        // 「与新版截图相似」关键词表
        // ============================================================
        private static readonly string[] ShotRaw = new string[] {
            "系统模式状态字", "状态字", "飞机状态字", "飞机命令字", "APS状态字", "保护性停车字",
            "故障字", "有效字", "数据包标识", "在线加载状态", "辅助动力开关命令字",
            "发动机高压转子转速", "APGU工作模式", "气压高度", "马赫数", "校准空速", "俯仰角",
            "横滚角", "大气总温", "燃油温度", "滑油温度", "滑油压力", "排气温度", "转速",
            "进口温度", "进口压力", "滑油量", "起动", "停车", "引气", "防喘", "点火", "燃油",
            "滑油泵", "燃油泵", "起动电机", "振动", "超温", "电磁阀", "活门", "进气门", "排气门",
            "超速", "欠转", "失速", "传感器", "故障", "维护"
        };
        private static readonly string[] ShotKeys = BuildShotKeys();

        private static string ShotNorm(string s)
        {
            if (s == null) return "";
            s = s.Trim().Replace("APGU", "APU");
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c == ' ' || c == '\u3000' || c == '（' || c == '）' || c == '(' || c == ')'
                    || c == '，' || c == ',' || c == '%' || c == '/' || c == '：' || c == ':'
                    || c == '、' || c == '-') continue;
                sb.Append(c);
            }
            return sb.ToString();
        }

        private static string[] BuildShotKeys()
        {
            List<string> l = new List<string>();
            for (int i = 0; i < ShotRaw.Length; i++)
            {
                string n = ShotNorm(ShotRaw[i]);
                if (n.Length >= 2) l.Add(n);
            }
            return l.ToArray();
        }

        private static bool ShotLike(string name)
        {
            string n = ShotNorm(name);
            if (n.Length < 2) return false;
            for (int i = 0; i < ShotKeys.Length; i++)
            {
                string s = ShotKeys[i];
                if (n == s) return true;
                if (n.Length >= 3 && n.IndexOf(s, StringComparison.Ordinal) >= 0) return true;
                if (s.Length >= 3 && s.IndexOf(n, StringComparison.Ordinal) >= 0) return true;
            }
            return false;
        }

        // 位过滤：只显示有意义的位
        private static bool MeaningfulBit(string raw)
        {
            string n = (raw ?? "").Trim();
            if (n.Length == 0) return false;
            if (n == "0" || n == "1") return false;
            if (n == "标号" || n == "SDI" || n == "SSM" || n == "Parity" || n == "Spare"
                || n == "备用" || n == "Data" || n == "奇校验位" || n == "奇偶校验位" || n == "符号位") return false;
            if (n.StartsWith("数据位") || n.StartsWith("符号位") || n.StartsWith("显示颜色")) return false;
            if (n.IndexOf("位为LSB") >= 0 || n.IndexOf("位为MSB") >= 0) return false;
            if (n.StartsWith("数字 ") || n.StartsWith("数字,")) return false;
            return true;
        }

        private static List<string> Bits(ArincSignal s)
        {
            List<string> l = new List<string>();
            for (int b = 1; b <= 32; b++)
                if (MeaningfulBit(s.Bits[b])) l.Add(s.Bits[b].Trim());
            return l;
        }

        private static bool IsStateWord(ArincSignal s)
        {
            string n = s.Name ?? "";
            return n.IndexOf("状态字") >= 0 || n.IndexOf("离散输入") >= 0
                || n.IndexOf("控制指令") >= 0 || n.IndexOf("飞机配置字") >= 0;
        }

        private static bool IsFaultWord(ArincSignal s)
        {
            string n = s.Name ?? "";
            return n.IndexOf("维护字") >= 0 || n.IndexOf("LRU") >= 0 || n.IndexOf("停车字") >= 0;
        }

        // ============================================================
        // 构造
        // ============================================================
        public NewLayoutPanel(string keyOrName)
        {
            NewProtocolVersions.Ensure();
            string k = (keyOrName ?? "").Trim();
            string active = ProtocolRepo.ActiveProtocol ?? "";
            foreach (NewProtocolVersion v in NewProtocolVersions.Items)
            {
                bool match;
                if (k.Length > 0) match = (v.Key == k || v.Name == k || v.Proto429 == k);
                else match = (active.Length == 0 || v.Proto429 == active);
                if (match) { protoKey = v.Key; protoName = v.Proto429; break; }
            }
            if (protoName.Length == 0)
            {
                if ((k + active).IndexOf("2034") >= 0) { protoKey = "2034"; protoName = "2034全电台"; }
                else { protoKey = "2019"; protoName = "J4900-2019-A"; }
            }
            if (!ProtocolRepo.Loaded) { string m; ProtocolRepo.Load(out m); }

            foreach (ArincSignal s in ProtocolRepo.SignalsOf(protoName))
            {
                all.Add(s);
                if (IsStateWord(s)) stateWords.Add(s);
                else if (IsFaultWord(s)) faultWords.Add(s);
                else if (s.Direction == "RX") rxVals.Add(s);
                else txVals.Add(s);
            }

            BackColor = cPageBg;
            Size = new Size(1920, 960);   // 1920x1080 - 任务栏/标题栏/菜单/状态栏后的客户区
            DoubleBuffered = true;
            Font = FLabel;
            BuildUi();
            RefreshValues();
        }

        public string ProtocolKey { get { return protoKey; } }
        public string ProtocolName { get { return protoName; } }

        // ============================================================
        // 页面骨架
        // ============================================================
        private void BuildUi()
        {
            SuspendLayout();

            TabControl tabs = new TabControl();
            tabs.Location = new Point(4, 4);
            tabs.Size = new Size(1912, 952);
            tabs.Font = FTab;
            tabs.DrawMode = TabDrawMode.OwnerDrawFixed;
            tabs.SizeMode = TabSizeMode.Fixed;
            tabs.ItemSize = new Size(330, 46);
            tabs.Padding = new Point(12, 6);
            tabs.DrawItem += OnTabDraw;
            Controls.Add(tabs);

            TabPage p1 = new TabPage("接收RX（正常包）");
            TabPage p2 = new TabPage("故障字RX（正常包）");
            TabPage p3 = new TabPage("APS状态字RX（正常包）");
            TabPage p4 = new TabPage("通讯下发（RIU4B）");
            TabPage p5 = new TabPage("429下发（飞机→APU）");
            p1.BackColor = cPageBg; p2.BackColor = cPageBg; p3.BackColor = cPageBg; p4.BackColor = cPageBg; p5.BackColor = cPageBg;
            tabs.TabPages.Add(p1); tabs.TabPages.Add(p2); tabs.TabPages.Add(p3); tabs.TabPages.Add(p4); tabs.TabPages.Add(p5);

            BuildMainPage(p1);
            BuildFaultPage(p2);
            BuildStatePage(p3);
            BuildDownlinkPage(p4);
            BuildSend429Page(p5);

            if (StartTab >= 0 && StartTab < tabs.TabPages.Count) tabs.SelectedIndex = StartTab;

            UpdateUnshownSummary();

            ResumeLayout(false);
        }

        private void OnTabDraw(object sender, DrawItemEventArgs e)
        {
            TabControl tc = (TabControl)sender;
            bool sel = (e.Index == tc.SelectedIndex);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = e.Bounds;
            Rectangle tr = new Rectangle(r.X + 4, r.Y + 4, r.Width - 8, r.Height - 8);
            using (GraphicsPath gp = RoundRect(tr, 9))
            {
                if (sel)
                {
                    using (LinearGradientBrush lb = new LinearGradientBrush(tr, cGrpHead, cGrpHead2, 90f))
                        g.FillPath(lb, gp);
                    using (Pen p = new Pen(cGrpHead)) g.DrawPath(p, gp);
                }
                else
                {
                    using (SolidBrush b = new SolidBrush(Color.FromArgb(221, 228, 238))) g.FillPath(b, gp);
                }
            }
            TextRenderer.DrawText(g, tc.TabPages[e.Index].Text, FTab, tr,
                sel ? Color.White : cSub,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }

        // ============================================================
        // 页1 接收RX（分区对齐参考照片，全部铺满 1904x884 页面）
        // ============================================================
        private void BuildMainPage(TabPage pg)
        {
            // ---------- 顶栏 y 4..44 ----------
            Pill conn = new Pill();
            conn.Text = "●  通信连接";
            conn.Font = FCap;
            conn.Location = new Point(8, 4);
            conn.Size = new Size(174, 40);
            pg.Controls.Add(conn);

            Label proto = new Label();
            proto.Text = "说明文字：协议 " + protoName + "（" + protoKey + "）";
            proto.Font = FCap;
            proto.ForeColor = cText;
            proto.BackColor = Color.White;
            proto.BorderStyle = BorderStyle.FixedSingle;
            proto.Location = new Point(188, 4);
            proto.Size = new Size(540, 40);
            proto.TextAlign = ContentAlignment.MiddleLeft;
            proto.Padding = new Padding(8, 0, 0, 0);
            proto.UseCompatibleTextRendering = false;
            pg.Controls.Add(proto);

            MakeHeaderBtn(pg, "开始运行", 736, 6, 116, 36);
            MakeHeaderBtn(pg, "停止运行", 858, 6, 116, 36);

            lblClock = new Label();
            lblClock.Text = "刷新时间：00:00:00";
            lblClock.Font = FCap;
            lblClock.ForeColor = cText;
            lblClock.BackColor = Color.Transparent;
            lblClock.Location = new Point(982, 6);
            lblClock.Size = new Size(300, 36);
            lblClock.TextAlign = ContentAlignment.MiddleLeft;
            lblClock.UseCompatibleTextRendering = false;
            pg.Controls.Add(lblClock);

            // 命令下发反馈条（点击命令按钮 / 下发后显示调用状态）
            lblHdrStatus = new Label();
            lblHdrStatus.Text = "调用状态<1B>：就绪";
            lblHdrStatus.Font = FLabel;
            lblHdrStatus.ForeColor = cText;
            lblHdrStatus.BackColor = Color.FromArgb(228, 234, 242);
            lblHdrStatus.BorderStyle = BorderStyle.FixedSingle;
            lblHdrStatus.Location = new Point(1292, 8);
            lblHdrStatus.Size = new Size(352, 34);
            lblHdrStatus.TextAlign = ContentAlignment.MiddleCenter;
            lblHdrStatus.AutoEllipsis = true;
            lblHdrStatus.UseCompatibleTextRendering = false;
            pg.Controls.Add(lblHdrStatus);

            btnUnshown = new Button();
            btnUnshown.FlatStyle = FlatStyle.Flat;
            btnUnshown.FlatAppearance.BorderColor = cGrpBorder;
            btnUnshown.BackColor = cBtnBg;
            btnUnshown.Font = FCap;
            btnUnshown.ForeColor = cBtnText;
            btnUnshown.Location = new Point(1656, 6);
            btnUnshown.Size = new Size(240, 36);
            btnUnshown.UseVisualStyleBackColor = false;
            btnUnshown.Cursor = Cursors.Hand;
            btnUnshown.Text = "未显示信号…";
            btnUnshown.Click += delegate { OpenUnshown(); };
            pg.Controls.Add(btnUnshown);

            // ---------- 首页顶部：APSC 电源与供电条（原 RIU 底栏电源区）----------
            BuildPowerBar(pg);

            // ---------- 中段 y 150..612：左 在线加载状态 | 中 状态字位灯块 | 右 数据包标识 ----------
            int lx = 8, lw = 318, ly = 150, lh = 462;
            GrpPanel gLoad = AddGroup(pg, "在线加载状态", lx, ly, lw, lh, false, SealHdrH, FCap);
            int nRx = Math.Max(1, rxVals.Count);
            int availL = lh - SealHdrH - 6;
            int pitchL = availL / nRx;
            int labH = Math.Max(18, (int)(pitchL * 0.45));
            int boxH = Math.Max(20, pitchL - labH - 2);
            Font labF = DynFont(false, Math.Min(18f, Math.Max(13f, pitchL * 0.36f)));
            Font boxF = DynFont(true, Math.Min(24f, Math.Max(15f, pitchL * 0.40f)));
            for (int i = 0; i < rxVals.Count; i++)
            {
                ArincSignal s = rxVals[i];
                int y = SealHdrH + 4 + i * pitchL;
                Label lb = MakeLabel(gLoad, s.Name, 8, y, lw - 16, labH, ShotLike(s.Name), labF);
                FitLabelFont(lb, s.Name, lw - 24);
                MakeBox(gLoad, 8, y + labH, lw - 16, boxH, s, boxF);
                shown.Add(s);
            }

            // 中：状态字位灯块（自动网格铺满 x334..1376, y150..612）
            BuildWordGrid(pg, stateWords, 334, ly, 1042, lh);

            // 右：数据包标识（TX 双列，行距自适应铺满高度；加宽到 512 并自动缩字号，长名称不再被截断）
            int rx0 = 1384, rw = 1896 - rx0;   // 512
            GrpPanel gPkt = AddGroup(pg, "数据包标识", rx0, ly, rw, lh, false, SealHdrH, FCap);
            int txRows = (txVals.Count + 1) / 2;
            if (txRows < 1) txRows = 1;
            int colW = (rw - 16) / 2;          // 248
            int boxW = 64;
            int labW = colW - boxW - 4;        // 180
            int availR = lh - SealHdrH - 6;
            int pitchR = Math.Max(16, availR / txRows);
            float pxR = Math.Min(17f, Math.Max(12f, pitchR * 0.46f));
            Font fTXL = DynFont(false, pxR);
            Font fTXV = DynFont(true, pxR);
            for (int i = 0; i < txVals.Count; i++)
            {
                ArincSignal s = txVals[i];
                int c = i / txRows, r = i % txRows;
                int cx = 8 + c * colW;
                int cy = SealHdrH + 4 + r * pitchR;
                Label lb = MakeLabel(gPkt, s.Name, cx, cy, labW, pitchR - 1, ShotLike(s.Name), fTXL);
                FitLabelFont(lb, s.Name, labW - 4);
                MakeBox(gPkt, cx + colW - boxW, cy, boxW, pitchR - 1, s, fTXV);
                shown.Add(s);
            }

            // ---------- 底段 y 618..884 ----------
            int by = 618, bh = 266;
            GrpPanel gRx = AddGroup(pg, "接收报文", 8, by, 940, bh, false, SealHdrH, FCap);
            MakeTextBox(gRx, 8, SealHdrH + 6, 924, bh - SealHdrH - 12);

            GrpPanel gTx = AddGroup(pg, "发送报文", 956, by, 420, bh, false, SealHdrH, FCap);
            MakeTextBox(gTx, 8, SealHdrH + 6, 404, bh - SealHdrH - 12);

            GrpPanel gUn = AddGroup(pg, "未显示信号说明", 1384, by, rw, bh, false, SealHdrH, FCap);
            lblUnNote = new Label();
            lblUnNote.Font = DynFont(false, 14.5f);
            lblUnNote.ForeColor = cText;
            lblUnNote.BackColor = Color.Transparent;
            lblUnNote.Location = new Point(10, SealHdrH + 6);
            lblUnNote.Size = new Size(rw - 20, bh - SealHdrH - 12);
            lblUnNote.TextAlign = ContentAlignment.TopLeft;
            lblUnNote.UseCompatibleTextRendering = false;
            gUn.Controls.Add(lblUnNote);
        }

        // 标签文字超宽时逐级缩字号（0.5px 步进，最小 9px），避免长名称被截断显示 …
        private static void FitLabelFont(Label l, string text, int maxW)
        {
            if (l == null || string.IsNullOrEmpty(text) || maxW < 20) return;
            Font f = l.Font;
            float size = f.Size;
            while (size > 9f)
            {
                using (Font tf = new Font(f.FontFamily, size, f.Style, f.Unit))
                {
                    if (TextRenderer.MeasureText(text, tf).Width <= maxW) break;
                }
                size -= 0.5f;
            }
            if (Math.Abs(size - f.Size) > 0.01f)
                l.Font = new Font(f.FontFamily, size, f.Style, f.Unit);
        }

        // ============================================================
        // 页2 故障字RX —— 位灯块网格铺满整页
        // ============================================================
        private void BuildFaultPage(TabPage pg)
        {
            BuildWordGrid(pg, faultWords, 8, 8, 1904 - 16, 884 - 8);
        }

        // ============================================================
        // 页3 APS状态字RX
        // ============================================================
        private void BuildStatePage(TabPage pg)
        {
            BuildWordGrid(pg, stateWords, 8, 8, 1904 - 16, 884 - 8);
        }

        // ============================================================
        // 首页顶部：APSC 电源与供电（原 RIU 总线界面底部电源条）
        // ============================================================
        private void BuildPowerBar(TabPage pg)
        {
            GrpPanel gPow = AddGroup(pg, "APSC 电源与供电", 8, 48, 1888, 96, false, SealHdrH, FCap);
            int y0 = SealHdrH + 8;   // 42

            btnPower = new PowerBtn();
            btnPower.Font = FCap;
            btnPower.Location = new Point(10, y0 - 2);
            btnPower.Size = new Size(196, 44);
            btnPower.Click += delegate { TogglePower(); };
            gPow.Controls.Add(btnPower);
            UpdatePowerUi();

            MakeLabel(gPow, "电压设置(V)", 220, y0 - 4, 140, 20, false, DynFont(false, 13.5f));
            tbVolt = new TextBox();
            tbVolt.Font = DynFont(true, 17f);
            tbVolt.TextAlign = HorizontalAlignment.Right;
            tbVolt.BorderStyle = BorderStyle.FixedSingle;
            tbVolt.Location = new Point(220, y0 + 18);
            tbVolt.Size = new Size(92, 26);
            tbVolt.Text = Devices.Power.SetVoltage.ToString("0.00", Inv);
            tbVolt.KeyDown += delegate(object s, KeyEventArgs e) { if (e.KeyCode == Keys.Enter) ApplyVolt(); };
            tbVolt.Leave += delegate { ApplyVolt(); };
            gPow.Controls.Add(tbVolt);

            Button bSet = new Button();
            bSet.FlatStyle = FlatStyle.Flat;
            bSet.FlatAppearance.BorderColor = cBtnBorder;
            bSet.BackColor = cBtnBg;
            bSet.ForeColor = cBtnText;
            bSet.Font = DynFont(true, 14f);
            bSet.Location = new Point(318, y0 + 17);
            bSet.Size = new Size(68, 28);
            bSet.Text = "设定";
            bSet.UseVisualStyleBackColor = false;
            bSet.Cursor = Cursors.Hand;
            bSet.Click += delegate { ApplyVolt(); };
            gPow.Controls.Add(bSet);

            MakeLabel(gPow, "APSC供电电压", 402, y0 - 4, 160, 20, false, DynFont(false, 13.5f));
            lblVolt = ReadBox(gPow, 402, y0 + 18, 160, 28);
            lblVolt.Text = "0.00 V";

            MakeLabel(gPow, "APSC供电电流", 574, y0 - 4, 160, 20, false, DynFont(false, 13.5f));
            lblCurr = ReadBox(gPow, 574, y0 + 18, 160, 28);
            lblCurr.Text = "0.00 A";

            MakeLabel(gPow, "数据包确认字", 746, y0 - 4, 150, 20, false, DynFont(false, 13.5f));
            lblConfirm = ReadBox(gPow, 746, y0 + 18, 150, 28);

            Label hint = new Label();
            hint.Text = "APSC 电源：点击上电 / 下电，先弹确认框（取消不改状态；绿=开）      电压设置：0~40V，回车或点「设定」生效（上电时下发）      供电电压/电流、数据包确认字：实时回读";
            hint.Font = DynFont(false, 14f);
            hint.ForeColor = cSub;
            hint.BackColor = Color.Transparent;
            hint.Location = new Point(920, y0 + 6);
            hint.Size = new Size(950, 36);
            hint.TextAlign = ContentAlignment.MiddleRight;
            hint.UseCompatibleTextRendering = false;
            gPow.Controls.Add(hint);
        }

        // ============================================================
        // 页4 通讯下发（发送与报文 + 命令字下发）
        // ============================================================
        private void BuildDownlinkPage(TabPage pg)
        {
            // ---------- 发送与报文（RIU4B）----------
            GrpPanel gSend = AddGroup(pg, "发送与报文（RIU4B）", 8, 6, 1888, 128, false, SealHdrH, FCap);
            int y0 = SealHdrH + 8;

            Button bSend = new Button();
            bSend.FlatStyle = FlatStyle.Flat;
            bSend.FlatAppearance.BorderColor = cGrpHead;
            bSend.BackColor = cGrpHead;
            bSend.ForeColor = Color.White;
            bSend.Font = FCap;
            bSend.Location = new Point(10, y0);
            bSend.Size = new Size(200, 46);
            bSend.Text = "发送<RIU4B>";
            bSend.UseVisualStyleBackColor = false;
            bSend.Cursor = Cursors.Hand;
            bSend.Click += delegate { OnSendRiu(); };
            gSend.Controls.Add(bSend);

            lblCmdStatus = new Label();
            lblCmdStatus.Text = "调用状态<1B>：就绪";
            lblCmdStatus.Font = FLabel;
            lblCmdStatus.ForeColor = cText;
            lblCmdStatus.BackColor = Color.FromArgb(232, 238, 246);
            lblCmdStatus.BorderStyle = BorderStyle.FixedSingle;
            lblCmdStatus.Location = new Point(226, y0);
            lblCmdStatus.Size = new Size(560, 46);
            lblCmdStatus.TextAlign = ContentAlignment.MiddleLeft;
            lblCmdStatus.Padding = new Padding(8, 0, 0, 0);
            lblCmdStatus.AutoEllipsis = true;
            lblCmdStatus.UseCompatibleTextRendering = false;
            gSend.Controls.Add(lblCmdStatus);

            txtFrame = new TextBox();
            txtFrame.Multiline = true;
            txtFrame.ReadOnly = true;
            txtFrame.ScrollBars = ScrollBars.Vertical;
            txtFrame.BorderStyle = BorderStyle.FixedSingle;
            txtFrame.BackColor = Color.White;
            txtFrame.Font = DynFont(false, 13.5f);
            txtFrame.Location = new Point(800, y0 - 2);
            txtFrame.Size = new Size(1074, 50);
            gSend.Controls.Add(txtFrame);

            // ---------- 系统运行命令（1B 下发）----------
            GrpPanel gSys = AddGroup(pg, "系统运行命令（1B 下发）", 8, 142, 1888, 316, false, SealHdrH, FCap);
            BuildCmdGrid(gSys, LoadCommandsByDevice("系统运行命令"), 0, SealHdrH, 1888, 316 - SealHdrH, 6, 7);

            // ---------- 读取 / 设置 APS 系统及关键 LRU ----------
            GrpPanel gRead = AddGroup(pg, "读取APS系统及关键LRU（1B 下发）", 8, 464, 940, 420, false, SealHdrH, FCap);
            BuildCmdGrid(gRead, LoadCommandsByDevice("读取APS系统"), 0, SealHdrH, 940, 420 - SealHdrH, 3, 5);

            GrpPanel gSet = AddGroup(pg, "设置APS系统及关键LRU（1B 下发）", 956, 464, 940, 420, false, SealHdrH, FCap);
            BuildCmdGrid(gSet, LoadCommandsByDevice("设置APS系统"), 0, SealHdrH, 940, 420 - SealHdrH, 3, 5);
        }

        // ============================================================
        // 页5 429下发（飞机→APU ECU，RX 类字：人工填写 / 系统时间自动 / 采集转发）
        //   与原工程 429_88_Main「发送参数」页同口径：输入/切换 → 组字 → 发送通道
        // ============================================================
        private void BuildSend429Page(TabPage pg)
        {
            sendPanel = new Aircraft429SendPanel(protoName);
            sendPanel.Dock = DockStyle.Fill;
            pg.Controls.Add(sendPanel);
        }

        // 命令按钮网格（点击 → 1B 下发）
        private void BuildCmdGrid(Control host, List<string> cmds, int x, int y, int w, int h, int cols, int rows)
        {
            if (cmds == null || cmds.Count == 0 || cols < 1 || rows < 1) return;
            int pad = 6, gap = 6;
            int bw = (w - pad * 2 - gap * (cols - 1)) / cols;
            int bh = (h - pad * 2 - gap * (rows - 1)) / rows;
            if (bh < 24) bh = 24;
            for (int i = 0; i < cmds.Count && i < cols * rows; i++)
            {
                int c = i % cols, r = i / cols;
                CmdBtn b = new CmdBtn();
                b.Text = cmds[i];
                b.Font = FBtn;
                b.Location = new Point(x + pad + c * (bw + gap), y + pad + r * (bh + gap));
                b.Size = new Size(bw, bh);
                string nm = cmds[i];
                b.Click += delegate { InvokeCmd(nm); };
                host.Controls.Add(b);
            }
        }

        private static RBox ReadBox(Control host, int x, int y, int w, int h)
        {
            RBox l = new RBox();
            l.Location = new Point(x, y);
            l.Size = new Size(w, h);
            l.Font = DynFont(true, 16f);
            l.Text = "0.00";
            host.Controls.Add(l);
            return l;
        }

        // 命令下发（1B 通道，同原 RIU 总线界面 CmdInvoke）
        private void InvokeCmd(string name)
        {
            if (string.IsNullOrEmpty(name)) return;
            CmdInvoke.Invoke("1B", name, lblCmdStatus, "1B");
            if (lblCmdStatus != null && lblHdrStatus != null)
            {
                lblHdrStatus.Text = lblCmdStatus.Text;
                lblHdrStatus.BackColor = lblCmdStatus.BackColor;
            }
        }

        // APSC 电源 开/关（上电）：复刻原 电源按钮交互.vi（确认框 / 取消回写 / 状态栏 / 上下电序列）
        private void TogglePower()
        {
            ApscPowerFlow.Toggle(
                delegate(string q) { return ApscPowerFlow.Confirm(this, q); },
                delegate(string m) { ApscPowerFlow.NotifyStatus(this, m); },
                delegate { UpdatePowerUi(); });
        }

        private void UpdatePowerUi()
        {
            if (btnPower == null) return;
            bool on = Devices.Power.Output;
            string t = "APSC电源：" + (on ? "开" : "关");
            if (btnPower.On != on || btnPower.Text != t)
            {
                btnPower.On = on;
                btnPower.Text = t;
                btnPower.Invalidate();
            }
        }

        // 电压设置 下发（0~40V 限幅，回车或失焦生效）
        private void ApplyVolt()
        {
            if (tbVolt == null || tbVolt.IsDisposed) return;
            double v;
            if (!double.TryParse(tbVolt.Text.Trim(), out v) || v < 0 || v > 40)
            {
                tbVolt.Text = Devices.Power.SetVoltage.ToString("0.00", Inv);
                return;
            }
            tbVolt.Text = v.ToString("0.00", Inv);
            if (Math.Abs(v - Devices.Power.SetVoltage) < 0.0001) return;
            Devices.Power.SetVoltage = v;
            if (Devices.Power.Output) Devices.Power.Apply();
            VarBus.Set("电压设置", v, "V", "人工设定");
            App.Log("电压设置 " + v.ToString("0.00", Inv) + " V" + (Devices.Power.Output ? "（已下发）" : "（待上电下发）"));
        }

        // 发送<RIU4B>：按当前协议发送帧（发报文号来自协议版本规则表）组帧 →
        //   自动填包头/计数/长度/时/分/秒/年/月/日/校验和（同原 LabVIEW 下发链），
        //   其余字段取 VarBus 当前值（命令按钮/人工设定写入的全局量）→ 填发送报文 → 实时模式走串口
        private void OnSendRiu()
        {
            Dictionary<string, double> vals = new Dictionary<string, double>();
            int txId = RiuProtocol.TxMsgId();
            if (txId > 0)
            {
                List<RiuField> fl = RiuProtocol.FieldsOf(txId);
                for (int i = 0; i < fl.Count; i++)
                {
                    string n = fl[i].Name;
                    // 自动字段与保留字段不取值（BuildTx 内部自动填）
                    if (n == "校验和1" || n == "校验和2" || n == "保留字") continue;
                    if (n.StartsWith("包头", StringComparison.Ordinal)) continue;
                    if (n.IndexOf("帧计数", StringComparison.Ordinal) >= 0) continue;
                    if (n.IndexOf("帧长度", StringComparison.Ordinal) >= 0) continue;
                    if (n == "日" || n == "日-1" || n == "月" || n == "月-1" || n == "年" || n == "年-1" ||
                        n.StartsWith("年（", StringComparison.Ordinal) || n.StartsWith("年(", StringComparison.Ordinal) ||
                        n == "时/分/秒" || n == "时分秒" || n == "时分秒-1") continue;
                    double v;
                    // 命令码：CmdInvoke 写入的全局量「系统运行命令」→ 发送帧命令字段（APSC运行命令1/字1）
                    if ((n == "APSC运行命令1" || n == "APSC运行命令字1") &&
                        VarBus.TryGetDouble("系统运行命令", out v)) { vals[n] = v; continue; }
                    if (VarBus.TryGetDouble(n, out v)) vals[n] = v;
                }
            }
            byte[] frame = RiuProtocol.BuildTx(vals);
            CmdInvoke.ShowFrame("RIU4B发送报文", frame);
            if (frame != null && frame.Length > 0) RiuProtocol.Decode(txId, frame);
            if (!App.SimulateMode)
            {
                SerialLink link = Devices.Riu4B;
                if (link != null) { string m; link.Write(frame, frame == null ? 0 : frame.Length, out m); }
            }
            if (txtFrame != null)
            {
                StringBuilder sb = new StringBuilder();
                if (frame != null)
                    for (int i = 0; i < frame.Length; i++) sb.Append(frame[i].ToString("X2")).Append(' ');
                txtFrame.Text = "发送<RIU4B> " + (frame == null ? 0 : frame.Length) + " 字节：" + sb.ToString();
            }
            if (lblCmdStatus != null)
            {
                lblCmdStatus.Text = "调用状态<1B>：发送报文 " + (frame == null ? 0 : frame.Length) + " 字节";
                lblCmdStatus.BackColor = CmdInvoke.OkGreen;
                lblCmdStatus.ForeColor = Color.White;
            }
            App.Log("发送<RIU4B>：" + (frame == null ? 0 : frame.Length) + " 字节（发报文号 " + txId + "）");
        }

        // ============================================================
        // 位灯块自动网格：按块数选列数，使格子尽量大并铺满区域
        // ============================================================
        private void BuildWordGrid(Control host, List<ArincSignal> words, int ax, int ay, int aw, int ah)
        {
            List<ArincSignal> list = new List<ArincSignal>();
            for (int i = 0; i < words.Count; i++)
                if (Bits(words[i]).Count > 0) list.Add(words[i]);
            if (list.Count == 0) return;

            int cols = ChooseGridCols(list.Count, aw, ah);
            int rows = (list.Count + cols - 1) / cols;
            int cw = (aw - Gap * (cols - 1)) / cols;
            int ch = (ah - Gap * (rows - 1)) / rows;
            for (int i = 0; i < list.Count; i++)
            {
                int c = i % cols, r = i / cols;
                BuildWordBlockFit(host, list[i], ax + c * (cw + Gap), ay + r * (ch + Gap), cw, ch);
                shown.Add(list[i]);
            }
        }

        private static int ChooseGridCols(int n, int aw, int ah)
        {
            int best = 1;
            double bestScore = double.MinValue;
            int maxCols = Math.Min(6, n);
            for (int cols = 1; cols <= maxCols; cols++)
            {
                int rows = (n + cols - 1) / cols;
                int cw = (aw - Gap * (cols - 1)) / cols;
                int ch = (ah - Gap * (rows - 1)) / rows;
                if (cw < 250 || ch < 110) continue;
                int waste = cols * rows - n;
                double score = ch * 0.55 + cw * 0.25 - waste * 40.0;
                if (score > bestScore) { bestScore = score; best = cols; }
            }
            return best;
        }

        // 单个位灯块：铺满给定格子（位灯列数/行距自适应）
        private void BuildWordBlockFit(Control host, ArincSignal s, int x, int y, int w, int h)
        {
            List<string> bits = Bits(s);
            if (bits.Count == 0) return;

            int ic = 1;
            int rows = bits.Count;
            int lineH = 0;
            while (ic <= 4)
            {
                rows = (bits.Count + ic - 1) / ic;
                lineH = (h - HdrH - 8) / rows;
                if (lineH >= 20 || ic >= 4) break;
                ic++;
            }
            if (lineH > 46) lineH = 46;
            int contentH = rows * lineH;
            int top = HdrH + 6 + Math.Max(0, (h - HdrH - 8 - contentH) / 2);

            bool hot = ShotLike(s.Name);
            GrpPanel blk = new GrpPanel();
            blk.Title = s.Name + "（" + s.LabelOct + "）";
            blk.HotTitle = hot;
            blk.HeadH = HdrH;
            blk.Font = hot ? DynFont(true, 19.5f) : FBlock;
            blk.Location = new Point(x, y);
            blk.Size = new Size(w, h);
            host.Controls.Add(blk);

            float fpx = Math.Min(22f, Math.Max(12.5f, lineH * 0.7f));
            Font bf = DynFont(false, fpx);
            // 重点位：放大 + 加粗（不再加底色）
            Font bfb = DynFont(true, Math.Min(22f, fpx * 1.2f + 1f));

            int colW = (w - 8) / ic;
            for (int i = 0; i < bits.Count; i++)
            {
                int c = i / rows, r = i % rows;
                BitCell bl = new BitCell();
                bl.Location = new Point(4 + c * colW, top + r * lineH);
                bl.Size = new Size(colW - 2, lineH);
                bl.Text = bits[i];
                bl.Hot = ShotLike(bits[i]);
                bl.Font = bl.Hot ? bfb : bf;
                blk.Controls.Add(bl);
            }
        }

        // ============================================================
        // 辅助：分区面板 / 命令按钮 / 读取命令表
        // ============================================================
        private GrpPanel AddGroup(Control host, string title, int x, int y, int w, int h, bool hot, int headH, Font f)
        {
            GrpPanel g = new GrpPanel();
            g.Title = title;
            g.HotTitle = hot;
            g.HeadH = headH;
            g.Font = f;
            g.Location = new Point(x, y);
            g.Size = new Size(w, h);
            host.Controls.Add(g);
            return g;
        }

        private static CmdBtn MakeHeaderBtn(Control host, string text, int x, int y, int w, int h)
        {
            CmdBtn b = new CmdBtn();
            b.Text = text;
            b.Font = FCap;
            b.Location = new Point(x, y);
            b.Size = new Size(w, h);
            host.Controls.Add(b);
            return b;
        }

        private static List<string> LoadCommands()
        {
            return LoadCommandsByDevice("系统运行命令");
        }

        // 从「APS系统运行命令表」按 所属设备 取命令名（去重、跳“无命令”）
        private static List<string> LoadCommandsByDevice(string device)
        {
            List<string> l = new List<string>();
            try
            {
                System.Data.DataTable t = App.Table("APS系统运行命令表");
                if (t != null)
                {
                    foreach (System.Data.DataRow r in t.Rows)
                    {
                        string dev = Convert.ToString(r["所属设备"]).Trim();
                        if (dev != device) continue;
                        string nm = Convert.ToString(r["APS系统运行命令"]).Trim();
                        if (nm.Length == 0 || nm == "无命令") continue;
                        if (!l.Contains(nm)) l.Add(nm);
                    }
                }
            }
            catch { }
            return l;
        }

        private void BuildCmdBlock(Control host, int x, int y, int w, int h,
            List<string> cmds, int start, int count, int cols, int rows)
        {
            GrpPanel g = new GrpPanel();
            g.Title = "";
            g.HeadH = 0;
            g.Font = FCap;
            g.Location = new Point(x, y);
            g.Size = new Size(w, h);
            host.Controls.Add(g);

            int pad = 6, gap = 6;
            int bw = (w - pad * 2 - gap * (cols - 1)) / cols;
            int bh = (h - pad * 2 - gap * (rows - 1)) / rows;
            for (int i = 0; i < cols * rows; i++)
            {
                int idx = start + i;
                if (idx >= start + count || idx >= cmds.Count) break;
                int c = i % cols, r = i / cols;
                CmdBtn b = new CmdBtn();
                b.Text = cmds[idx];
                b.Font = FBtn;
                b.Location = new Point(pad + c * (bw + gap), pad + r * (bh + gap));
                b.Size = new Size(bw, bh);
                string nm = cmds[idx];
                b.Click += delegate { InvokeCmd(nm); };
                g.Controls.Add(b);
            }
        }

        private sealed class CmdBtn : Control
        {
            private bool hover;

            public CmdBtn()
            {
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
                    | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
                TabStop = false;
                Cursor = Cursors.Hand;
            }

            protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
            protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle r = new Rectangle(1, 1, Width - 3, Height - 3);
                using (GraphicsPath gp = RoundRect(r, 7))
                {
                    using (LinearGradientBrush lb = new LinearGradientBrush(r,
                        hover ? Color.FromArgb(226, 239, 252) : cBtnBg,
                        hover ? Color.FromArgb(202, 222, 244) : cBtnBg2, 90f))
                        g.FillPath(lb, gp);
                    using (Pen p = new Pen(hover ? cGrpHead : cBtnBorder)) g.DrawPath(p, gp);
                }
                TextRenderer.DrawText(g, Text, Font, new Rectangle(4, 0, Width - 8, Height),
                    cBtnText,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
                    | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }

        // 圆角渐变胶囊（顶部通信连接）
        private sealed class Pill : Control
        {
            public Pill()
            {
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
                    | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
                TabStop = false;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
                using (GraphicsPath gp = RoundRect(r, 10))
                {
                    using (LinearGradientBrush lb = new LinearGradientBrush(r, cGrpHead, cGrpHead2, 90f))
                        g.FillPath(lb, gp);
                    using (Pen p = new Pen(cGrpHead)) g.DrawPath(p, gp);
                }
                TextRenderer.DrawText(g, Text, Font, r, Color.White,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
        }

        // APSC 电源开关（开=绿渐变，关=灰蓝）
        private sealed class PowerBtn : Control
        {
            public bool On;

            public PowerBtn()
            {
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
                    | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
                TabStop = false;
                Cursor = Cursors.Hand;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle r = new Rectangle(1, 1, Width - 3, Height - 3);
                using (GraphicsPath gp = RoundRect(r, 10))
                {
                    if (On)
                        using (LinearGradientBrush lb = new LinearGradientBrush(r,
                            Color.FromArgb(22, 138, 78), Color.FromArgb(44, 174, 104), 90f))
                            g.FillPath(lb, gp);
                    else
                        using (LinearGradientBrush lb = new LinearGradientBrush(r,
                            Color.FromArgb(228, 234, 242), Color.FromArgb(206, 216, 228), 90f))
                            g.FillPath(lb, gp);
                    using (Pen p = new Pen(On ? Color.FromArgb(16, 110, 60) : Color.FromArgb(166, 178, 194)))
                        g.DrawPath(p, gp);
                }
                int d = 14;
                using (SolidBrush b = new SolidBrush(On ? Color.FromArgb(196, 255, 218) : Color.FromArgb(152, 162, 178)))
                    g.FillEllipse(b, 14, (Height - d) / 2, d, d);
                TextRenderer.DrawText(g, Text, Font, new Rectangle(34, 0, Width - 38, Height),
                    On ? Color.White : cText,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
        }

        // 圆角数值框（白底、浅灰蓝边、右对齐粗体数值）
        private sealed class RBox : Control
        {
            public RBox()
            {
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
                    | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
                TabStop = false;
            }

            protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
                using (GraphicsPath gp = RoundRect(r, 5))
                {
                    using (SolidBrush b = new SolidBrush(Color.White)) g.FillPath(b, gp);
                    using (Pen p = new Pen(cCellBorder)) g.DrawPath(p, gp);
                }
                TextRenderer.DrawText(g, Text, Font, new Rectangle(2, 0, Width - 8, Height), cText,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter
                    | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }

        private static GraphicsPath RoundRect(Rectangle r, int d)
        {
            GraphicsPath p = new GraphicsPath();
            int x = r.X, y = r.Y, w = r.Width, h = r.Height;
            p.AddArc(x, y, d, d, 180, 90);
            p.AddArc(x + w - d, y, d, d, 270, 90);
            p.AddArc(x + w - d, y + h - d, d, d, 0, 90);
            p.AddArc(x, y + h - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        // ============================================================
        // 自定义绘制：分区面板（白底 + 蓝标题条 + 边框）
        // ============================================================
        private sealed class GrpPanel : Panel
        {
            public string Title = "";
            public bool HotTitle = false;
            public int HeadH = 30;

            public GrpPanel()
            {
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
                    | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
                BackColor = cGrpBody;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
                using (GraphicsPath gp = RoundRect(r, 8))
                {
                    using (SolidBrush b = new SolidBrush(cGrpBody)) g.FillPath(b, gp);
                    if (Title.Length > 0 && HeadH > 0)
                    {
                        GraphicsState st = g.Save();
                        g.SetClip(gp, CombineMode.Intersect);
                        Color h1 = HotTitle ? Color.FromArgb(30, 96, 148) : cGrpHead;
                        Color h2 = HotTitle ? Color.FromArgb(64, 146, 200) : cGrpHead2;
                        using (LinearGradientBrush lb = new LinearGradientBrush(
                            new Rectangle(0, 0, Math.Max(1, Width), Math.Max(1, HeadH)), h1, h2, 90f))
                            g.FillRectangle(lb, 0, 0, Width, HeadH);
                        g.Restore(st);
                    }
                    using (Pen p = new Pen(cGrpBorder)) g.DrawPath(p, gp);
                }
                if (Title.Length > 0 && HeadH > 0)
                {
                    Font tf = Font;
                    float ts = tf.Size;
                    int maxW = Width - 20;
                    while (ts > 11f)
                    {
                        using (Font probe = new Font(tf.FontFamily, ts, tf.Style, tf.Unit))
                        {
                            if (TextRenderer.MeasureText(Title, probe).Width <= maxW) break;
                        }
                        ts -= 0.5f;
                    }
                    if (Math.Abs(ts - tf.Size) > 0.01f)
                        tf = new Font(tf.FontFamily, ts, tf.Style, tf.Unit);
                    TextRenderer.DrawText(g, Title, tf, new Rectangle(10, 0, Width - 16, HeadH), Color.White,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter
                        | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                }
            }
        }

        // ============================================================
        // 位灯格（圆角格 + 红点 LED + 位名；重点位仅放大加粗，不加底色）
        // ============================================================
        private sealed class BitCell : Control
        {
            public bool Hot;

            public BitCell()
            {
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
                    | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
                TabStop = false;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
                Color bg = cCellBg;
                using (GraphicsPath gp = RoundRect(r, 5))
                {
                    using (SolidBrush b = new SolidBrush(bg)) g.FillPath(b, gp);
                    using (Pen p = new Pen(Hot ? cGrpHead2 : cCellBorder)) g.DrawPath(p, gp);
                }
                int d = Math.Max(8, Math.Min(14, Height - 8));
                int left = 5;
                using (SolidBrush b = new SolidBrush(cLed)) g.FillEllipse(b, left, (Height - d) / 2, d, d);
                int tx = left + d + 5;
                Rectangle tr = new Rectangle(tx, 0, Math.Max(8, Width - tx - 2), Height);
                TextRenderer.DrawText(g, Text, Font, tr, cText,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter
                    | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }

        // ============================================================
        // 小工具：标签 / 数值框 / 文本框
        // ============================================================
        private static Label MakeLabel(Control host, string text, int x, int y, int w, int h, bool hot, Font baseFont)
        {
            Label l = new Label();
            l.Text = text;
            if (hot)
            {
                // 重点信号：放大 + 加粗（不加底色/颜色），放大不超过行高
                float hs = baseFont.Size * 1.22f;
                float maxHs = h * 0.72f;
                if (hs > maxHs) hs = maxHs;
                if (hs < baseFont.Size) hs = baseFont.Size;
                hs = (float)Math.Floor(hs * 2) / 2f;
                l.Font = new Font(baseFont.FontFamily, hs, FontStyle.Bold, baseFont.Unit);
                l.ForeColor = cText;
                l.BackColor = Color.Transparent;
            }
            else
            {
                l.Font = baseFont;
                l.ForeColor = cText;
                l.BackColor = Color.Transparent;
            }
            l.Location = new Point(x, y);
            l.Size = new Size(w, h);
            l.TextAlign = ContentAlignment.MiddleLeft;
            l.AutoEllipsis = true;
            l.UseCompatibleTextRendering = false;
            host.Controls.Add(l);
            return l;
        }

        private RBox MakeBox(Control host, int x, int y, int w, int h, ArincSignal s, Font f)
        {
            RBox l = new RBox();
            l.Location = new Point(x, y);
            l.Size = new Size(w, h);
            l.Font = f;
            l.Text = Fmt(s);
            host.Controls.Add(l);
            ValRef r = new ValRef();
            r.S = s; r.L = l;
            refs.Add(r);
            return l;
        }

        private static TextBox MakeTextBox(Control host, int x, int y, int w, int h)
        {
            TextBox t = new TextBox();
            t.Location = new Point(x, y);
            t.Size = new Size(w, Math.Max(40, h));
            t.Multiline = true;
            t.ScrollBars = ScrollBars.Vertical;
            t.ReadOnly = true;
            t.BorderStyle = BorderStyle.FixedSingle;
            t.BackColor = Color.White;
            t.ForeColor = cText;
            t.Font = DynFont(false, 15f);
            host.Controls.Add(t);
            return t;
        }

        // ============================================================
        // 刷新
        // ============================================================
        public void RefreshValues()
        {
            for (int i = 0; i < refs.Count; i++)
            {
                ValRef r = refs[i];
                string t = Fmt(r.S);
                if (r.L.Text != t) r.L.Text = t;
            }
            if (lblClock != null)
            {
                string ck = "刷新时间：" + DateTime.Now.ToString("HH:mm:ss");
                if (lblClock.Text != ck) lblClock.Text = ck;
            }
            // 下发区实时显示：供电电压/电流、数据包确认字、APSC电源灯
            if (lblVolt != null)
            {
                double d;
                string s = (VarBus.TryGetDouble("APSC供电电压(V)", out d) ? d.ToString("0.00", Inv) : "0.00") + " V";
                if (lblVolt.Text != s) lblVolt.Text = s;
            }
            if (lblCurr != null)
            {
                double d;
                string s = (VarBus.TryGetDouble("APSC供电电流(A)", out d) ? d.ToString("0.00", Inv) : "0.00") + " A";
                if (lblCurr.Text != s) lblCurr.Text = s;
            }
            if (lblConfirm != null)
            {
                string cs;
                string s = (VarBus.TryGet("数据包确认字", out cs) && cs.Length > 0) ? cs : "0.00";
                if (lblConfirm.Text != s) lblConfirm.Text = s;
            }
            if (sendPanel != null && !sendPanel.IsDisposed) sendPanel.RefreshLive();
            UpdatePowerUi();
        }

        private static string Fmt(ArincSignal s)
        {
            if (s == null) return "";
            string sp = ArincCodec.SpecialText(s, s.RawWord, s.Value);
            if (sp != null) return sp;
            double v = s.Value;
            if (double.IsNaN(v) || double.IsInfinity(v)) return "0";
            return v.ToString("0.###");
        }

        // 未显示信号：三页全部排完后再算
        private void UpdateUnshownSummary()
        {
            int unCnt = 0;
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < all.Count; i++)
                if (!shown.Contains(all[i]))
                {
                    unCnt++;
                    if (sb.Length > 0) sb.Append("\r\n");
                    sb.Append(all[i].LabelOct + "  " + all[i].Direction + "  " + all[i].Name);
                }
            if (btnUnshown != null)
                btnUnshown.Text = "未显示信号（" + unCnt + "）…";
            if (lblUnNote != null)
                lblUnNote.Text = unCnt == 0 ? "全部信号均已排入新版三页界面。"
                    : "以下 " + unCnt + " 条信号未排入新版三页（点右上按钮查看）：\r\n\r\n" + sb.ToString();
        }

        // ============================================================
        // 「未显示信号」小窗口
        // ============================================================
        private void OpenUnshown()
        {
            Form f = CreateUnshownForm();
            f.Show(this);
        }

        public Form CreateUnshownForm()
        {
            List<ArincSignal> left = new List<ArincSignal>();
            for (int i = 0; i < all.Count; i++)
                if (!shown.Contains(all[i])) left.Add(all[i]);
            return new UnshownSignalsForm(left, protoName);
        }
    }

    // ============================================================
    // 独立窗口包装（--dialog=newlayout / 菜单打开的核对窗口用）
    // ============================================================
    public sealed class NewLayoutForm : Form
    {
        public static int StartTab
        {
            get { return NewLayoutPanel.StartTab; }
            set { NewLayoutPanel.StartTab = value; }
        }

        private readonly NewLayoutPanel panel;

        public NewLayoutForm()
        {
            Text = "新版主界面（2019 / 2034）";
            AutoScaleMode = AutoScaleMode.None;
            ClientSize = new Size(1920, 960);
            BackColor = Color.FromArgb(242, 244, 247);
            StartPosition = FormStartPosition.CenterScreen;
            panel = new NewLayoutPanel("");
            panel.Dock = DockStyle.Fill;
            Controls.Add(panel);
        }

        public Form CreateUnshownForm() { return panel.CreateUnshownForm(); }
    }

    // ============================================================
    // 单独小界面：列出未排入新版三页的信号
    // ============================================================
    public sealed class UnshownSignalsForm : Form
    {
        public UnshownSignalsForm(List<ArincSignal> list, string protoName)
        {
            Text = "未显示信号（" + list.Count + "）· " + protoName;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(760, 520);
            BackColor = Color.FromArgb(240, 240, 240);
            Font = new Font("Microsoft YaHei", 16f, FontStyle.Regular, GraphicsUnit.Pixel);
            MinimumSize = new Size(460, 300);

            Label tip = new Label();
            tip.Text = list.Count == 0
                ? "全部信号均已排入新版三页界面。"
                : "以下信号未排入新版三页界面（共 " + list.Count + " 条）：";
            tip.Location = new Point(12, 10);
            tip.Size = new Size(730, 26);
            tip.TextAlign = ContentAlignment.MiddleLeft;
            tip.UseCompatibleTextRendering = false;
            Controls.Add(tip);

            ListBox lb = new ListBox();
            lb.Location = new Point(12, 40);
            lb.Size = new Size(736, 468);
            lb.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            lb.Font = new Font("Microsoft YaHei", 16f, FontStyle.Regular, GraphicsUnit.Pixel);
            lb.IntegralHeight = false;
            lb.BorderStyle = BorderStyle.FixedSingle;
            for (int i = 0; i < list.Count; i++)
            {
                ArincSignal s = list[i];
                lb.Items.Add(s.LabelOct + "   " + s.Direction + "   " + s.Name);
            }
            Controls.Add(lb);
        }
    }
}
