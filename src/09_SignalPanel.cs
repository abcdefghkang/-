using System;
using System.Drawing;
using System.Windows.Forms;

namespace ProductCtrl
{
    // ============================================================
    // 协议信号面板：把通讯协议里的信号（含新增信号）全部显示在界面
    // 对应 LabVIEW 前面板的信号显示控件
    // 数据源：ProtocolRepo.Signals（从 429_signals.csv 载入）
    // 刷新：Timer + 版本号变化检测，无队列
    // ============================================================
    public sealed class SignalPanel : UserControl
    {
        private DataGridView grid;
        private ComboBox cbProtocol;
        private ComboBox cbDirection;
        private Label lblInfo;
        private long lastVersion = 0;
        private System.Windows.Forms.Timer timer;

        public SignalPanel()
        {
            // 顶部工具条
            Panel bar = new Panel();
            bar.Dock = DockStyle.Top;
            bar.Height = 36;

            Label l1 = new Label(); l1.Text = "协议:"; l1.Location = new Point(8, 10); l1.Size = new Size(42, 22);
            cbProtocol = new ComboBox(); cbProtocol.Location = new Point(50, 7); cbProtocol.Size = new Size(150, 24);
            cbProtocol.DropDownStyle = ComboBoxStyle.DropDownList;
            cbProtocol.Items.Add("全部协议");
            cbProtocol.Items.Add("J4900-2019-A");
            cbProtocol.Items.Add("2034全电台");
            cbProtocol.SelectedIndex = 0;
            cbProtocol.SelectedIndexChanged += new EventHandler(Cb_Changed);

            Label l2 = new Label(); l2.Text = "方向:"; l2.Location = new Point(215, 10); l2.Size = new Size(42, 22);
            cbDirection = new ComboBox(); cbDirection.Location = new Point(257, 7); cbDirection.Size = new Size(140, 24);
            cbDirection.DropDownStyle = ComboBoxStyle.DropDownList;
            cbDirection.Items.Add("全部");
            cbDirection.Items.Add("RX 接收飞机");
            cbDirection.Items.Add("TX 发送飞机");
            cbDirection.SelectedIndex = 0;
            cbDirection.SelectedIndexChanged += new EventHandler(Cb_Changed);

            lblInfo = new Label(); lblInfo.Location = new Point(410, 10); lblInfo.Size = new Size(600, 22);
            lblInfo.ForeColor = Color.FromArgb(60, 60, 60);
            lblInfo.Text = "";

            bar.Controls.Add(l1); bar.Controls.Add(cbProtocol);
            bar.Controls.Add(l2); bar.Controls.Add(cbDirection);
            bar.Controls.Add(lblInfo);

            // 表格
            grid = new DataGridView();
            grid.Dock = DockStyle.Fill;
            grid.ReadOnly = true;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.RowHeadersVisible = false;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.BackgroundColor = Color.White;
            grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(230, 235, 245);
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Microsoft YaHei", 9, FontStyle.Bold);
            grid.Font = new Font("Microsoft YaHei", 9);
            grid.RowTemplate.Height = 24;

            grid.Columns.Add("colProto", "协议来源");
            grid.Columns.Add("colDir", "方向");
            grid.Columns.Add("colLabel", "标号(OCT)");
            grid.Columns.Add("colName", "信号名称");
            grid.Columns.Add("colRange", "正常范围");
            grid.Columns.Add("colUnit", "单位");
            grid.Columns.Add("colRes", "分辨率");
            grid.Columns.Add("colValue", "当前值");
            grid.Columns.Add("colStatus", "状态");
            grid.Columns.Add("colRaw", "原始字");
            grid.Columns.Add("colTime", "更新时间");

            grid.Columns["colProto"].FillWeight = 115;
            grid.Columns["colDir"].FillWeight = 40;
            grid.Columns["colLabel"].FillWeight = 50;
            grid.Columns["colName"].FillWeight = 190;
            grid.Columns["colRange"].FillWeight = 130;
            grid.Columns["colUnit"].FillWeight = 40;
            grid.Columns["colRes"].FillWeight = 75;
            grid.Columns["colValue"].FillWeight = 75;
            grid.Columns["colStatus"].FillWeight = 70;
            grid.Columns["colRaw"].FillWeight = 90;
            grid.Columns["colTime"].FillWeight = 85;

            this.Controls.Add(grid);
            this.Controls.Add(bar);

            RebuildRows();
            RefreshValues(true);

            timer = new System.Windows.Forms.Timer();
            timer.Interval = 400;
            timer.Tick += new EventHandler(Timer_Tick);
            timer.Start();
        }

