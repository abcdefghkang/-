using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace ProductCtrl
{
    // ============================================================
    // 429 通信：按 J4900-2019-A / 2034 全电台试验台通讯协议显示
    // 左：选中信号的标号/范围/分辨率/码制 + 32 位数据格式
    // 右：ECU 接收 / 发送飞机数据列表（标号、值、SSM、周期）
    // ============================================================
    public class Comm429FaithfulPanel : Panel
    {
        private ArincSignal selected;
        private long lastVersion = 0;
        private bool running = true;

        private ComboBox cbProto;
        private ComboBox cbDir;
        private Button btnStop;
        private Button btnState;

        private DataGridView list;
        private DataGridView bits;

        private Label lbId, lbName, lbRange, lbUnit, lbLsb, lbPeriod, lbCode, lbSrc, lbDst, lbSsm;
        private Label status;
        private Label lbStatRx, lbStatTx, lbStatPar, lbStatSsm;
        private int rxWords, txWords, lastParErr, lastSsmErr;
        private DateTime lastStat = DateTime.Now;

        public Comm429FaithfulPanel()
        {
            this.BackColor = Ui.FpBg;
            this.Size = new Size(1900, 1000);
            Build();
        }

        private void Build()
        {
            // ---- 顶部：协议 / 方向 / 工作状态 / 停止 / 总线统计 ----
            AddText("协议", 4, 8, 34);
            cbProto = Ui.Combo(new string[] { "全部协议", "J4900-2019-A", "2034全电台" }, 40, 4, 180, 24);
            cbProto.SelectedIndexChanged += delegate { Rebuild(); };
            this.Controls.Add(cbProto);

            AddText("方向", 232, 8, 34);
            cbDir = Ui.Combo(new string[] { "接收（飞机→ECU）", "发送（ECU→飞机）", "全部方向" }, 268, 4, 170, 24);
            cbDir.SelectedIndexChanged += delegate { Rebuild(); };
            this.Controls.Add(cbDir);

            btnState = Ui.Btn("工作状态", 456, 2, 88, 28);
            btnState.Click += delegate { ShowState(); };
            this.Controls.Add(btnState);

            btnStop = Ui.Btn("停止", 550, 2, 76, 28);
            btnStop.Click += delegate
            {
                running = !running;
                btnStop.Text = running ? "停止" : "继续";
                App.Log("429 采集" + (running ? "继续" : "停止"));
            };
            this.Controls.Add(btnStop);

            // ---- 右上：总线统计 ----
            lbStatRx = StatLabel("接收 0 字/秒", 700, 160);
            lbStatTx = StatLabel("发送 0 字/秒", 870, 160);
            lbStatPar = StatLabel("奇校验错 0", 1040, 150);
            lbStatSsm = StatLabel("SSM 异常 0", 1200, 150);

            // ---- 左：选中信号 ----
            Cluster("选中信号", 4, 40, 360, 300);
            lbId = AddRow("标号", 42);
            lbName = AddRow("信号名称", 68);
            lbRange = AddRow("正常范围", 94);
            lbUnit = AddRow("单位", 120);
            lbLsb = AddRow("分辨率", 146);
            lbPeriod = AddRow("周期", 172);
            lbCode = AddRow("码制", 198);
            lbSrc = AddRow("源", 224);
            lbDst = AddRow("目标", 250);
            lbSsm = AddRow("SSM", 276);
            lbSsm.Text = "";

            Cluster("数据格式（32 位）", 4, 348, 360, 442);
            bits = new DataGridView();
            bits.Location = new Point(10, 370);
            bits.Size = new Size(348, 412);
            bits.ReadOnly = true;
            bits.AllowUserToAddRows = false;
            bits.AllowUserToResizeRows = false;
            bits.RowHeadersVisible = false;
            bits.BackgroundColor = Color.White;
            bits.Font = new Font("宋体", 8f);
            bits.ColumnHeadersDefaultCellStyle.Font = new Font("宋体", 8f);
            bits.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
            bits.Columns.Add("b", "位");
            bits.Columns.Add("t", "说明");
            bits.Columns[0].Width = 50;
            bits.Columns[1].Width = 288;
            this.Controls.Add(bits);

            // ---- 板卡参数（对应参考图左下，CHR429 单卡：4 收 8 发，奇校验） ----
            Cluster("板卡参数", 4, 812, 360, 144);
            AddRow("发送通道", 834).Text = "8";
            AddRow("接收通道", 860).Text = "4";
            AddRow("CardId", 886).Text = "0";
            AddRow("校验位", 912).Text = "奇校验";

            status = new Label();
            status.Location = new Point(4, 966);
            status.Size = new Size(1890, 24);
            status.Font = new Font("宋体", 9f);
            status.ForeColor = Color.FromArgb(20, 40, 90);
            status.TextAlign = ContentAlignment.MiddleLeft;
            status.Text = "429 协议未载入";
            this.Controls.Add(status);

            // ---- 右：信号列表 ----
            list = new DataGridView();
            list.Location = new Point(376, 40);
            list.Size = new Size(1514, 918);
            list.ReadOnly = true;
            list.AllowUserToAddRows = false;
            list.AllowUserToDeleteRows = false;
            list.MultiSelect = false;
            list.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            list.RowHeadersVisible = false;
            list.BackgroundColor = Color.White;
            list.Font = new Font("宋体", 8.5f);
            list.ColumnHeadersDefaultCellStyle.Font = new Font("宋体", 8.5f);
            list.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
            list.Columns.Add("p", "协议");
            list.Columns.Add("d", "方向");
            list.Columns.Add("l", "标号");
            list.Columns.Add("n", "信号名称");
            list.Columns.Add("v", "值");
            list.Columns.Add("u", "单位");
            list.Columns.Add("s", "SSM");
            list.Columns.Add("r", "范围");
            list.Columns.Add("t", "周期");
            int[] cw = { 130, 56, 56, 470, 120, 76, 62, 250, 70 };
            for (int i = 0; i < cw.Length; i++) list.Columns[i].Width = cw[i];
            list.Columns[8].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            list.SelectionChanged += delegate { ShowSelected(); };
            this.Controls.Add(list);

            Rebuild();
        }

        // ---------------- 界面辅助 ----------------
        private Label AddText(string text, int x, int y, int w)
        {
            Label l = Ui.Label(text, x, y, w, 20);
            l.Font = new Font("宋体", 9f);
            this.Controls.Add(l);
            return l;
        }

        private Label StatLabel(string text, int x, int w)
        {
            Label l = new Label();
            l.Location = new Point(x, 6);
            l.Size = new Size(w, 20);
            l.Font = new Font("宋体", 9f);
            l.ForeColor = Color.FromArgb(20, 40, 90);
            l.TextAlign = ContentAlignment.MiddleLeft;
            l.Text = text;
            this.Controls.Add(l);
            return l;
        }

        private Label AddRow(string caption, int y)
        {
            Label c = Ui.Label(caption, 16, y, 76, 20);
            c.Font = new Font("宋体", 9f);
            this.Controls.Add(c);
            Label v = new Label();
            v.Location = new Point(96, y);
            v.Size = new Size(256, 20);
            v.Font = new Font("宋体", 9f);
            v.BackColor = Color.FromArgb(238, 238, 238);
            v.BorderStyle = BorderStyle.FixedSingle;
            v.TextAlign = ContentAlignment.MiddleLeft;
            v.Padding = new Padding(3, 0, 0, 0);
            v.UseCompatibleTextRendering = true;
            this.Controls.Add(v);
            return v;
        }

        private void Cluster(string title, int x, int y, int w, int h)
        {
            Panel p = new Panel();
            p.Location = new Point(x, y);
            p.Size = new Size(w, h);
            p.BackColor = Ui.FpBg;
            p.Paint += delegate(object s, PaintEventArgs e)
            {
                Control ctl = (Control)s;
                using (Pen pen = new Pen(Color.FromArgb(150, 150, 150)))
                    e.Graphics.DrawRectangle(pen, 0, 0, ctl.Width - 1, ctl.Height - 1);
            };
            Label t = new Label();
            t.Text = title;
            t.Font = new Font("宋体", 9.5f);
            t.Location = new Point(8, 0);
            t.Size = new Size(w - 16, 19);
            t.BackColor = Ui.FpBg;
            t.UseCompatibleTextRendering = true;
            p.Controls.Add(t);
            this.Controls.Add(p);
        }

        // ---------------- 列表 ----------------
        private string ProtoFilter()
        {
            return cbProto == null || cbProto.SelectedIndex <= 0 ? "" : cbProto.SelectedItem.ToString();
        }

        private string DirFilter()
        {
            if (cbDir == null) return "RX";
            if (cbDir.SelectedIndex == 0) return "RX";
            if (cbDir.SelectedIndex == 1) return "TX";
            return "";
        }

        private void Rebuild()
        {
            if (list == null) return;
            string proto = ProtoFilter();
            string dir = DirFilter();
            list.Rows.Clear();
            int n = 0;
            foreach (ArincSignal s in ProtocolRepo.Signals)
            {
                if (proto.Length > 0 && s.Protocol != proto) continue;
                if (dir.Length > 0 && s.Direction != dir) continue;
                int i = list.Rows.Add(s.Protocol, s.Direction == "RX" ? "接收" : "发送",
                    s.LabelOct, s.Name, Fmt(s.Value), Unit(s.Unit), s.SsmText, s.Range, s.Period);
                list.Rows[i].Tag = s;
                n++;
            }
            status.Text = "429 协议：" + (proto.Length == 0 ? "全部" : proto) +
                " / " + (dir == "RX" ? "接收（飞机→ECU）" : dir == "TX" ? "发送（ECU→飞机）" : "全部方向") +
                "　共 " + n + " 条（协议库 " + ProtocolRepo.Signals.Count + " 条，RX " +
                ProtocolRepo.CountRx + " / TX " + ProtocolRepo.CountTx + "）";
            if (list.Rows.Count > 0) list.Rows[0].Selected = true;
            ShowSelected();
        }

        private static string Unit(string u)
        {
            if (string.IsNullOrEmpty(u) || u == "/") return "";
            return u;
        }

        private void ShowSelected()
        {
            selected = null;
            if (list != null && list.SelectedRows.Count > 0)
                selected = list.SelectedRows[0].Tag as ArincSignal;
            ArincSignal s = selected;
            if (s == null)
            {
                lbId.Text = ""; lbName.Text = ""; lbRange.Text = ""; lbUnit.Text = "";
                lbLsb.Text = ""; lbPeriod.Text = ""; lbCode.Text = ""; lbSrc.Text = "";
                lbDst.Text = ""; lbSsm.Text = "";
                bits.Rows.Clear();
                return;
            }
            lbId.Text = s.Protocol + "  " + s.LabelOct + "（0c" + s.LabelOct + "）";
            lbName.Text = s.Name;
            lbRange.Text = s.Range;
            lbUnit.Text = Unit(s.Unit);
            lbLsb.Text = s.Lsb == 0 ? "" : s.Lsb.ToString("G6");
            lbPeriod.Text = s.Period;
            lbCode.Text = s.Code + (s.SigType.Length > 0 ? " / " + s.SigType : "");
            lbSrc.Text = s.Source;
            lbDst.Text = s.Target;
            lbSsm.Text = s.SsmText + "（" + s.SSM + "）";

            bits.Rows.Clear();
            for (int b = 1; b <= 32; b++)
            {
                string t = s.Bits[b];
                if (t == null) t = "";
                if (b == 32 && t.Length == 0) t = "奇校验位";
                bits.Rows.Add(b.ToString(), t);
            }
        }

        private void ShowState()
        {
            MessageBox.Show(
                "ARINC429 总线：" + (App.SimulateMode ? "数据模拟" : "CHR429 实时") +
                "\n协议版本：J4900-2019-A / 2034 全电台试验台" +
                "\n信号条数：" + ProtocolRepo.Signals.Count + "（RX " + ProtocolRepo.CountRx +
                " / TX " + ProtocolRepo.CountTx + "）" +
                "\n当前筛选：" + (ProtoFilter().Length == 0 ? "全部协议" : ProtoFilter()) +
                " / " + (DirFilter() == "RX" ? "接收" : DirFilter() == "TX" ? "发送" : "全部方向") +
                "\n发送速率：12.5 kbps　字长：32 位（含奇校验）" +
                "\n采集状态：" + (running ? "运行" : "停止"),
                "429 工作状态");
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
            if (!running) return;
            if (VarBus.TotalVersion == lastVersion) return;
            lastVersion = VarBus.TotalVersion;

            foreach (DataGridViewRow row in list.Rows)
            {
                ArincSignal s = row.Tag as ArincSignal;
                if (s == null) continue;
                string v = Fmt(s.Value);
                if (row.Cells[4].Value as string != v) row.Cells[4].Value = v;
                string ss = s.SsmText;
                if (row.Cells[6].Value as string != ss) row.Cells[6].Value = ss;
                // SSM 非「正常」的行标红，便于一眼看出异常字
                Color want = s.SSM == 3 ? Color.Black : Color.Red;
                if (row.DefaultCellStyle.ForeColor != want) row.DefaultCellStyle.ForeColor = want;
            }
            if (selected != null) lbSsm.Text = selected.SsmText + "（" + selected.SSM + "）";
            UpdateBusStat();
        }

        // 总线统计：按 1 秒窗口统计收发字速率，并统计奇校验错误与 SSM 异常
        private void UpdateBusStat()
        {
            int rx = 0, tx = 0, parErr = 0, ssmErr = 0;
            foreach (ArincSignal s in ProtocolRepo.Signals)
            {
                if (s.Direction == "RX")
                {
                    rx++;
                    if (!s.ParityOk) parErr++;
                    if (s.SSM != 3) ssmErr++;
                }
                else tx++;
            }
            rxWords += rx;
            txWords += tx;
            lastParErr = parErr;
            lastSsmErr = ssmErr;

            DateTime now = DateTime.Now;
            double el = (now - lastStat).TotalSeconds;
            if (el < 1.0) return;
            lbStatRx.Text = "接收 " + (int)(rxWords / el) + " 字/秒";
            lbStatTx.Text = "发送 " + (int)(txWords / el) + " 字/秒";
            lbStatPar.Text = "奇校验错 " + lastParErr;
            lbStatSsm.Text = "SSM异常 " + lastSsmErr;
            rxWords = 0; txWords = 0; lastStat = now;
        }
    }
}
