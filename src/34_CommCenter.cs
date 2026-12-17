using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

namespace ProductCtrl
{
    // ============================================================
    // 统一通讯界面：两个选项卡（上下位机通讯 / 429通讯）
    //   每页三段：上=配置（COM口/IP/端口/通道）、中=报文/信号实时解析表、下=运行日志
    //   数据源复用 CommHub / RiuProtocol / ProtocolRepo / App.InitLog，不重复造轮子。
    // ============================================================
    public sealed class CommCenterForm : Form
    {
        private TabControl tabs;
        private DataGridView riuGrid, a429Grid;
        private TextBox riuLog, a429Log;
        private Label riuCfg, a429Cfg;
        private System.Windows.Forms.Timer timer;
        private long lastLogLen = -1;

        public CommCenterForm()
        {
            Text = "通讯界面 · 上下位机 / ARINC429";
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(1120, 780);
            MinimumSize = new Size(900, 620);
            BackColor = Ui.Face;
            Font = Ui.F;

            tabs = new TabControl();
            tabs.Dock = DockStyle.Fill;
            tabs.Font = Ui.F;
            tabs.Controls.Add(BuildPage("上下位机通讯", out riuCfg, out riuGrid, out riuLog, true));
            tabs.Controls.Add(BuildPage("429通讯", out a429Cfg, out a429Grid, out a429Log, false));
            Controls.Add(tabs);

            timer = new System.Windows.Forms.Timer();
            timer.Interval = 300;
            timer.Tick += delegate { RefreshAll(); };
            Load += delegate { RefreshAll(); timer.Start(); };
            FormClosed += delegate { timer.Stop(); timer.Dispose(); };
        }

