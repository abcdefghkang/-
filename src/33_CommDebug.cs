using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

namespace ProductCtrl
{
    // ============================================================
    // 通讯调试界面：调整上下位机通讯地址、端口、429 通道与各路串口参数
    //   · 每个输入框右侧列出「默认值」，默认值取自 TestData.mdb 与 System Config.ini
    //   · 「应用并重开通道」把改动写入 应用程序\通讯调试.ini 并立即按新参数重开
    //   · 「恢复默认」删除该 ini，回到默认配置
    // ============================================================
    public sealed class CommDebugForm : Form
    {
        private readonly Dictionary<string, TextBox> boxes = new Dictionary<string, TextBox>();
        private readonly Dictionary<string, string> defs;
        private readonly Label lblState = new Label();
        private readonly Label lblPath = new Label();
        private TableLayoutPanel root;

        // 纯数字项：应用前做一次整数校验，避免把 "COMx" 写进波特率
        private static readonly string[] NumericKeys = new string[] {
            "riub.baud","riub.databits","riub.parity","riub.stop",
            "riuc.baud","riuc.databits","riuc.parity","riuc.stop",
            "riu.rxmsgid","riu.rxlen","riu.txmsgid","riu.txlen","riu.period",
            "pxi.port","a429.rxch","a429.txch","a429.period",
            "power.baud","shield.slave","shield.regbase","shield.regcount"
        };