        private void Cb_Changed(object sender, EventArgs e)
        {
            RebuildRows();
            RefreshValues(true);
        }

        private bool MatchFilter(ArincSignal s)
        {
            string p = cbProtocol.SelectedItem == null ? "全部协议" : cbProtocol.SelectedItem.ToString();
            string d = cbDirection.SelectedItem == null ? "全部" : cbDirection.SelectedItem.ToString();
            if (p != "全部协议" && s.Protocol != p) return false;
            if (d.StartsWith("RX") && s.Direction != "RX") return false;
            if (d.StartsWith("TX") && s.Direction != "TX") return false;
            return true;
        }

        private void RebuildRows()
        {
            grid.Rows.Clear();
            int shown = 0;
            foreach (ArincSignal s in ProtocolRepo.Signals)
            {
                if (!MatchFilter(s)) continue;
                string protoShort = s.Protocol.StartsWith("J4900") ? "J4900-2019-A" : "2034全电台";
                int r = grid.Rows.Add(
                    protoShort, s.Direction, s.LabelOct, s.Name, s.Range, s.Unit,
                    s.Lsb > 0 ? s.Lsb.ToString() : "", "", "", "", "");
                grid.Rows[r].Tag = s;
                // TX 新增信号用浅色标记，便于辨识
                if (s.Direction == "TX")
                    grid.Rows[r].DefaultCellStyle.BackColor = Color.FromArgb(250, 248, 235);
                shown++;
            }
            lblInfo.Text = "显示 " + shown + " / " + ProtocolRepo.Signals.Count + " 个信号" +
                           "（RX " + ProtocolRepo.CountRx + " · TX " + ProtocolRepo.CountTx + "）" +
                           "　│ 黄色行=ECU发送信号";
        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            RefreshValues(false);
        }

        // 靠 VarBus 版本号变化检测刷新值，无队列
        private void RefreshValues(bool force)
        {
            long all = 0;
            foreach (ArincSignal s in ProtocolRepo.Signals) all += s.Version;
            if (!force && all == lastVersion) return;
            lastVersion = all;

            for (int i = 0; i < grid.Rows.Count; i++)
            {
                DataGridViewRow row = grid.Rows[i];
                ArincSignal s = row.Tag as ArincSignal;
                if (s == null) continue;
                row.Cells["colValue"].Value = s.Direction == "RX"
                    ? s.Value.ToString("0.####") : "";
                row.Cells["colStatus"].Value = s.Direction == "RX"
                    ? (s.ParityOk ? s.SsmText : "校验错") : "";
                row.Cells["colRaw"].Value = s.RawWord == 0 ? "" : Arinc429.ToHex(s.RawWord);
                row.Cells["colTime"].Value = s.UpdateTime == DateTime.MinValue ? "" : s.UpdateTime.ToString("HH:mm:ss");
                if (s.Direction == "RX")
                {
                    row.Cells["colStatus"].Style.BackColor =
                        s.SSM == 3 ? Color.FromArgb(220, 245, 220) :
                        s.SSM == 0 ? Color.FromArgb(250, 210, 210) : Color.FromArgb(255, 245, 200);
                }
            }
        }
    }
}
