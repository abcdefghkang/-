using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace ProductCtrl
{
    // ============================================================
    // core 分支最小显示窗口（核心功能清单 §3）
    //   · 链路状态：6 条对外通道的连接/模拟标记、收发帧数、错帧、丢帧、最近错误
    //   · 产品数据：当前协议版本上行报文的全部信号（含状态/故障位）
    //   · 429：标号/方向/名称/值/单位/SSM
    //   · 曲线：10 路上行模拟量趋势（1 分钟窗）
    //   · 日志：与 应用程序\试验日志.log 同一份内容
    // 不做像素对位，只保证“数值跟着通讯层动、断链看得见”。
    // ============================================================
    public sealed class CoreWindow : Form
    {
        private readonly DataGridView gvLink = new DataGridView();
        private readonly DataGridView gvProduct = new DataGridView();
        private readonly DataGridView gv429 = new DataGridView();
        private readonly TrendPanel trend = new TrendPanel();
        private readonly TextBox txtLog = new TextBox();
        private readonly Label lblHead = new Label();
        private TabControl tabsHost;
        public int StartTab = 0;

        private System.Windows.Forms.Timer timer;
        private bool bgStarted;
        private int tick;
        private int refreshCount;
        private DateTime lastLog = DateTime.MinValue;
        private readonly List<RiuField> productFields = new List<RiuField>();
        private readonly List<ArincSignal> sig429 = new List<ArincSignal>();
        private string logPath = "";

        public CoreWindow()
        {
            Text = "产品测控软件 · 核心功能（对外通讯 / 数据 / 显示）";
            Width = 1360;
            Height = 900;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(245, 246, 248);

            lblHead.Dock = DockStyle.Fill;
            lblHead.TextAlign = ContentAlignment.MiddleLeft;
            lblHead.Padding = new Padding(10, 0, 0, 0);
            lblHead.Font = new Font("微软雅黑", 11F, FontStyle.Bold);
            lblHead.Text = "链路状态";
            Panel top = new Panel();
            top.Dock = DockStyle.Top;
            top.Height = 38;
            top.Controls.Add(lblHead);

            BuildLinkGrid();
            BuildTabs();

            Controls.Add(MakeSplit());
            Controls.Add(top);
        }

        private Control MakeSplit()
        {
            Panel topWrap = new Panel();
            topWrap.Dock = DockStyle.Top;
            topWrap.Height = 196;
            topWrap.Padding = new Padding(8, 0, 8, 4);
            topWrap.Controls.Add(gvLink);

            tabsHost = new TabControl();
            tabsHost.Dock = DockStyle.Fill;
            tabsHost.Font = new Font("微软雅黑", 9F);
            TabControl tabs = tabsHost;

            TabPage p1 = new TabPage("产品上行数据");
            p1.Controls.Add(gvProduct);
            TabPage p2 = new TabPage("429 信号");
            p2.Controls.Add(gv429);
            TabPage p3 = new TabPage("趋势曲线");
            p3.Controls.Add(trend);
            TabPage p4 = new TabPage("运行日志");
            p4.Controls.Add(txtLog);
            tabs.TabPages.Add(p1);
            tabs.TabPages.Add(p2);
            tabs.TabPages.Add(p3);
            tabs.TabPages.Add(p4);

            Panel body = new Panel();
            body.Dock = DockStyle.Fill;
            body.Padding = new Padding(8, 0, 8, 8);
            body.Controls.Add(tabs);

            // 先加 fill 再加 top，WinForms 逆序停靠，top 才会真正占住上方
            Panel host = new Panel();
            host.Dock = DockStyle.Fill;
            host.Controls.Add(body);
            host.Controls.Add(topWrap);
            return host;
        }

        private void BuildLinkGrid()
        {
            gvLink.Dock = DockStyle.Fill;
            gvLink.ReadOnly = true;
            gvLink.AllowUserToAddRows = false;
            gvLink.RowHeadersVisible = false;
            gvLink.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            gvLink.Font = new Font("微软雅黑", 9F);
            gvLink.BackgroundColor = Color.White;
            gvLink.RowTemplate.Height = 24;
            gvLink.Columns.Add("name", "通道");
            gvLink.Columns.Add("endpoint", "参数");
            gvLink.Columns.Add("state", "状态");
            gvLink.Columns.Add("rx", "收帧");
            gvLink.Columns.Add("tx", "发帧");
            gvLink.Columns.Add("err", "错帧");
            gvLink.Columns.Add("lost", "丢帧");
            gvLink.Columns.Add("detail", "说明");
            for (int i = 0; i < gvLink.Columns.Count; i++)
                gvLink.Columns[i].SortMode = DataGridViewColumnSortMode.NotSortable;
            gvLink.Columns[0].FillWeight = 12;
            gvLink.Columns[1].FillWeight = 30;
            gvLink.Columns[2].FillWeight = 8;
            gvLink.Columns[3].FillWeight = 8;
            gvLink.Columns[4].FillWeight = 8;
            gvLink.Columns[5].FillWeight = 8;
            gvLink.Columns[6].FillWeight = 8;
            gvLink.Columns[7].FillWeight = 60;
        }

        private void BuildTabs()
        {
            gvProduct.Dock = DockStyle.Fill;
            gvProduct.ReadOnly = true;
            gvProduct.AllowUserToAddRows = false;
            gvProduct.RowHeadersVisible = false;
            gvProduct.Font = new Font("微软雅黑", 9F);
            gvProduct.BackgroundColor = Color.White;
            gvProduct.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            gvProduct.Columns.Add("sig", "信号");
            gvProduct.Columns.Add("val", "值");
            gvProduct.Columns.Add("unit", "单位");
            gvProduct.Columns.Add("type", "类型");
            gvProduct.Columns.Add("src", "来源");
            gvProduct.Columns[0].FillWeight = 46;
            gvProduct.Columns[1].FillWeight = 22;
            gvProduct.Columns[2].FillWeight = 10;
            gvProduct.Columns[3].FillWeight = 10;
            gvProduct.Columns[4].FillWeight = 12;

            gv429.Dock = DockStyle.Fill;
            gv429.ReadOnly = true;
            gv429.AllowUserToAddRows = false;
            gv429.RowHeadersVisible = false;
            gv429.Font = new Font("微软雅黑", 9F);
            gv429.BackgroundColor = Color.White;
            gv429.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            gv429.Columns.Add("dir", "方向");
            gv429.Columns.Add("label", "标号(OCT)");
            gv429.Columns.Add("name", "信号");
            gv429.Columns.Add("val", "值");
            gv429.Columns.Add("unit", "单位");
            gv429.Columns.Add("ssm", "SSM");
            gv429.Columns[0].FillWeight = 10;
            gv429.Columns[1].FillWeight = 14;
            gv429.Columns[2].FillWeight = 44;
            gv429.Columns[3].FillWeight = 18;
            gv429.Columns[4].FillWeight = 8;
            gv429.Columns[5].FillWeight = 8;

            trend.Dock = DockStyle.Fill;

            txtLog.Dock = DockStyle.Fill;
            txtLog.Multiline = true;
            txtLog.ReadOnly = true;
            txtLog.ScrollBars = ScrollBars.Both;
            txtLog.WordWrap = false;
            txtLog.Font = new Font("Consolas", 9F);
            txtLog.BackColor = Color.FromArgb(30, 32, 36);
            txtLog.ForeColor = Color.FromArgb(210, 214, 220);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            bgStarted = true;
            CommHub.StartBackground();
            BuildRows();
            logPath = App.LogFilePath();
            if (StartTab > 0 && tabsHost != null && StartTab < tabsHost.TabPages.Count)
                tabsHost.SelectedIndex = StartTab;

            timer = new System.Windows.Forms.Timer();
            timer.Interval = 100;
            timer.Tick += delegate { Tick(); };
            timer.Start();

            FormClosing += delegate
            {
                if (bgStarted) { bgStarted = false; CommHub.StopBackground(); }
                if (timer != null) timer.Stop();
            };
        }

        // 行只建一次，之后按 VarBus 值刷新，避免每拍重建控件
        private void BuildRows()
        {
            gvProduct.Rows.Clear();
            productFields.Clear();
            int rxId = CommHub.Riu4B.RxMsgId;
            List<RiuField> fs = RiuProtocol.FieldsOf(rxId);
            // 先排连续量（量纲/单位有意义），再排离散量（状态位/故障位），便于一眼看到主要参数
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

            gv429.Rows.Clear();
            sig429.Clear();
            for (int i = 0; i < ProtocolRepo.Signals.Count; i++)
            {
                ArincSignal s = ProtocolRepo.Signals[i];
                sig429.Add(s);
                gv429.Rows.Add(s.Direction, s.LabelOct, s.Name, "", s.Unit, s.SsmText);
            }

            gvLink.Rows.Clear();
            for (int i = 0; i < CommHub.All.Length; i++) gvLink.Rows.Add("", "", "", "", "", "", "", "");

            // 曲线取前 10 个非离散量信号（量纲随协议版本变化，不做硬编码名单）
            List<string> keys = new List<string>();
            for (int i = 0; i < productFields.Count && keys.Count < 10; i++)
            {
                if (productFields[i].IsBit) continue;
                keys.Add(productFields[i].Name);
            }
            trend.SetSeries(keys);
        }

        private void Tick()
        {
            tick++;
            // 通讯轮询由 CommHub 后台线程统一驱动，这里只刷新显示
            try
            {
                if (tick % 3 == 0) RefreshLink();
                if (tick % 5 == 0) RefreshValues();
                if (DateTime.Now.Subtract(lastLog).TotalSeconds >= 1.0)
                {
                    lastLog = DateTime.Now;
                    RefreshLog();
                }
                refreshCount++;
                lblHead.Text = string.Format(CultureInfo.InvariantCulture,
                    "链路状态   协议版本 {0}   报文 {1}R/{2}T 帧长 {3}/{4}   刷新 {5} 次   {6}",
                    CommHub.ProtocolVersion, CommHub.Riu4B.RxMsgId, CommHub.Riu4B.TxMsgId,
                    CommHub.Riu4B.RxLen, CommHub.Riu4B.TxLen, refreshCount, DateTime.Now.ToString("HH:mm:ss"));
            }
            catch (Exception ex) { if (tick % 20 == 1) App.CrashLog("链路总览刷新异常", ex); }
        }

        private void RefreshLink()
        {
            for (int i = 0; i < CommHub.All.Length && i < gvLink.Rows.Count; i++)
            {
                ChanStatus s = CommHub.All[i].Status;
                DataGridViewRow r = gvLink.Rows[i];
                // 通道名带通讯方式（422/429/TCP/串口/Modbus），让用户一眼看清每路是什么链路；
                // 参数列 Endpoint 已含 COM 号/波特率/校验 或 IP:端口。
                r.Cells[0].Value = string.IsNullOrEmpty(s.Kind) ? s.Name : s.Name + " [" + s.Kind + "]";
                r.Cells[1].Value = s.Endpoint;
                // 初始化采集失败或采集异常的路明确显示「通讯失败」，只改这一格文字与颜色
                bool failed = s.Failed || s.Fault;
                string stateText = s.StateText;
                r.Cells[2].Value = stateText;
                r.Cells[3].Value = s.Rx;
                r.Cells[4].Value = s.Tx;
                r.Cells[5].Value = s.Err;
                r.Cells[6].Value = s.Lost;
                string d = s.Detail;
                if (!string.IsNullOrEmpty(s.LastError)) d += (d.Length > 0 ? "；" : "") + s.LastError;
                r.Cells[7].Value = d;
                // 状态色：失败/未开=红，模拟=橙，在线=绿
                Color c = failed ? Color.FromArgb(190, 40, 40)
                    : (!s.Opened ? Color.FromArgb(200, 60, 60)
                    : (s.Simulated ? Color.FromArgb(200, 130, 20) : Color.FromArgb(20, 140, 70)));
                r.Cells[2].Style.ForeColor = c;
                r.Cells[2].Style.Font = new Font("微软雅黑", 9F, FontStyle.Bold);
            }
        }

        private void RefreshValues()
        {
            int rxId = CommHub.Riu4B.RxMsgId;
            for (int i = 0; i < productFields.Count && i < gvProduct.Rows.Count; i++)
            {
                RiuField f = productFields[i];
                object v = VarBus.Get("RIU" + rxId + "." + f.Name);
                gvProduct.Rows[i].Cells[1].Value = Format(v);
            }
            for (int i = 0; i < sig429.Count && i < gv429.Rows.Count; i++)
            {
                ArincSignal s = sig429[i];
                gv429.Rows[i].Cells[3].Value = s.Value.ToString("0.###", CultureInfo.InvariantCulture);
                gv429.Rows[i].Cells[5].Value = s.SsmText;
            }
            // 曲线采样：按曲线序列名取产品上行当前值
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

        private static string Format(object v)
        {
            if (v == null) return "";
            if (v is bool) return ((bool)v) ? "1" : "0";
            double d;
            if (double.TryParse(Convert.ToString(v, CultureInfo.InvariantCulture),
                    NumberStyles.Any, CultureInfo.InvariantCulture, out d))
                return d.ToString("0.###", CultureInfo.InvariantCulture);
            return Convert.ToString(v);
        }

        private void RefreshLog()
        {
            try
            {
                if (!File.Exists(logPath)) { txtLog.Text = "（日志尚未生成：" + logPath + "）"; return; }
                string[] lines = File.ReadAllLines(logPath, Encoding.Default);
                int start = Math.Max(0, lines.Length - 200);
                StringBuilder sb = new StringBuilder();
                for (int i = start; i < lines.Length; i++) sb.AppendLine(lines[i]);
                txtLog.Text = sb.ToString();
                txtLog.SelectionStart = txtLog.Text.Length;
                txtLog.ScrollToCaret();
            }
            catch (Exception ex) { txtLog.Text = "日志读取失败：" + ex.Message; }
        }

        private static bool IsHeader(string n)
        {
            if (n.StartsWith("包头", StringComparison.Ordinal)) return true;
            if (n.IndexOf("校验和", StringComparison.Ordinal) >= 0) return true;
            if (n.IndexOf("帧计数", StringComparison.Ordinal) >= 0) return true;
            if (n.IndexOf("帧长度", StringComparison.Ordinal) >= 0) return true;
            if (n.IndexOf("包计数", StringComparison.Ordinal) >= 0) return true;
            if (n.IndexOf("包长度", StringComparison.Ordinal) >= 0) return true;
            if (n == "保留字" || n == "备份") return true;
            return false;
        }
    }

    // 10 路趋势：环形缓冲 + 自动量程，只画曲线不引入第三方图表库
    public sealed class TrendPanel : Control
    {
        public readonly List<string> Series = new List<string>();
        private readonly Dictionary<string, Queue<double>> data = new Dictionary<string, Queue<double>>();
        private readonly int capacity = 600;   // 100 ms 采样 ≈ 1 分钟
        private readonly Font axisFont = new Font("微软雅黑", 7.5F);
        private readonly Font legendFont = new Font("微软雅黑", 8F);
        private readonly Font hintFont = new Font("微软雅黑", 10F);
        private static readonly Color[] Palette = new Color[] {
            Color.FromArgb(31,119,180), Color.FromArgb(255,127,14), Color.FromArgb(44,160,44),
            Color.FromArgb(214,39,40), Color.FromArgb(148,103,189), Color.FromArgb(140,86,75),
            Color.FromArgb(227,119,194), Color.FromArgb(127,127,127), Color.FromArgb(188,189,34),
            Color.FromArgb(23,190,207)
        };

        public TrendPanel()
        {
            DoubleBuffered = true;
            BackColor = Color.White;
        }

        public void SetSeries(List<string> keys)
        {
            Series.Clear();
            data.Clear();
            for (int i = 0; i < keys.Count; i++)
            {
                Series.Add(keys[i]);
                data[keys[i]] = new Queue<double>();
            }
            Invalidate();
        }

        public void Push(Dictionary<string, double> sample)
        {
            for (int i = 0; i < Series.Count; i++)
            {
                Queue<double> q;
                if (!data.TryGetValue(Series[i], out q)) { q = new Queue<double>(); data[Series[i]] = q; }
                double v;
                q.Enqueue(sample.TryGetValue(Series[i], out v) ? v : double.NaN);
                while (q.Count > capacity) q.Dequeue();
            }
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle plot = new Rectangle(60, 20, Width - 80, Height - 60);
            if (plot.Width < 50 || plot.Height < 40) return;

            double lo = double.MaxValue, hi = double.MinValue;
            for (int i = 0; i < Series.Count; i++)
            {
                Queue<double> q;
                if (!data.TryGetValue(Series[i], out q)) continue;
                foreach (double v in q)
                {
                    if (double.IsNaN(v)) continue;
                    if (v < lo) lo = v;
                    if (v > hi) hi = v;
                }
            }
            if (lo == double.MaxValue) { lo = 0; hi = 1; }
            if (hi - lo < 1e-9) { hi = lo + 1; }

            using (Pen grid = new Pen(Color.FromArgb(230, 232, 236)))
            {
                for (int i = 0; i <= 4; i++)
                {
                    int y = plot.Top + plot.Height * i / 4;
                    g.DrawLine(grid, plot.Left, y, plot.Right, y);
                    double val = hi - (hi - lo) * i / 4;
                    g.DrawString(val.ToString("0.##", CultureInfo.InvariantCulture),
                        axisFont, Brushes.Gray, 4, y - 8);
                }
            }
            g.DrawRectangle(Pens.Gray, plot);

            int n = 0;
            int maxCount = 1;
            for (int i = 0; i < Series.Count; i++)
            {
                Queue<double> qq;
                if (data.TryGetValue(Series[i], out qq) && qq.Count > maxCount) maxCount = qq.Count;
            }
            double stepX = (double)plot.Width / Math.Max(1, Math.Min(capacity, maxCount) - 1);

            for (int i = 0; i < Series.Count; i++)
            {
                Queue<double> q;
                if (!data.TryGetValue(Series[i], out q) || q.Count < 2) continue;
                PointF[] pts = new PointF[q.Count];
                int k = 0;
                foreach (double v in q)
                {
                    float x = (float)(plot.Right - (q.Count - 1 - k) * stepX);
                    float y = float.IsNaN((float)v)
                        ? plot.Bottom
                        : (float)(plot.Bottom - (v - lo) / (hi - lo) * plot.Height);
                    pts[k] = new PointF(x, y);
                    k++;
                }
                using (Pen p = new Pen(Palette[i % Palette.Length], 1.6F))
                    g.DrawLines(p, pts);
                // 图例（左上角，白底避免压曲线）
                int ly = plot.Top + 4 + n * 14;
                using (SolidBrush b = new SolidBrush(Color.FromArgb(230, 255, 255, 255)))
                    g.FillRectangle(b, plot.Left + 4, ly - 1, 150, 13);
                using (SolidBrush b = new SolidBrush(Palette[i % Palette.Length]))
                    g.FillRectangle(b, plot.Left + 8, ly + 1, 10, 10);
                g.DrawString(Series[i], legendFont, Brushes.DimGray, plot.Left + 22, ly);
                n++;
            }
            if (n == 0)
                g.DrawString("等待数据…", hintFont, Brushes.Silver, plot.Left + 12, plot.Top + 12);
        }
    }
}