        public CommDebugForm()
        {
            Text = "通讯调试 · 上下位机 / 429 / 串口参数";
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(900, 860);
            MinimumSize = new Size(820, 760);
            BackColor = Ui.Face;
            Font = Ui.F;

            defs = CommHub.DefaultValues();
            Dictionary<string, string> cur = CommHub.CurrentValues();

            root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.ColumnCount = 2;
            root.RowCount = 3;
            root.Padding = new Padding(10, 8, 10, 8);
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 33F));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 31F));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 36F));

            root.Controls.Add(Group("RIU4B（产品 422 · B 通道）", cur, new string[] {
                "串口号|riub.com", "波特率|riub.baud", "数据位|riub.databits",
                "校验位(0无1奇2偶)|riub.parity", "停止位(1或2)|riub.stop" }), 0, 0);
            root.Controls.Add(Group("RIU4C（产品 422 · C 通道）", cur, new string[] {
                "串口号|riuc.com", "波特率|riuc.baud", "数据位|riuc.databits",
                "校验位(0无1奇2偶)|riuc.parity", "停止位(1或2)|riuc.stop" }), 1, 0);
            root.Controls.Add(Group("RIU 报文（上下行帧，两路共用）", cur, new string[] {
                "接收 MsgID|riu.rxmsgid", "接收帧长(字节)|riu.rxlen",
                "发送 MsgID|riu.txmsgid", "发送帧长(字节)|riu.txlen",
                "发送周期(ms)|riu.period" }), 0, 1);
            root.Controls.Add(Group("下位机 TCP / ARINC429", cur, new string[] {
                "下位机 IP|pxi.ip", "下位机端口|pxi.port",
                "429 接收通道|a429.rxch", "429 发送通道|a429.txch",
                "429 发送周期(轮询次数)|a429.period" }), 1, 1);
            root.Controls.Add(Group("程控电源 / 光盾（Modbus）", cur, new string[] {
                "电源串口|power.com", "电源波特率|power.baud",
                "光盾串口|shield.com", "光盾从站地址|shield.slave",
                "光盾寄存器基址|shield.regbase", "光盾寄存器数量|shield.regcount" }), 0, 2);
            root.SetColumnSpan(root.GetControlFromPosition(0, 2), 2);

            lblPath.Text = "配置文件：" + CommHub.OverridePath();
            lblPath.ForeColor = Ui.Sub;
            lblPath.Dock = DockStyle.Fill;
            lblPath.TextAlign = ContentAlignment.MiddleLeft;

            lblState.Text = "默认值：TestData.mdb + System Config.ini　　校验位 0无/1奇/2偶/3标志/4空格　　停止位 1或2";
            lblState.ForeColor = Ui.Sub;
            lblState.Dock = DockStyle.Fill;
            lblState.TextAlign = ContentAlignment.MiddleLeft;

            FlowLayoutPanel btns = new FlowLayoutPanel();
            btns.Dock = DockStyle.Fill;
            btns.FlowDirection = FlowDirection.RightToLeft;
            Button bClose = new Button(); bClose.Text = "关闭"; bClose.Width = 100; bClose.Height = 34;
            bClose.Font = Ui.F;
            bClose.Click += delegate { Close(); };
            Button bReset = new Button(); bReset.Text = "恢复默认"; bReset.Width = 116; bReset.Height = 34;
            bReset.Font = Ui.F;
            bReset.Click += delegate { ResetAll(); };
            Button bApply = new Button(); bApply.Text = "应用并重开通道"; bApply.Width = 156; bApply.Height = 34;
            bApply.Font = Ui.FB;
            bApply.Click += delegate { ApplyAll(); };
            Button[] all = { bClose, bReset, bApply };
            for (int i = 0; i < all.Length; i++)
            {
                all[i].FlatStyle = FlatStyle.Flat;
                all[i].FlatAppearance.BorderColor = Ui.Sh;
                all[i].BackColor = Color.FromArgb(233, 233, 233);
                all[i].ForeColor = Ui.Text;
                all[i].UseVisualStyleBackColor = false;
            }
            btns.Controls.Add(bClose);
            btns.Controls.Add(bReset);
            btns.Controls.Add(bApply);

            TableLayoutPanel bottom = new TableLayoutPanel();
            bottom.Dock = DockStyle.Bottom;
            bottom.Height = 96;
            bottom.ColumnCount = 1;
            bottom.RowCount = 3;
            bottom.RowStyles.Add(new RowStyle(SizeType.Absolute, 26F));
            bottom.RowStyles.Add(new RowStyle(SizeType.Absolute, 26F));
            bottom.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
            bottom.Controls.Add(lblState, 0, 0);
            bottom.Controls.Add(lblPath, 0, 1);
            bottom.Controls.Add(btns, 0, 2);

            Controls.Add(root);
            Controls.Add(bottom);
        }

        private GroupBox Group(string title, Dictionary<string, string> cur, string[] items)
        {
            GroupBox g = new GroupBox();
            g.Text = title;
            g.Dock = DockStyle.Fill;
            g.Margin = new Padding(4);
            g.Padding = new Padding(8, 4, 8, 6);
            g.BackColor = Ui.Face;
            g.ForeColor = Ui.Nav;
            g.Font = Ui.F;

            // 每行一个定宽 Panel（名称 / 输入框 / 默认值），逐行流式排列，宽度不随窗口抖动
            FlowLayoutPanel f = new FlowLayoutPanel();
            f.Dock = DockStyle.Fill;
            f.FlowDirection = FlowDirection.TopDown;
            f.WrapContents = false;
            f.AutoScroll = false;
            f.Padding = new Padding(0);

            for (int i = 0; i < items.Length; i++)
            {
                string[] kv = items[i].Split('|');
                string label = kv[0];
                string key = kv[1];

                Panel row = new Panel();
                row.Width = 398;
                row.Height = 30;
                row.Margin = new Padding(0, 1, 0, 1);

                Label l = new Label();
                l.Text = label;
                l.SetBounds(0, 5, 158, 22);
                l.TextAlign = ContentAlignment.MiddleLeft;
                l.ForeColor = Ui.Text;

                TextBox tb = new TextBox();
                tb.SetBounds(160, 4, 100, 24);
                tb.Font = Ui.FS;
                tb.BorderStyle = BorderStyle.Fixed3D;
                tb.BackColor = Color.White;
                tb.ForeColor = Ui.Text;
                string v;
                tb.Text = cur.TryGetValue(key, out v) ? v : "";
                boxes[key] = tb;

                string dv;
                Label d = new Label();
                d.Text = "默认 " + (defs.TryGetValue(key, out dv) ? dv : "-");
                d.ForeColor = Ui.Sub;
                d.SetBounds(264, 5, 134, 22);
                d.TextAlign = ContentAlignment.MiddleLeft;

                row.Controls.Add(l);
                row.Controls.Add(tb);
                row.Controls.Add(d);
                f.Controls.Add(row);
            }
            g.Controls.Add(f);
            return g;
        }

        private void Fill(Dictionary<string, string> values)
        {
            foreach (KeyValuePair<string, TextBox> kv in boxes)
            {
                string v;
                if (values.TryGetValue(kv.Key, out v)) kv.Value.Text = v;
            }
        }

        private void ApplyAll()
        {
            Dictionary<string, string> v = new Dictionary<string, string>();
            foreach (KeyValuePair<string, TextBox> kv in boxes)
                v[kv.Key] = kv.Value.Text.Trim();

            // 数字项校验
            for (int i = 0; i < NumericKeys.Length; i++)
            {
                string k = NumericKeys[i];
                string s;
                if (!v.TryGetValue(k, out s) || s.Length == 0) continue;
                int n;
                if (!int.TryParse(s, out n))
                {
                    MessageBox.Show(this, "「" + k + "」必须是整数，当前填的是：" + s,
                        "通讯调试", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                if (n < 0) { MessageBox.Show(this, "「" + k + "」不能为负", "通讯调试"); return; }
            }
            // 逻辑约束：帧长/报文号必须为正
            if (ToInt(v["riu.rxlen"]) <= 2 || ToInt(v["riu.txlen"]) <= 2)
            {
                MessageBox.Show(this, "收发帧长必须大于 2 字节（要留给校验和）", "通讯调试", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (ToInt(v["riu.period"]) <= 0) v["riu.period"] = "50";

            string msg = CommHub.SaveOverrides(v, true);
            lblState.Text = msg;
            Fill(CommHub.CurrentValues());
            MessageBox.Show(this, msg + "\r\n\r\n当前生效：RIU 报文 " + CommHub.Riu4B.RxMsgId + "R/"
                + CommHub.Riu4B.TxMsgId + "T，帧长 " + CommHub.Riu4B.RxLen + "/" + CommHub.Riu4B.TxLen
                + "；下位机 " + PxiLink.Host + ":" + PxiLink.Port,
                "通讯调试", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void ResetAll()
        {
            if (MessageBox.Show(this, "确定删除覆盖配置、恢复到默认值？\r\n（默认值来自数据库与 System Config.ini，通道会按默认参数重开）",
                    "恢复默认配置", MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK) return;
            string msg = CommHub.ResetOverrides(true);
            Fill(CommHub.DefaultValues());
            lblState.Text = msg;
            MessageBox.Show(this, msg, "通讯调试", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private static int ToInt(string s)
        {
            int n;
            return int.TryParse(s, out n) ? n : 0;
        }
    }
}
