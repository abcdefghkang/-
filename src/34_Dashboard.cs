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
    // 主界面（美化版 Dashboard）
    //   左上：操作（试验状态 / 立即发送 4B·4C / APSC 电源 / 完整操作界面）
    //   左下：六条对外通道链路状态
    //   中间：实时参数（当前协议版本上行报文的连续量，量纲+单位）
    //   右上：置位与故障（只列处于 1 的状态位/故障位）
    //   右下：运行日志（与 应用程序\试验日志.log 同源）
    // 只保留有实际实现的功能入口，装饰性控件不再复刻；原完整面板仍可从菜单打开。
    // ============================================================
    public sealed class DashboardPanel : Panel
    {
        private static readonly Color C_Bg = Color.FromArgb(242, 244, 248);
        private static readonly Color C_Card = Color.White;
        private static readonly Color C_Line = Color.FromArgb(226, 230, 236);
        private static readonly Color C_Text = Color.FromArgb(31, 41, 55);
        private static readonly Color C_Sub = Color.FromArgb(107, 114, 128);
        private static readonly Color C_Primary = Color.FromArgb(31, 111, 235);
        private static readonly Color C_Ok = Color.FromArgb(23, 163, 74);
        private static readonly Color C_Warn = Color.FromArgb(217, 119, 6);
        private static readonly Color C_Bad = Color.FromArgb(220, 38, 38);

        private readonly DataGridView grid = new DataGridView();
        private readonly ListBox alarms = new ListBox();
        private readonly TextBox logBox = new TextBox();
        private readonly Panel linkCard = new Panel();
        private readonly Label lblTitle = new Label();
        private readonly Label lblMode = new Label();
        private readonly Label lblClock = new Label();
        private readonly Button btnTest = new Button();
        private readonly List<Label[]> linkRows = new List<Label[]>();
        private readonly List<RiuField> analog = new List<RiuField>();

        private System.Windows.Forms.Timer timer;
        private int tick;
        private int refresh;
        private DateTime lastLog = DateTime.MinValue;
        private string logPath = "";

        public DashboardPanel()
        {
            BackColor = C_Bg;
            Font = new Font("微软雅黑", 10.5F);

            // 顶部标题条
            Panel header = new Panel();
            header.Dock = DockStyle.Top;
            header.Height = 62;
            header.BackColor = C_Primary;
            header.Paint += PaintHeader;

            lblTitle.Text = "产品测控";
            lblTitle.Font = new Font("微软雅黑", 16F, FontStyle.Bold);
            lblTitle.ForeColor = Color.White;
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(20, 12);

            lblMode.Text = "数据模拟";
            lblMode.Font = new Font("微软雅黑", 10F);
            lblMode.ForeColor = Color.FromArgb(220, 235, 255);
            lblMode.AutoSize = true;
            lblMode.Location = new Point(150, 24);

            lblClock.Text = "";
            lblClock.Font = new Font("微软雅黑", 10.5F);
            lblClock.ForeColor = Color.White;
            lblClock.AutoSize = false;
            lblClock.Size = new Size(210, 26);
            lblClock.TextAlign = ContentAlignment.MiddleRight;
            lblClock.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            lblClock.Location = new Point(1000, 18);

            btnTest.Text = "开始试验";
            StyleButton(btnTest, Color.FromArgb(255, 255, 255), C_Primary, 10.5F);
            btnTest.Size = new Size(112, 32);
            btnTest.Location = new Point(240, 15);
            btnTest.Click += delegate { ToggleTest(); };

            header.Controls.Add(lblTitle);
            header.Controls.Add(lblMode);
            header.Controls.Add(lblClock);
            header.Controls.Add(btnTest);
            header.Resize += delegate
            {
                lblClock.Location = new Point(Math.Max(240, header.Width - lblClock.Width - 18), 18);
            };

            // 主体三列：操作/链路 | 实时参数 | 告警/日志
            TableLayoutPanel body = new TableLayoutPanel();
            body.Dock = DockStyle.Fill;
            body.BackColor = C_Bg;
            body.Padding = new Padding(12);
            body.ColumnCount = 3;
            body.RowCount = 1;
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 300F));
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 340F));
            body.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            body.Controls.Add(BuildLeft(), 0, 0);
            body.Controls.Add(BuildCenter(), 1, 0);
            body.Controls.Add(BuildRight(), 2, 0);

            Controls.Add(body);
            Controls.Add(header);
        }

        private void PaintHeader(object sender, PaintEventArgs e)
        {
            Panel p = (Panel)sender;
            using (LinearGradientBrush b = new LinearGradientBrush(
                new Rectangle(0, 0, Math.Max(2, p.Width), Math.Max(2, p.Height)),
                Color.FromArgb(26, 96, 214), Color.FromArgb(56, 140, 245), LinearGradientMode.Horizontal))
                e.Graphics.FillRectangle(b, p.ClientRectangle);
        }

        private Control BuildLeft()
        {
            TableLayoutPanel col = new TableLayoutPanel();
            col.Dock = DockStyle.Fill;
            col.ColumnCount = 1;
            col.RowCount = 2;
            col.RowStyles.Add(new RowStyle(SizeType.Absolute, 268F));
            col.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            Card op = new Card("操作");
            op.Dock = DockStyle.Fill;
            op.Margin = new Padding(0, 0, 0, 10);

            Button b4b = FlatButton("立即发送 RIU4B 帧", C_Primary, Color.White);
            b4b.Click += delegate { SendNow(false); };
            Button b4c = FlatButton("立即发送 RIU4C 帧", C_Primary, Color.White);
            b4c.Click += delegate { SendNow(true); };
            Button bp = FlatButton("APSC 电源 开 / 关", Color.FromArgb(240, 243, 248), C_Text);
            bp.Click += delegate { TogglePower(); };
            Button bfull = FlatButton("完整操作界面…", Color.FromArgb(240, 243, 248), C_Text);
            bfull.Click += delegate { OpenFullPanel(); };
            Button bdbg = FlatButton("通讯调试…", Color.FromArgb(240, 243, 248), C_Text);
            bdbg.Click += delegate { CommDebugForm f = new CommDebugForm(); f.ShowDialog(FindForm()); };

            int y = 40;
            Button[] arr = new Button[] { b4b, b4c, bp, bfull, bdbg };
            for (int i = 0; i < arr.Length; i++)
            {
                arr[i].Location = new Point(14, y);
                arr[i].Width = 250;
                op.Controls.Add(arr[i]);
                y += 44;
            }

            Card links = new Card("链路状态");
            links.Dock = DockStyle.Fill;
            linkCard.Dock = DockStyle.Fill;
            linkCard.BackColor = C_Card;
            BuildLinkRows();
            links.Controls.Add(linkCard);

            col.Controls.Add(op, 0, 0);
            col.Controls.Add(links, 0, 1);
            return col;
        }

        private void BuildLinkRows()
        {
            linkCard.Controls.Clear();
            linkRows.Clear();
            for (int i = 0; i < CommHub.All.Length; i++)
            {
                Label dot = new Label();
                dot.Text = "●";
                dot.ForeColor = C_Ok;
                dot.AutoSize = false;
                dot.SetBounds(8, 6 + i * 34, 18, 24);
                dot.Font = new Font("微软雅黑", 11F);

                Label name = new Label();
                name.Text = CommHub.All[i].Name;
                name.AutoSize = false;
                name.SetBounds(28, 6 + i * 34, 100, 24);
                name.TextAlign = ContentAlignment.MiddleLeft;
                name.ForeColor = C_Text;

                Label st = new Label();
                st.Text = "未开";
                st.AutoSize = false;
                st.SetBounds(126, 6 + i * 34, 46, 24);
                st.TextAlign = ContentAlignment.MiddleLeft;
                st.ForeColor = C_Sub;

                Label cnt = new Label();
                cnt.Text = "";
                cnt.AutoSize = false;
                cnt.SetBounds(172, 6 + i * 34, 96, 24);
                cnt.TextAlign = ContentAlignment.MiddleRight;
                cnt.ForeColor = C_Sub;
                cnt.Font = new Font("微软雅黑", 9.5F);

                linkCard.Controls.Add(dot);
                linkCard.Controls.Add(name);
                linkCard.Controls.Add(st);
                linkCard.Controls.Add(cnt);
                linkRows.Add(new Label[] { dot, name, st, cnt });
            }
        }

        private Control BuildCenter()
        {
            Card card = new Card("实时参数（当前协议版本上行报文）");
            card.Dock = DockStyle.Fill;
            card.Margin = new Padding(0, 0, 10, 0);

            grid.Dock = DockStyle.Fill;
            grid.BorderStyle = BorderStyle.None;
            grid.BackgroundColor = C_Card;
            grid.GridColor = Color.FromArgb(238, 241, 245);
            grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            grid.RowHeadersVisible = false;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.AllowUserToResizeRows = false;
            grid.ReadOnly = true;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.MultiSelect = false;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.ColumnHeadersHeight = 36;
            grid.RowTemplate.Height = 28;
            grid.EnableHeadersVisualStyles = false;
            grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(247, 249, 252);
            grid.ColumnHeadersDefaultCellStyle.ForeColor = C_Sub;
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("微软雅黑", 10F, FontStyle.Bold);
            grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Color.FromArgb(247, 249, 252);
            grid.DefaultCellStyle.Font = new Font("微软雅黑", 11F);
            grid.DefaultCellStyle.ForeColor = C_Text;
            grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(232, 241, 255);
            grid.DefaultCellStyle.SelectionForeColor = C_Text;
            grid.DefaultCellStyle.Padding = new Padding(6, 0, 6, 0);

            grid.Columns.Add("name", "参数");
            grid.Columns.Add("val", "值");
            grid.Columns.Add("unit", "单位");
            grid.Columns.Add("src", "来源");
            grid.Columns[0].FillWeight = 52;
            grid.Columns[1].FillWeight = 20;
            grid.Columns[2].FillWeight = 12;
            grid.Columns[3].FillWeight = 16;

            card.Controls.Add(grid);
            return card;
        }

        private Control BuildRight()
        {
            TableLayoutPanel col = new TableLayoutPanel();
            col.Dock = DockStyle.Fill;
            col.ColumnCount = 1;
            col.RowCount = 2;
            col.RowStyles.Add(new RowStyle(SizeType.Percent, 42F));
            col.RowStyles.Add(new RowStyle(SizeType.Percent, 58F));

            Card alarmCard = new Card("置位与故障（仅列处于 1 的位）");
            alarmCard.Dock = DockStyle.Fill;
            alarmCard.Margin = new Padding(0, 0, 0, 10);

            alarms.Dock = DockStyle.Fill;
            alarms.BorderStyle = BorderStyle.None;
            alarms.Font = new Font("微软雅黑", 10.5F);
            alarms.ForeColor = C_Text;
            alarms.IntegralHeight = false;
            alarms.BackColor = C_Card;
            alarmCard.Controls.Add(alarms);

            Card logCard = new Card("运行日志");
            logCard.Dock = DockStyle.Fill;

            logBox.Dock = DockStyle.Fill;
            logBox.Multiline = true;
            logBox.ReadOnly = true;
            logBox.ScrollBars = ScrollBars.Vertical;
            logBox.WordWrap = false;
            logBox.BorderStyle = BorderStyle.None;
            logBox.Font = new Font("Consolas", 9.5F);
            logBox.BackColor = Color.FromArgb(250, 251, 253);
            logBox.ForeColor = Color.FromArgb(55, 65, 81);
            logCard.Controls.Add(logBox);

            col.Controls.Add(alarmCard, 0, 0);
            col.Controls.Add(logCard, 0, 1);
            return col;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            BuildRows();
            logPath = App.LogFilePath();
            timer = new System.Windows.Forms.Timer();
            timer.Interval = 500;
            timer.Tick += delegate { RefreshView(); };
            timer.Start();
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            if (timer != null) { timer.Stop(); timer.Dispose(); timer = null; }
            base.OnHandleDestroyed(e);
        }

        private bool IsHeader(string n)
        {
            if (n.StartsWith("包头", StringComparison.Ordinal)) return true;
            if (n.IndexOf("校验和", StringComparison.Ordinal) >= 0) return true;
            if (n.IndexOf("帧计", StringComparison.Ordinal) >= 0) return true;
            if (n.IndexOf("帧长度", StringComparison.Ordinal) >= 0) return true;
            if (n.IndexOf("包计", StringComparison.Ordinal) >= 0) return true;
            if (n.IndexOf("包长度", StringComparison.Ordinal) >= 0) return true;
            if (n == "保留字" || n == "备份") return true;
            return false;
        }

        private int lastRxId;

        private void BuildRows()
        {
            grid.Rows.Clear();
            analog.Clear();
            int rxId = CommHub.Riu4B.RxMsgId;
            if (rxId <= 0) rxId = 100;
            lastRxId = rxId;
            List<RiuField> fs = RiuProtocol.FieldsOf(rxId);
            for (int i = 0; i < fs.Count; i++)
            {
                RiuField f = fs[i];
                if (f.IsBit || IsHeader(f.Name)) continue;
                analog.Add(f);
                string unit = (f.Unit == "/" || f.Unit == "无") ? "" : f.Unit;
                grid.Rows.Add(f.Name, "", unit, "RIU" + rxId);
            }
        }

        private void RefreshView()
        {
            tick++;
            int rxId = CommHub.Riu4B.RxMsgId;
            if (rxId <= 0) rxId = 100;
            // 协议版本/报文号变化（或首次进界面时通道还没打开）时按当前报文重建行
            if (rxId != lastRxId) BuildRows();

            // 参数表
            for (int i = 0; i < analog.Count && i < grid.Rows.Count; i++)
            {
                object v = VarBus.Get("RIU" + rxId + "." + analog[i].Name);
                grid.Rows[i].Cells[1].Value = Format(v);
            }

            // 链路状态
            for (int i = 0; i < CommHub.All.Length && i < linkRows.Count; i++)
            {
                ChanStatus s = CommHub.All[i].Status;
                linkRows[i][0].ForeColor = !s.Opened ? C_Bad : (s.Simulated ? C_Warn : C_Ok);
                linkRows[i][2].Text = s.StateText;
                linkRows[i][2].ForeColor = !s.Opened ? C_Bad : (s.Simulated ? C_Warn : C_Ok);
                linkRows[i][3].Text = "收 " + s.Rx + " 发 " + s.Tx + (s.Err > 0 ? " 错 " + s.Err : "");
            }

            // 置位与故障：只列值为 1 的状态/故障位
            alarms.BeginUpdate();
            alarms.Items.Clear();
            List<RiuField> fs = RiuProtocol.FieldsOf(rxId);
            int shown = 0;
            for (int i = 0; i < fs.Count; i++)
            {
                RiuField f = fs[i];
                if (!f.IsBit) continue;
                bool on;
                if (!VarBus.TryGetBool("RIU" + rxId + "." + f.Name, out on) || !on) continue;
                alarms.Items.Add("· " + f.Name);
                shown++;
                if (shown >= 60) break;
            }
            if (shown == 0) alarms.Items.Add("（无置位）");
            alarms.EndUpdate();

            if (DateTime.Now.Subtract(lastLog).TotalSeconds >= 1.0)
            {
                lastLog = DateTime.Now;
                RefreshLog();
            }

            lblMode.Text = App.RunModeText + " · 协议 " + CommHub.ProtocolVersion
                + " · " + CommHub.Riu4B.RxMsgId + "R/" + CommHub.Riu4B.TxMsgId + "T";
            lblClock.Text = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

            bool testing;
            VarBus.TryGetBool("试验状态", out testing);
            btnTest.Text = testing ? "停止试验" : "开始试验";
            btnTest.ForeColor = testing ? C_Bad : C_Primary;
            refresh++;
        }

        private static string Format(object v)
        {
            if (v == null) return "—";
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
                if (!File.Exists(logPath)) { logBox.Text = "（日志尚未生成）"; return; }
                string text = Tail(logPath, 120);
                if (text != logBox.Text)
                {
                    logBox.Text = text;
                    logBox.SelectionStart = logBox.Text.Length;
                    logBox.ScrollToCaret();
                }
            }
            catch (Exception ex) { logBox.Text = "日志读取失败：" + ex.Message; }
        }

        // 只读文件尾部，避免日志越积越大时整文件载入
        private static string Tail(string path, int maxLines)
        {
            using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                long len = fs.Length;
                int size = (int)Math.Min(len, 32768);
                fs.Seek(len - size, SeekOrigin.Begin);
                byte[] buf = new byte[size];
                fs.Read(buf, 0, size);
                string s = Encoding.Default.GetString(buf);
                if (size < len)
                {
                    int nl = s.IndexOf('\n');
                    if (nl >= 0) s = s.Substring(nl + 1);
                }
                string[] lines = s.Replace("\r\n", "\n").Split('\n');
                int start = Math.Max(0, lines.Length - maxLines);
                StringBuilder sb = new StringBuilder();
                for (int i = start; i < lines.Length; i++)
                    if (lines[i].Length > 0) sb.AppendLine(lines[i]);
                return sb.ToString();
            }
        }

        private void ToggleTest()
        {
            TestSession.Toggle();
            bool on;
            VarBus.TryGetBool("试验状态", out on);
            btnTest.Text = on ? "停止试验" : "开始试验";
        }

        private void TogglePower()
        {
            Devices.Power.Output = !Devices.Power.Output;
            Devices.Power.Apply();
            VarBus.Set("APSC电源", Devices.Power.Output);
            App.Log("APSC电源 " + (Devices.Power.Output ? "开" : "关"));
        }

        private void SendNow(bool is4C)
        {
            Riu422Channel ch = is4C ? CommHub.Riu4C : CommHub.Riu4B;
            ch.SendNow();
            App.Log(ch.Name + " 手动发送一帧（" + ch.TxLen + " 字节，报文 " + ch.TxMsgId + "）");
        }

        private void OpenFullPanel()
        {
            Form owner = FindForm();
            PanelWindow w = new PanelWindow("RIU 总线（完整操作界面）", new RiuMainPanel());
            if (owner != null) w.Show(owner); else w.Show();
        }

        // ---- 视觉helper ----
        private static void StyleButton(Button b, Color back, Color fore, float fontSize)
        {
            b.FlatStyle = FlatStyle.Flat;
            b.BackColor = back;
            b.ForeColor = fore;
            b.Font = new Font("微软雅黑", fontSize);
            b.FlatAppearance.BorderSize = 0;
            b.Cursor = Cursors.Hand;
        }

        private static Button FlatButton(string text, Color back, Color fore)
        {
            Button b = new Button();
            b.Text = text;
            b.Height = 36;
            b.TextAlign = ContentAlignment.MiddleCenter;
            StyleButton(b, back, fore, 10.5F);
            return b;
        }

        // 卡片容器：白底、1px 边框、左上标题
        private sealed class Card : Panel
        {
            private readonly string title;
            public Card(string title)
            {
                this.title = title;
                BackColor = C_Card;
                DoubleBuffered = true;
                Padding = new Padding(12, 38, 12, 10);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (Pen pen = new Pen(C_Line))
                    g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
                using (Font f = new Font("微软雅黑", 11.5F, FontStyle.Bold))
                using (SolidBrush br = new SolidBrush(C_Text))
                    g.DrawString(title, f, br, 12, 10);
            }
        }
    }
}
