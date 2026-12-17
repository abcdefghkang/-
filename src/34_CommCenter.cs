using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace ProductCtrl
{
    // ============================================================
    // 统一通讯界面：六路链路各一个选项卡
    //   RIU4B / RIU4C / ARINC429 / 下位机TCP / 电源 / 光盾
    //   每页：上=配置、中=报文/信号解析表、下=运行日志
    //   429 页直接嵌入现有 Comm429FaithfulPanel（不重写）。
    // ============================================================
    public sealed class CommCenterForm : Form
    {
        private TabControl tabs;
        private System.Windows.Forms.Timer timer;
        private long lastLogLen = -1;

        // 5 路自定义页（429 用现成面板）
        private Label[] cfgs = new Label[5];
        private DataGridView[] grids = new DataGridView[5];
        private TextBox[] logs = new TextBox[5];
        private int[] lastRowCount = new int[5];

        private const int P_RIU4B = 0, P_RIU4C = 1, P_429 = 2, P_TCP = 3, P_POWER = 4, P_SHIELD = 5;

        public CommCenterForm()
        {
            Text = "通讯界面 · RIU4B / RIU4C / 429 / 下位机 / 电源 / 光盾";
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(1280, 860);
            MinimumSize = new Size(1000, 680);
            BackColor = Ui.Face;
            Font = Ui.F;

            tabs = new TabControl();
            tabs.Dock = DockStyle.Fill;
            tabs.Font = Ui.F;

            tabs.Controls.Add(BuildPage("RIU4B（产品422·B）", P_RIU4B));
            tabs.Controls.Add(BuildPage("RIU4C（产品422·C）", P_RIU4C));
            tabs.Controls.Add(Build429Page());
            tabs.Controls.Add(BuildPage("下位机TCP（PXI采集）", P_TCP));
            tabs.Controls.Add(BuildPage("程控电源（TDK）", P_POWER));
            tabs.Controls.Add(BuildPage("光盾（Modbus）", P_SHIELD));
            Controls.Add(tabs);

            timer = new System.Windows.Forms.Timer();
            timer.Interval = 300;
            timer.Tick += delegate { RefreshAll(); };
            Load += delegate { RefreshAll(); timer.Start(); };
            FormClosed += delegate { timer.Stop(); timer.Dispose(); };
        }

        // ---- 429：直接嵌入现有面板，它自带 配置/解析/日志 ----
        private TabPage Build429Page()
        {
            TabPage page = new TabPage("ARINC429（飞机侧）");
            page.BackColor = Ui.Face;
            page.Padding = new Padding(2);
            Comm429FaithfulPanel p = new Comm429FaithfulPanel();
            p.Dock = DockStyle.Fill;
            page.Controls.Add(p);
            return page;
        }

        // ---- 其余 5 路：上配置 / 中解析 / 下日志 ----
        private TabPage BuildPage(string title, int idx)
        {
            TabPage page = new TabPage(title);
            page.BackColor = Ui.Face;
            page.Padding = new Padding(8);

            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.RowCount = 3;
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 132F));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 60F));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 40F));
            page.Controls.Add(root);

            // 映射：RIU4B->0, RIU4C->1, TCP->2, POWER->3, SHIELD->4
            int slot = SlotOf(idx);

            GroupBox cfgBox = new GroupBox();
            cfgBox.Text = "通讯配置（当前生效）";
            cfgBox.Dock = DockStyle.Fill;
            cfgBox.Font = Ui.F;
            cfgBox.ForeColor = Ui.Nav;
            cfgBox.BackColor = Ui.Face;
            cfgBox.Padding = new Padding(10, 6, 10, 6);
            cfgs[slot] = new Label();
            cfgs[slot].Dock = DockStyle.Fill;
            cfgs[slot].Font = Ui.FS;
            cfgs[slot].ForeColor = Ui.Text;
            cfgs[slot].UseCompatibleTextRendering = false;
            cfgBox.Controls.Add(cfgs[slot]);
            root.Controls.Add(cfgBox, 0, 0);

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

            GroupBox logBox = new GroupBox();
            logBox.Text = "运行日志";
            logBox.Dock = DockStyle.Fill;
            logBox.Font = Ui.F;
            logBox.ForeColor = Ui.Nav;
            logBox.BackColor = Ui.Face;
            logBox.Padding = new Padding(8, 6, 8, 6);
            logs[slot] = new TextBox();
            logs[slot].Dock = DockStyle.Fill;
            logs[slot].Multiline = true;
            logs[slot].ReadOnly = true;
            logs[slot].ScrollBars = ScrollBars.Vertical;
            logs[slot].Font = new Font("Consolas", 10f);
            logs[slot].BackColor = Color.White;
            logs[slot].ForeColor = Ui.Text;
            logBox.Controls.Add(logs[slot]);
            root.Controls.Add(logBox, 0, 2);

            return page;
        }

        // 页索引 -> 数组槽（429 不用数组）
        private static int SlotOf(int pageIdx)
        {
            if (pageIdx == P_RIU4B) return 0;
            if (pageIdx == P_RIU4C) return 1;
            if (pageIdx == P_TCP) return 2;
            if (pageIdx == P_POWER) return 3;
            return 4; // SHIELD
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
                g.Columns.Add("field", "信号名称");
                g.Columns.Add("value", "值");
                g.Columns.Add("unit", "单位");
                g.Columns.Add("src", "来源");
                g.Columns[0].FillWeight = 55;
                g.Columns[1].FillWeight = 20;
                g.Columns[2].FillWeight = 10;
                g.Columns[3].FillWeight = 15;
            }
            else if (pageIdx == P_TCP)
            {
                g.Columns.Add("name", "信号名称");
                g.Columns.Add("value", "工程值");
                g.Columns.Add("unit", "单位");
                g.Columns.Add("id", "信号ID");
                g.Columns[0].FillWeight = 45;
                g.Columns[1].FillWeight = 20;
                g.Columns[2].FillWeight = 12;
                g.Columns[3].FillWeight = 23;
            }
            else if (pageIdx == P_POWER)
            {
                g.Columns.Add("item", "项目");
                g.Columns.Add("value", "当前值");
                g.Columns.Add("set", "设定值");
                g.Columns.Add("state", "状态");
                g.Columns[0].FillWeight = 35;
                g.Columns[1].FillWeight = 25;
                g.Columns[2].FillWeight = 25;
                g.Columns[3].FillWeight = 15;
            }
            else // SHIELD
            {
                g.Columns.Add("reg", "寄存器");
                g.Columns.Add("value", "值");
                g.Columns.Add("note", "说明");
                g.Columns[0].FillWeight = 30;
                g.Columns[1].FillWeight = 25;
                g.Columns[2].FillWeight = 45;
            }
            return g;
        }

        private void RefreshAll()
        {
            try
            {
                RefreshConfigs();
                for (int p = 0; p < 6; p++)
                {
                    if (p == P_429) continue;   // 429 面板自己刷新
                    if (tabs.SelectedIndex != p) continue;
                    RefreshPage(p);
                }
                RefreshLogs();
            }
            catch { }
        }

        private void RefreshConfigs()
        {
            Dictionary<string, string> c = CommHub.CurrentValues();
            // RIU4B
            cfgs[0].Text = "串口 COM7 类参数（RIU4B，产品422 B通道）" + Environment.NewLine +
                "COM " + Cfg(c, "riub.com") + "   " + Cfg(c, "riub.baud") + " " + Cfg(c, "riub.databits") +
                "位 " + parity(Cfg(c, "riub.parity")) + "校验 停止" + Cfg(c, "riub.stop") +
                "   接收报文 " + Cfg(c, "riu.rxmsgid") + "  帧长 " + Cfg(c, "riu.rxlen") +
                "   发送报文 " + Cfg(c, "riu.txmsgid") + "  帧长 " + Cfg(c, "riu.txlen") +
                "   周期 " + Cfg(c, "riu.period") + "ms" + Environment.NewLine + LinkState(CommHub.Riu4B.Status);
            // RIU4C
            cfgs[1].Text = "串口 COM8 类参数（RIU4C，产品422 C通道）" + Environment.NewLine +
                "COM " + Cfg(c, "riuc.com") + "   " + Cfg(c, "riuc.baud") + " " + Cfg(c, "riuc.databits") +
                "位 " + parity(Cfg(c, "riuc.parity")) + "校验 停止" + Cfg(c, "riuc.stop") +
                "   与 4B 共用报文：收 " + Cfg(c, "riu.rxmsgid") + " / 发 " + Cfg(c, "riu.txmsgid") +
                "   帧长 " + Cfg(c, "riu.rxlen") + "/" + Cfg(c, "riu.txlen") +
                Environment.NewLine + LinkState(CommHub.Riu4C.Status);
            // 下位机TCP
            cfgs[2].Text = "TCP 采集（宿主机 → PXIe-8840 RT）" + Environment.NewLine +
                "IP " + Cfg(c, "pxi.ip") + "   端口 " + Cfg(c, "pxi.port") +
                "   采集 " + IoConfig.Total + " 路（AI " + IoConfig.Ai.Count + " / DI " + IoConfig.Di.Count +
                " / AO " + IoConfig.Ao.Count + " / DO " + IoConfig.Do.Count + "）" +
                "   重连周期 30s" + Environment.NewLine + LinkState(CommHub.Pxi.Status);
            // 电源
            cfgs[3].Text = "程控电源（TDK GENH-40-19-1P200，28V 供电）" + Environment.NewLine +
                "串口 " + Cfg(c, "power.com") + "   " + Cfg(c, "power.baud") + " 8N1" +
                "   协议 GENser（电压/电流/输出开关）" + Environment.NewLine + LinkState(CommHub.Power.Status);
            // 光盾
            cfgs[4].Text = "光盾模块（Modbus RTU，03读 / 10写 + CRC16）" + Environment.NewLine +
                "串口 " + Cfg(c, "shield.com") + "   从站 " + Cfg(c, "shield.slave") +
                "   寄存器基址 " + Cfg(c, "shield.regbase") + "   数量 " + Cfg(c, "shield.regcount") +
                "   波特率 9600 8N1" + Environment.NewLine + LinkState(CommHub.Shield.Status);
        }

        private static string LinkState(ChanStatus s)
        {
            string st = !s.Opened ? "未开" : (s.Simulated ? "模拟/降级" : "在线");
            return "状态 " + st + "  收" + s.Rx + " 发" + s.Tx + " 错" + s.Err + " 丢" + s.Lost +
                   (string.IsNullOrEmpty(s.LastError) ? "" : "  [" + s.LastError + "]");
        }

        private static string Cfg(Dictionary<string, string> c, string key)
        {
            string v;
            return c.TryGetValue(key, out v) ? v : "-";
        }

        private static string parity(string s)
        {
            switch (s) { case "0": return "无"; case "1": return "奇"; case "2": return "偶"; case "3": return "标志"; case "4": return "空格"; default: return s; }
        }

        private void RefreshPage(int pageIdx)
        {
            int slot = SlotOf(pageIdx);
            DataGridView g = grids[slot];
            if (pageIdx == P_RIU4B || pageIdx == P_RIU4C) RefreshRiu(g, pageIdx == P_RIU4B ? CommHub.Riu4B : CommHub.Riu4C);
            else if (pageIdx == P_TCP) RefreshTcp(g);
            else if (pageIdx == P_POWER) RefreshPower(g);
            else if (pageIdx == P_SHIELD) RefreshShield(g);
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

        private void RefreshTcp(DataGridView g)
        {
            List<SignalDef> ai = IoConfig.Ai;
            if (g.Rows.Count != ai.Count)
            {
                g.Rows.Clear();
                for (int i = 0; i < ai.Count; i++)
                    g.Rows.Add(new string[] { ai[i].Name, "0", ai[i].Unit == null ? "" : ai[i].Unit, ai[i].SignalId });
            }
            for (int r = 0; r < g.Rows.Count && r < ai.Count; r++)
            {
                object raw = VarBus.Get(ai[r].Name);
                g.Rows[r].Cells[1].Value = raw == null ? "0" : FormatVal(raw);
            }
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
            g.Rows[3].Cells[1].Value = CommHub.Power.Status.Simulated ? "模拟" : "在线";
        }

        private void RefreshShield(DataGridView g)
        {
            int n = CommHub.Shield.ReadCount;
            if (g.Rows.Count != n)
            {
                g.Rows.Clear();
                for (int i = 0; i < n; i++)
                    g.Rows.Add(new string[] { "寄存器" + (CommHub.Shield.ReadBase + i), "0", "Modbus 03 读" });
            }
            for (int r = 0; r < g.Rows.Count; r++)
            {
                string key = "光盾.寄存器" + (CommHub.Shield.ReadBase + r);
                object raw = VarBus.Get(key);
                g.Rows[r].Cells[1].Value = raw == null ? "0" : FormatVal(raw);
            }
        }

        private void RefreshLogs()
        {
            string all = App.InitLog == null ? "" : App.InitLog;
            if (all.Length == lastLogLen) return;
            lastLogLen = all.Length;
            string text = Tail(all, 3000);
            for (int i = 0; i < 5; i++)
            {
                if (logs[i] == null) continue;
                logs[i].Text = text;
                logs[i].SelectionStart = logs[i].Text.Length;
                logs[i].ScrollToCaret();
            }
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