        // 每页：上=配置标签，中=解析表，下=日志框
        private TabPage BuildPage(string title, out Label cfg, out DataGridView grid, out TextBox log, bool riu)
        {
            TabPage page = new TabPage(title);
            page.BackColor = Ui.Face;
            page.Padding = new Padding(8);

            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.RowCount = 3;
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 96F));   // 配置区
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 62F));    // 解析区
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 38F));    // 日志区
            page.Controls.Add(root);

            // ---- 上：配置 ----
            GroupBox cfgBox = new GroupBox();
            cfgBox.Text = "通讯配置（当前生效）";
            cfgBox.Dock = DockStyle.Fill;
            cfgBox.Font = Ui.F;
            cfgBox.ForeColor = Ui.Nav;
            cfgBox.BackColor = Ui.Face;
            cfgBox.Padding = new Padding(10, 6, 10, 6);
            cfg = new Label();
            cfg.Dock = DockStyle.Fill;
            cfg.Font = Ui.FS;
            cfg.ForeColor = Ui.Text;
            cfg.UseCompatibleTextRendering = false;
            cfgBox.Controls.Add(cfg);
            root.Controls.Add(cfgBox, 0, 0);

            // ---- 中：解析表 ----
            GroupBox parseBox = new GroupBox();
            parseBox.Text = "实时解析";
            parseBox.Dock = DockStyle.Fill;
            parseBox.Font = Ui.F;
            parseBox.ForeColor = Ui.Nav;
            parseBox.BackColor = Ui.Face;
            parseBox.Padding = new Padding(8, 6, 8, 6);
            grid = MakeGrid(riu);
            parseBox.Controls.Add(grid);
            root.Controls.Add(parseBox, 0, 1);

            // ---- 下：日志 ----
            GroupBox logBox = new GroupBox();
            logBox.Text = "运行日志";
            logBox.Dock = DockStyle.Fill;
            logBox.Font = Ui.F;
            logBox.ForeColor = Ui.Nav;
            logBox.BackColor = Ui.Face;
            logBox.Padding = new Padding(8, 6, 8, 6);
            log = new TextBox();
            log.Dock = DockStyle.Fill;
            log.Multiline = true;
            log.ReadOnly = true;
            log.ScrollBars = ScrollBars.Vertical;
            log.Font = new Font("Consolas", 10f);
            log.BackColor = Color.White;
            log.ForeColor = Ui.Text;
            logBox.Controls.Add(log);
            root.Controls.Add(logBox, 0, 2);

            return page;
        }

        private DataGridView MakeGrid(bool riu)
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
            if (riu)
            {
                g.Columns.Add("msgid", "报文");
                g.Columns.Add("name", "信号名称");
                g.Columns.Add("value", "值");
                g.Columns.Add("unit", "单位");
                g.Columns.Add("src", "来源");
                g.Columns[0].FillWeight = 10;
                g.Columns[1].FillWeight = 40;
                g.Columns[2].FillWeight = 20;
                g.Columns[3].FillWeight = 10;
                g.Columns[4].FillWeight = 20;
            }
            else
            {
                g.Columns.Add("dir", "方向");
                g.Columns.Add("label", "标号");
                g.Columns.Add("name", "信号名称");
                g.Columns.Add("value", "值");
                g.Columns.Add("unit", "单位");
                g.Columns.Add("ssm", "SSM");
                g.Columns[0].FillWeight = 10;
                g.Columns[1].FillWeight = 12;
                g.Columns[2].FillWeight = 38;
                g.Columns[3].FillWeight = 16;
                g.Columns[4].FillWeight = 12;
                g.Columns[5].FillWeight = 12;
            }
            return g;
        }

        private void RefreshAll()
        {
            try
            {
                RefreshConfig();
                if (tabs.SelectedIndex == 0) RefreshRiu();
                else Refresh429();
                RefreshLog();
            }
            catch { }
        }

        private void RefreshConfig()
        {
            Dictionary<string, string> c = CommHub.CurrentValues();

            riuCfg.Text =
                "RIU4B：" + Cfg(c, "riub.com") + "  " + Cfg(c, "riub.baud") + " " + databits(Cfg(c, "riub.databits")) +
                "  " + parity(Cfg(c, "riub.parity")) + "校验  停止" + Cfg(c, "riub.stop") +
                "    RIU4C：" + Cfg(c, "riuc.com") + "  " + Cfg(c, "riuc.baud") + " " + databits(Cfg(c, "riuc.databits")) +
                "  " + parity(Cfg(c, "riuc.parity")) + "校验" + Environment.NewLine +
                "下位机 TCP：" + Cfg(c, "pxi.ip") + ":" + Cfg(c, "pxi.port") +
                "    电源：" + Cfg(c, "power.com") + " " + Cfg(c, "power.baud") +
                "    光盾：" + Cfg(c, "shield.com") + " 从站" + Cfg(c, "shield.slave") +
                "    RIU 报文：" + Cfg(c, "riu.rxmsgid") + "R/" + Cfg(c, "riu.txmsgid") + "T 帧长" + Cfg(c, "riu.rxlen") + "/" + Cfg(c, "riu.txlen");
            a429Cfg.Text =
                "板卡：AEC429_PCI_88S3（AEC429/CHR429）    接收通道 ch" + Cfg(c, "a429.rxch") +
                "    发送通道 ch" + Cfg(c, "a429.txch") + "    发送周期 " + Cfg(c, "a429.period") + " 轮询" + Environment.NewLine +
                "信号库：RX " + ProtocolRepo.CountRx + " / TX " + ProtocolRepo.CountTx +
                " 路    协议版本 " + CommHub.ProtocolVersion + "    状态：" +
                (CommHub.Arinc429.Status.Opened ? (CommHub.Arinc429.Status.Simulated ? "模拟（无卡）" : "在线") : "未开");
        }

        private static string Cfg(Dictionary<string, string> c, string key)
        {
            string v;
            return c.TryGetValue(key, out v) ? v : "-";
        }

        private static string databits(string s) { return s + "位"; }
        private static string parity(string s)
        {
            switch (s) { case "0": return "无"; case "1": return "奇"; case "2": return "偶"; case "3": return "标志"; case "4": return "空格"; default: return s; }
        }

        private int lastRiuMsgId = -1;

        private void RefreshRiu()
        {
            // 只显示当前接收报文的字段（通常几十条），避免上千行反复重建拖慢界面/截图
            int msgId = CommHub.Riu4B.RxMsgId;
            if (msgId <= 0)
            {
                // 通讯层尚未 OpenAll（如 --dialog 核对）：回退到配置里的接收报文号
                int mid;
                int.TryParse(Cfg(CommHub.CurrentValues(), "riu.rxmsgid"), out mid);
                msgId = mid;
            }
            if (msgId <= 0) { riuGrid.Rows.Clear(); return; }
            string prefix = "RIU" + msgId + ".";
            if (msgId != lastRiuMsgId)
            {
                lastRiuMsgId = msgId;
                riuGrid.Rows.Clear();
                List<RiuField> fs = RiuProtocol.FieldsOf(msgId);
                for (int i = 0; i < fs.Count; i++)
                {
                    RiuField f = fs[i];
                    if (IsHeader(f.Name)) continue;
                    riuGrid.Rows.Add(new string[] { "RIU" + msgId, f.Name, "0",
                        f.Unit == null ? "" : f.Unit, "RIU" + msgId });
                }
            }
            // 字段结构不变时只更新值列
            for (int r = 0; r < riuGrid.Rows.Count; r++)
            {
                string name = Convert.ToString(riuGrid.Rows[r].Cells[1].Value);
                object raw = VarBus.Get(prefix + name);
                riuGrid.Rows[r].Cells[2].Value = raw == null ? "0" : FormatVal(raw);
            }
        }

        private void Refresh429()
        {
            a429Grid.SuspendLayout();
            a429Grid.Rows.Clear();
            List<ArincSignal> sigs = ProtocolRepo.Signals;
            for (int i = 0; i < sigs.Count; i++)
            {
                ArincSignal s = sigs[i];
                a429Grid.Rows.Add(new string[] {
                    s.Direction, s.LabelOct, s.Name, s.Value.ToString("0.###"),
                    s.Unit == null ? "" : s.Unit, s.SSM.ToString()
                });
            }
            a429Grid.ResumeLayout();
        }

        private void RefreshLog()
        {
            string all = App.InitLog == null ? "" : App.InitLog;
            if (all.Length == lastLogLen) return;
            lastLogLen = all.Length;
            string text = Tail(all, 2000);
            riuLog.Text = text;
            a429Log.Text = text;
            riuLog.SelectionStart = riuLog.Text.Length; riuLog.ScrollToCaret();
            a429Log.SelectionStart = a429Log.Text.Length; a429Log.ScrollToCaret();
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
            return name == "包头" || name == "包头1" || name == "包头2" || name == "包头字1" || name == "包头字2" ||
                   name == "帧长度字" || name == "包长度字" || name == "帧计数字" || name == "包计数字" ||
                   name == "帧计数反馈字" || name == "包计数反馈字" || name == "校验和1" || name == "校验和2";
        }
    }
}
