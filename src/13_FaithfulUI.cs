using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace ApscTest
{
    // ============================================================
    // 按原 LabVIEW 前面板真实截图重画的界面
    // 基准：RIU总线_MainVI.vi / 产品参数监控.vi / 产品参数曲线.vi
    //       429_88_Main.vi / 系统校准(APSC).vi 的前面板截图
    // ============================================================

    internal static class Ui
    {
        public const int DESIGN_W = 1920;
        public const int DESIGN_H = 1080;
        public const int TASKBAR_H = 40;
        public const int CONTENT_H = DESIGN_H - TASKBAR_H;
        public const int CANVAS_H = 955;          // 去掉菜单/工具栏/状态栏后的可用高度

        public static Font F = new Font("Microsoft YaHei", 9f);
        public static Font FS = new Font("Microsoft YaHei", 8f);
        public static Font FB = new Font("Microsoft YaHei", 9f, FontStyle.Bold);
        public static Font FT = new Font("Microsoft YaHei", 17f, FontStyle.Bold);

        public static Color Bg = Color.FromArgb(236, 236, 236);
        public static Color PanelBg = Color.FromArgb(214, 228, 242);
        public static Color Blue = Color.FromArgb(44, 111, 175);
        public static Color FieldBg = Color.White;
        public static Color LedOn = Color.FromArgb(46, 160, 67);
        public static Color LedOff = Color.FromArgb(170, 170, 170);

        public static readonly List<string> ValueKeys = new List<string>();
        public static readonly List<string> LedKeys = new List<string>();

        public static Panel TitleBar(Control parent, string text, int w, int y, bool center)
        {
            Panel p = new Panel();
            p.Location = new Point(0, y); p.Size = new Size(w, 46);
            p.BackColor = Blue;
            Label l = new Label();
            l.Text = text; l.Font = FT; l.ForeColor = Color.White;
            l.Size = new Size(w, 46);
            l.TextAlign = center ? ContentAlignment.MiddleCenter : ContentAlignment.MiddleLeft;
            if (!center) l.Padding = new Padding(14, 0, 0, 0);
            l.BackColor = Color.Transparent;
            p.Controls.Add(l);
            parent.Controls.Add(p);
            return p;
        }

        public static Panel TabStrip(Control parent, string[] tabs, int w, int y)
        {
            Panel p = new Panel();
            p.Location = new Point(0, y); p.Size = new Size(w, 28);
            p.BackColor = Color.FromArgb(242, 242, 242);
            int x = 6;
            for (int i = 0; i < tabs.Length; i++)
            {
                Button b = new Button();
                b.Text = tabs[i];
                b.Font = FS;
                b.FlatStyle = FlatStyle.Flat;
                b.FlatAppearance.BorderColor = Color.FromArgb(180, 180, 180);
                b.BackColor = i == 0 ? Color.White : Color.FromArgb(228, 228, 228);
                b.Size = new Size(148, 24);
                b.Location = new Point(x, 2);
                p.Controls.Add(b);
                x += 150;
            }
            parent.Controls.Add(p);
            return p;
        }

        public static Panel Group(string text, int x, int y, int w, int h)
        {
            Panel g = new Panel();
            g.Location = new Point(x, y); g.Size = new Size(w, h);
            g.BackColor = PanelBg;
            g.BorderStyle = BorderStyle.FixedSingle;
            if (text != null && text.Length > 0)
            {
                Label t = new Label();
                t.Text = text; t.Font = FB; t.ForeColor = Color.FromArgb(20, 40, 70);
                t.Location = new Point(8, 2); t.Size = new Size(w - 16, 18);
                t.BackColor = Color.Transparent;
                g.Controls.Add(t);
            }
            return g;
        }

        public static Label Label(string text, int x, int y, int w, int h)
        {
            if (h < 18) h = 18;
            Label l = new Label();
            l.Text = text;
            l.Location = new Point(x, y); l.Size = new Size(w, h);
            l.Font = F; l.BackColor = Color.Transparent;
            l.TextAlign = ContentAlignment.MiddleLeft;
            l.UseCompatibleTextRendering = true;
            return l;
        }

        public static Label Value(string key, int x, int y, int w, int h, string suffix)
        {
            if (h < 16) h = 16;
            if (!ValueKeys.Contains(key)) ValueKeys.Add(key);
            Label l = new Label();
            l.Name = "V_" + key;
            l.Text = suffix == null ? "" : suffix;
            l.Location = new Point(x, y); l.Size = new Size(w, h);
            l.Font = F;
            l.BackColor = FieldBg;
            l.BorderStyle = BorderStyle.FixedSingle;
            l.TextAlign = ContentAlignment.MiddleRight;
            l.Padding = new Padding(0, 0, 4, 0);
            l.UseCompatibleTextRendering = true;
            l.Tag = key;
            l.AccessibleDescription = suffix == null ? "" : suffix;
            return l;
        }

        public static Button Led(string text, int x, int y, int w, int h)
        {
            if (h < 16) h = 16;
            Button c = new Button();
            c.Text = text;
            c.Location = new Point(x, y); c.Size = new Size(w, h);
            c.Font = FS;
            c.FlatStyle = FlatStyle.Flat;
            c.FlatAppearance.BorderColor = Color.FromArgb(120, 120, 120);
            c.BackColor = LedOff;
            c.TextAlign = ContentAlignment.MiddleLeft;
            c.UseCompatibleTextRendering = true;
            c.Enabled = true;
            c.TabStop = false;
            c.Tag = text;
            if (!LedKeys.Contains(text)) LedKeys.Add(text);
            return c;
        }

        public static Button Btn(string text, int x, int y, int w, int h)
        {
            Button b = new Button();
            b.Text = text;
            b.Location = new Point(x, y); b.Size = new Size(w, h);
            b.Font = F; b.FlatStyle = FlatStyle.System;
            return b;
        }

        public static TextBox Txt(int x, int y, int w, int h)
        {
            TextBox t = new TextBox();
            t.Location = new Point(x, y); t.Size = new Size(w, h); t.Font = FS;
            t.Multiline = true; t.ScrollBars = ScrollBars.Vertical;
            return t;
        }

        public static ComboBox Combo(string[] items, int x, int y, int w, int h)
        {
            ComboBox c = new ComboBox();
            c.Location = new Point(x, y); c.Size = new Size(w, h); c.Font = F;
            c.DropDownStyle = ComboBoxStyle.DropDownList;
            if (items != null && items.Length > 0)
            {
                c.Items.AddRange(items);
                c.SelectedIndex = 0;
            }
            return c;
        }

        public static void Row(Control parent, string label, string key, int x, int y, int lw, int vw, string suffix)
        {
            parent.Controls.Add(Label(label, x, y, lw, 18));
            parent.Controls.Add(Value(key, x + lw, y - 1, vw, 19, suffix));
        }

        public static void BindOne(Control c)
        {
            string k = c.Tag as string;
            if (k == null)
            {
                TextBox tb = c as TextBox;
                if (tb != null && tb.Name.Length > 0)
                {
                    string ts;
                    if (VarBus.TryGet(tb.Name, out ts)) tb.Text = ts;
                }
                return;
            }
            Label l = c as Label;
            if (l != null)
            {
                object raw = VarBus.Get(k);
                if (raw is double)
                    l.Text = ((double)raw).ToString("0.00") + (l.AccessibleDescription ?? "");
                else if (raw is int)
                    l.Text = ((int)raw).ToString() + (l.AccessibleDescription ?? "");
                else
                {
                    string s;
                    if (VarBus.TryGet(k, out s)) l.Text = s;
                }
                return;
            }
            Button b = c as Button;
            if (b != null)
            {
                bool on;
                if (VarBus.TryGetBool(k, out on)) b.BackColor = on ? LedOn : LedOff;
            }
        }

        public static void BindTree(Control root)
        {
            BindOne(root);
            foreach (Control c in root.Controls) BindTree(c);
        }

        public static void Fit(Control root, double designW, double designH, double targetW, double targetH)
        {
            double sx = targetW / designW;
            double sy = targetH / designH;
            double fs = sy < sx ? sy : sx;
            if (fs < 1.0) fs = 1.0;
            foreach (Control c in root.Controls) FitOne(c, sx, sy, fs);
        }
        private static void FitOne(Control c, double sx, double sy, double fs)
        {
            c.Location = new Point((int)(c.Left * sx), (int)(c.Top * sy));
            c.Size = new Size((int)(c.Width * sx), (int)(c.Height * sy));
            if (c.Font != null)
                c.Font = new Font(c.Font.FontFamily, (float)(c.Font.Size * fs), c.Font.Style);
            DataGridView dg = c as DataGridView;
            if (dg != null)
                foreach (DataGridViewColumn col in dg.Columns) col.Width = (int)(col.Width * sx);
            foreach (Control ch in c.Controls) FitOne(ch, sx, sy, fs);
        }
    }

    // ============================================================
    // RIU 总线主界面（真 TabControl，10 个页可切换）
    // ============================================================
    public class RiuMainPanel : Panel
    {
        private long lastVersion = 0;
        public RiuMainPanel()
        {
            this.BackColor = Ui.Bg;
            this.AutoScroll = true;
            Build();
        }

        private void Build()
        {
            const int W = 1920;
            Panel title = Ui.TitleBar(this, "产品运转测控", W, 0, true);
            Button st = Ui.Btn("未开始试验", 1484, 5, 93, 28);
            st.BackColor = Color.FromArgb(210, 225, 240);
            title.Controls.Add(st);
            Label clock = Ui.Value("计时显示", 1602, 3, 134, 32, "");
            clock.Font = new Font("Consolas", 15f, FontStyle.Bold);
            clock.TextAlign = ContentAlignment.MiddleCenter;
            clock.BackColor = Color.White;
            title.Controls.Add(clock);

            TabControl tabs = new TabControl();
            tabs.Location = new Point(0, 46);
            tabs.Size = new Size(W, 906);
            tabs.Font = Ui.FS;
            this.Controls.Add(tabs);

            TabPage p1 = AddPage(tabs, "2019_命令与模拟量");
            BuildLeftCommand(p1);
            BuildCenterAnalog(p1);
            BuildMotorGroup(p1);
            BuildRightText(p1);
            BuildBottomBand(p1);

            BuildBitPage(AddPage(tabs, "2019_故障字"), "APSC故障字(2019)", 16);
            BuildStatePage(AddPage(tabs, "2019_状态字"));
            BuildGridPage(AddPage(tabs, "2019_HMC码"), "HMC码0数据包定义", new string[] { "ID", "字节号", "信号名称", "信息编码" });

            TabPage p5 = AddPage(tabs, "2034_命令与模拟量");
            BuildLeftCommand(p5, "2034");
            BuildCenterAnalog(p5);
            BuildMotorGroup(p5);
            BuildRightText(p5);
            BuildBottomBand(p5);
            BuildBitPage(AddPage(tabs, "2034_故障字"), "APSC故障字(2034)", 16);
            BuildStatePage(AddPage(tabs, "2034_状态字"));
            BuildGridPage(AddPage(tabs, "2034_HMC码"), "HMC码1数据包定义", new string[] { "ID", "字节号", "信号名称", "信息编码" });

            BuildGridPage(AddPage(tabs, "循环故障码"), "循环故障码", new string[] { "ID", "故障编码", "故障索引", "故障名称" });
            BuildGridPage(AddPage(tabs, "EVENT数据包"), "EVENT数据包", new string[] { "ID", "信号定义", "值" });
        }

        private TabPage AddPage(TabControl tabs, string text)
        {
            TabPage p = new TabPage(text);
            p.BackColor = Ui.Bg;
            p.Padding = new Padding(0);
            tabs.TabPages.Add(p);
            return p;
        }

        private static string[] bitNames;
        private static string BitName(int i)
        {
            if (bitNames == null)
            {
                System.Collections.Generic.List<string> l = new System.Collections.Generic.List<string>();
                System.Data.DataTable t = App.Table("HMC码0数据包定义");
                if (t != null)
                    foreach (System.Data.DataRow r in t.Rows)
                    {
                        string n = Convert.ToString(r["信号名称"]);
                        if (n.Length > 0) l.Add(n);
                        if (l.Count >= 64) break;
                    }
                bitNames = l.ToArray();
            }
            return i < bitNames.Length ? bitNames[i] : ("状态位 " + i);
        }

        // 状态字页：4 列 × 24 行，真实状态名
        private static readonly string[] StateNames = {
            "上电自检通过","APU起动中","进/排气门打开中","燃油泵电机维护测试中","备份","进/排气门关闭中","APU点火器打开","APU防喘阀打开","滑油泵电机起动","燃油泵电机起动","排气门未标定","滑油电机控制模式","辅助动力开关-开","模式选择开关-工作模式","辅助动力自动起动","环控使用APU引气需求","APU假起动","70%混合","收到进/排气装置维护命令","备份","总线-地面","备份","总线-地面","Spare21",
            "APU起动中","50%混合运行中","进/排气门维护中","APU停车中","备份","停止系统维护中","APU燃油电磁阀打开","APU起动燃油泄放阀打开","左ATS引气关断阀打开","进气门电机控制","进气门未到关门位置","燃油电机控制模式","辅助动力开关-关","HMC码数据包标识位1","辅助动力自动停车","GMP起动APU","打开进排气门","85%混合","收到系统维护BIT命令","备份","硬线-地面","备份","硬线-地面","液压系统故障",
            "APU运行","70%混合运行中","起动电机维护测试中","备份","辅助发电机可加载","APU超出工作包线","备份","环控引气控制阀全开","右ATS引气关断阀打开","排气门电机控制","排气门未到关门位置","左ATS引气控制阀电机控制模式","辅助动力维护开关-地面气源","HMC码数据包标识位2","打开左ATS引气关断阀","GMP停转APU","关闭进排气门","收到EPU维护命令","备份","备份","Spare20","Spare22","备份","备份",
            "APU冷运转中","85%混合运行中","滑油泵电机维护测试中","备份","备份","APU超出工作状态","起动电机起动","环控引气控制阀全关","环控引气控制阀打开","进气门未标定","进气门控制模式","右ATS引气控制阀电机控制模式","辅助动力维护开关-强制关闭","系统信息维护命令","打开右ATS引气关断阀","APU冷运转","50%混合","停止系统维护","备份","备份","电源系统请求起动辅助动力","Spare23","备份","备份"
        };

        private void BuildStatePage(TabPage p)
        {
            for (int c = 0; c < 4; c++)
            {
                for (int r = 0; r < 24; r++)
                {
                    int x = 6 + c * 478, y = 8 + r * 34;
                    int idx = c * 24 + r;
                    p.Controls.Add(Ui.Led("", x, y, 16, 16));
                    string nm = idx < StateNames.Length ? StateNames[idx] : "备份";
                    Label l = Ui.Label(nm, x + 24, y - 1, 448, 20);
                    l.Font = new Font("Microsoft YaHei", 8f);
                    p.Controls.Add(l);
                }
            }
        }

        // 位表页：5 列 × 24 行，名称取自循环故障码表
        private void BuildBitPage(TabPage p, string prefix, int rows)
        {
            string[] names = FaultNames();
            int idx = 0;
            for (int c = 0; c < 5; c++)
            {
                for (int r = 0; r < 24; r++)
                {
                    int x = 6 + c * 382, y = 6 + r * 34;
                    p.Controls.Add(Ui.Led("", x, y, 14, 14));
                    string nm = idx < names.Length ? names[idx] : "备份";
                    Label l = Ui.Label(nm, x + 20, y - 2, 356, 18);
                    l.Font = new Font("Microsoft YaHei", 7.5f);
                    p.Controls.Add(l);
                    idx++;
                }
            }
        }

        private static string[] faultNames;
        private static string[] FaultNames()
        {
            if (faultNames == null)
            {
                System.Collections.Generic.List<string> l = new System.Collections.Generic.List<string>();
                System.Data.DataTable t = App.Table("循环故障码");
                if (t != null)
                    foreach (System.Data.DataRow r in t.Rows)
                    {
                        string n = Convert.ToString(r["故障名称"]);
                        if (n.Length > 0 && n != "备用") l.Add(n);
                    }
                faultNames = l.ToArray();
            }
            return faultNames;
        }

        // 数据表页：直接用数据库表渲染
        private void BuildGridPage(TabPage p, string tableName, string[] cols)
        {
            DataGridView g = new DataGridView();
            g.Location = new Point(10, 10); g.Size = new Size(1880, 840);
            g.ReadOnly = true; g.AllowUserToAddRows = false; g.RowHeadersVisible = false;
            g.Font = Ui.FS; g.BackgroundColor = Color.White;
            for (int i = 0; i < cols.Length; i++) g.Columns.Add("c" + i, cols[i]);
            System.Data.DataTable t = App.Table(tableName);
            if (t != null)
            {
                foreach (System.Data.DataRow r in t.Rows)
                {
                    object[] vals = new object[cols.Length];
                    for (int i = 0; i < cols.Length; i++)
                        vals[i] = t.Columns.Contains(cols[i]) ? r[cols[i]] : "";
                    g.Rows.Add(vals);
                }
            }
            for (int i = 0; i < cols.Length; i++)
            {
                string h = cols[i];
                int wcol = 120;
                if (h == "ID") wcol = 54;
                else if (h == "字节号") wcol = 120;
                else if (h == "信号名称" || h == "故障名称") wcol = 540;
                else if (h == "故障编码") wcol = 260;
                else if (h == "故障索引") wcol = 90;
                else if (h == "信号定义") wcol = 320;
                else if (h == "信息编码" || h == "值") wcol = 110;
                g.Columns[i].Width = wcol;
            }
            p.Controls.Add(g);
        }

        private void BuildLeftCommand(Control host) { BuildLeftCommand(host, "2019"); }

        private void BuildLeftCommand(Control host, string ver)
        {
            Label red = Ui.Label("调用状态<" + ver + ">", 4, 4, 700, 22);
            red.BackColor = Color.FromArgb(200, 60, 60); red.ForeColor = Color.White;
            red.TextAlign = ContentAlignment.MiddleCenter; red.Font = Ui.FB;
            host.Controls.Add(red);

            CheckBox sys = new CheckBox();
            sys.Text = "系统运行命令"; sys.Font = Ui.FS;
            sys.Location = new Point(6, 30); sys.Size = new Size(112, 20);
            sys.Checked = true;
            host.Controls.Add(sys);

            string[][] cmds = new string[][] {
                new string[]{"读取APSC软件版本","读取IPU工作时间","读取EPU富油工作计次","读取进气门打开计次","读取左AMAD运行时间","预留","预留","预留","预留","预留","预留","预留","预留"},
                new string[]{"读取APSC硬件版本","读取IPU起动次数","读取右ATS起动计次","读取排气门打开计次","读取进气门标定参数","预留","预留","预留","预留","预留","预留","预留","预留"},
                new string[]{"读取APSC工作计时","读取EPU贫油工作计次","读取左ATS起动计次","读取右AMAD运行时间","读取排气门标定参数","预留","预留","预留","预留","预留","预留","预留","预留"}
            };
            for (int c = 0; c < 3; c++)
            {
                for (int r = 0; r < 13; r++)
                {
                    Button b = Ui.Btn(cmds[c][r], 2 + c * 172, 54 + r * 27, 168, 25);
                    if (cmds[c][r] == "预留") b.Enabled = false;
                    host.Controls.Add(b);
                }
            }

            Panel gf = Ui.Group("APSC通讯故障字", 2, 412, 250, 150);
            string[] fl = { "发送RIU1C数据故障", "发送RIU2B数据故障", "发送数据失败", "预留1", "预留2", "预留3", "预留4", "预留5" };
            for (int i = 0; i < fl.Length; i++)
            {
                gf.Controls.Add(Ui.Led("", 6, 24 + i * 15, 14, 13));
                Label l = Ui.Label(fl[i], 24, 22 + i * 15, 306, 15);
                l.Font = new Font("Microsoft YaHei", 7.5f);
                gf.Controls.Add(l);
            }
            host.Controls.Add(gf);

            Panel gp = Ui.Group("APSC飞机状态字", 258, 412, 260, 150);
            string[] pl = { "地面", "发动机假起动", "Spare", "电源系统请求起动辅助动力", "Spare", "Spare", "发动机冷运转", "Spare" };
            for (int i = 0; i < pl.Length; i++)
            {
                gp.Controls.Add(Ui.Led("", 6, 24 + i * 15, 14, 13));
                Label l = Ui.Label(pl[i], 24, 22 + i * 15, 320, 15);
                l.Font = new Font("Microsoft YaHei", 7.5f);
                gp.Controls.Add(l);
            }
            host.Controls.Add(gp);

            Panel add = Ui.Group("附加数据段", 2, 566, 516, 56);
            add.Controls.Add(Ui.Value("附加数据段<2019>", 8, 24, 300, 20, ""));
            add.Controls.Add(Ui.Value("附加数据段<2034>", 320, 24, 300, 20, ""));
            host.Controls.Add(add);
        }

        private void BuildCenterAnalog(Control host)
        {
            int x0 = 526, y0 = 6, w = 760;
            Label cap = Ui.Label("APSC上传模拟量     发送参数", x0, y0, 400, 20);
            cap.Font = Ui.FB;
            host.Controls.Add(cap);

            Panel box = new Panel();
            box.Location = new Point(x0, y0 + 22); box.Size = new Size(w, 500);
            box.BackColor = Ui.PanelBg;
            box.BorderStyle = BorderStyle.FixedSingle;
            host.Controls.Add(box);

            string[] flat = {
                "供电电压","输出电流","APU转速","进口温度","进口压力",
                "冷却温度","燃油压力","燃油泵电流","排气温度","EPU转速",
                "EPU排压","EPU排温","滑油压力","滑油温度","转速积累",
                "APU振动","右ATS转速","右AMAD振动","左ATS转速","左AMAD振动",
                "排气门控制","进气门位置","排气门位置","进气门%","排气门%",
                "排气门流量","内部温度","左ATS电流","左供气监控","左回油监控",
                "右ATS电流","右回油监控","引气温度","引气压力","Spare",
                "预留","预留2","预留3","预留4","预留5"
            };
            int cw = (w - 12) / 4;
            for (int i = 0; i < flat.Length; i++)
            {
                int r = i / 4, c = i % 4;
                int cxp = 6 + c * cw;
                box.Controls.Add(Ui.Label(flat[i], cxp, 10 + r * 42, cw - 64, 20));
                box.Controls.Add(Ui.Value(flat[i], cxp + cw - 62, 8 + r * 42, 54, 22, ""));
            }
            string[] cond = { "300~500nm转速积累", "500~700nm转速积累", "700~750nm转速积累", "大于700nm转速积累" };
            for (int i = 0; i < cond.Length; i++)
            {
                CheckBox cb = new CheckBox();
                cb.Text = cond[i]; cb.Font = Ui.FS;
                cb.Location = new Point(6 + i * 188, 442); cb.Size = new Size(182, 20);
                box.Controls.Add(cb);
            }
            box.Controls.Add(Ui.Value("备用数值", 6, 470, 120, 20, ""));
            box.Controls.Add(Ui.Value("备用数值2", 132, 470, 120, 20, ""));
            box.Controls.Add(Ui.Value("备用数值3", 258, 470, 120, 20, ""));

            Panel pkg = Ui.Group("APSC包头信息", x0, 532, w, 108);
            string[] pk = { "统计数字", "帧长度字", "数据包标识", "帧计数反馈字", "系统工作模式反馈", "控制器工作模式反馈" };
            for (int i = 0; i < pk.Length; i++)
            {
                int cxp = 8 + i * 128;
                pkg.Controls.Add(Ui.Label(pk[i], cxp, 24, 120, 18));
                pkg.Controls.Add(Ui.Value(pk[i], cxp, 44, 92, 22, ""));
            }
            pkg.Controls.Add(Ui.Label("数据包确认字", 8, 76, 100, 18));
            pkg.Controls.Add(Ui.Value("数据包确认字", 112, 74, 150, 22, ""));
            host.Controls.Add(pkg);

            Panel volt = Ui.Group("电压设置 / APSC供电", 526, 700, 760, 46);
            volt.Controls.Add(Ui.Label("电压设置", 8, 16, 60, 18));
            volt.Controls.Add(Ui.Value("电压设置", 72, 14, 64, 22, ""));
            volt.Controls.Add(Ui.Label("APSC供电电压(V)", 154, 16, 110, 18));
            volt.Controls.Add(Ui.Value("APSC供电电压(V)", 268, 14, 64, 22, ""));
            volt.Controls.Add(Ui.Label("APSC供电电流(A)", 350, 16, 110, 18));
            volt.Controls.Add(Ui.Value("APSC供电电流(A)", 464, 14, 64, 22, ""));
            host.Controls.Add(volt);
        }

        private void BuildMotorGroup(Control host)
        {
            Panel gm = Ui.Group("电机参数 / 伺服阀 / APSC电源", 1296, 6, 292, 500);
            Ui.Row(gm, "反馈转速", "反馈转速", 4, 24, 76, 62, " rpm");
            Ui.Row(gm, "输出电压", "输出电压", 4, 52, 76, 62, " V");
            Ui.Row(gm, "输出电流", "输出电流", 4, 80, 76, 62, " A");
            Ui.Row(gm, "母线电压", "母线电压", 4, 108, 76, 62, " V");
            Ui.Row(gm, "设定频率", "设定频率", 4, 136, 76, 62, " HZ");
            Ui.Row(gm, "运行频率", "运行频率", 4, 164, 76, 62, " HZ");
            Ui.Row(gm, "左ATS阀", "左ATS引气伺服阀", 4, 198, 76, 62, "%");
            Ui.Row(gm, "右ATS阀", "右ATS引气伺服阀", 4, 226, 76, 62, "%");
            Ui.Row(gm, "供电电压", "APSC供电电压(V)", 4, 254, 76, 62, " V");
            Ui.Row(gm, "供电电流", "APSC供电电流(A)", 4, 282, 76, 62, " A");
            Ui.Row(gm, "目标转速", "目标转速设定", 4, 316, 76, 62, " rpm");
            Ui.Row(gm, "设定转速", "电机转速设定", 4, 344, 76, 62, " rpm");
            gm.Controls.Add(Ui.Btn("正转", 4, 378, 66, 24));
            gm.Controls.Add(Ui.Btn("反转", 76, 378, 66, 24));
            gm.Controls.Add(Ui.Btn("自由停机", 148, 378, 66, 24));
            gm.Controls.Add(Ui.Btn("故障复位", 220, 378, 66, 24));
            gm.Controls.Add(Ui.Btn("电机参数设置", 4, 410, 282, 30));
            host.Controls.Add(gm);
        }

        private void BuildRightText(Control host)
        {
            Panel pv = Ui.Group("协议版本", 1596, 83, 172, 35);
            pv.Controls.Add(Ui.Value("协议版本", 8, 14, 130, 18, ""));
            host.Controls.Add(pv);

            Panel ps = Ui.Group("状态文本", 1592, 137, 191, 279);
            TextBox stt = Ui.Txt(6, 18, 177, 250);
            stt.Name = "状态文本"; stt.ReadOnly = true;
            ps.Controls.Add(stt);
            host.Controls.Add(ps);

            Panel pf = Ui.Group("故障文本", 1592, 432, 191, 279);
            TextBox ftt = Ui.Txt(6, 18, 177, 250);
            ftt.Name = "故障文本"; ftt.ReadOnly = true;
            pf.Controls.Add(ftt);
            host.Controls.Add(pf);

            Button list = Ui.Btn("APSC参数显示", 1611, 742, 143, 28);
            list.BackColor = Ui.Blue; list.ForeColor = Color.White;
            list.FlatStyle = FlatStyle.Flat;
            host.Controls.Add(list);
            Button ex = Ui.Btn("退  出", 1611, 787, 143, 31);
            ex.Click += delegate { if (this.FindForm() != null) this.FindForm().Close(); };
            host.Controls.Add(ex);
        }

        private void BuildBottomBand(Control host)
        {
            Panel d = Ui.Group("年/月/日", 2, 628, 150, 84);
            string[] dn = { "年", "月", "日" };
            for (int i = 0; i < 3; i++)
            {
                d.Controls.Add(Ui.Label(dn[i], 6 + i * 44, 20, 16, 16));
                d.Controls.Add(Ui.Value(dn[i], 4 + i * 44, 38, 40, 21, ""));
            }
            host.Controls.Add(d);

            Panel t = Ui.Group("时/分/秒", 158, 628, 150, 84);
            string[] tn = { "时", "分", "秒" };
            for (int i = 0; i < 3; i++)
            {
                t.Controls.Add(Ui.Label(tn[i], 8 + i * 44, 20, 18, 16));
                t.Controls.Add(Ui.Value(tn[i], 6 + i * 44, 38, 40, 21, ""));
            }
            host.Controls.Add(t);

            Panel send = Ui.Group("2019发送报文 / 2034发送报文", 2, 720, 516, 150);
            send.Controls.Add(Ui.Value("Rec4B", 8, 22, 150, 20, ""));
            send.Controls.Add(Ui.Btn("发 送<2019>", 164, 20, 96, 24));
            send.Controls.Add(Ui.Value("Rec4C", 270, 22, 150, 20, ""));
            send.Controls.Add(Ui.Btn("发 送<2034>", 428, 20, 96, 24));
            send.Controls.Add(Ui.Label("2019帧计数反馈", 8, 52, 90, 18));
            send.Controls.Add(Ui.Value("2019帧计数反馈", 100, 50, 70, 20, ""));
            send.Controls.Add(Ui.Label("2034帧计数反馈", 186, 52, 90, 18));
            send.Controls.Add(Ui.Value("2034帧计数反馈", 278, 50, 70, 20, ""));
            host.Controls.Add(send);
        }

        public void RefreshValues()
        {
            long v = VarBus.TotalVersion;
            if (v == lastVersion) return;
            lastVersion = v;
            Ui.BindTree(this);
        }
    }

    // ============================================================
    // 产品电接口参数监控
    // ============================================================
    public class MonitorPanel : Panel
    {
        private long lastVersion = 0;
        public MonitorPanel() { this.BackColor = Ui.Bg; this.AutoScroll = true; Build(); }

        private void Build()
        {
            const int W = 1920;
            Ui.TitleBar(this, "产品电接口参数监控", W, 0, true);

            Panel pm = Ui.Group("产品监测", 6, 54, 796, 250);
            string[][] rows = {
                new string[]{"APSC供电电流","A"}, new string[]{"APU转速1","%"},
                new string[]{"EPU转速1","%"}, new string[]{"APU转速(MAX)","%"},
                new string[]{"左ATS转速(%)","%"}, new string[]{"左ATS转速(R)","r/min"},
                new string[]{"备用math","%"}
            };
            string[][] rows2 = {
                new string[]{"APSC供电电压","V"}, new string[]{"APU转速2","%"},
                new string[]{"EPU转速2","%"}, new string[]{"EPU转速(MAX)","%"},
                new string[]{"右ATS转速(%)","%"}, new string[]{"右ATS转速(R)","r/min"},
                new string[]{"备用math","%"}
            };
            for (int i = 0; i < rows.Length; i++)
            {
                pm.Controls.Add(Ui.Label(rows[i][0], 8, 22 + i * 30, 140, 18));
                pm.Controls.Add(Ui.Value(rows[i][0], 152, 22 + i * 30, 190, 20, " " + rows[i][1]));
                pm.Controls.Add(Ui.Label(rows2[i][0], 370, 22 + i * 30, 140, 18));
                pm.Controls.Add(Ui.Value(rows2[i][0], 514, 22 + i * 30, 190, 20, " " + rows2[i][1]));
            }
            this.Controls.Add(pm);

            Panel cm = Ui.Group("电流监测", 810, 54, 660, 150);
            string[] cur = { "备用XSAI04", "备用XSAI05", "备用XSAI13", "备用XSAI12", "备用XSAI14", "备用XSAI15" };
            for (int i = 0; i < cur.Length; i++)
            {
                cm.Controls.Add(Ui.Label(cur[i], 8 + (i % 2) * 322, 22 + (i / 2) * 34, 130, 18));
                cm.Controls.Add(Ui.Value(cur[i], 142 + (i % 2) * 322, 20 + (i / 2) * 34, 120, 21, " mA"));
            }
            this.Controls.Add(cm);

            Panel cp = Ui.Group("缓存参数", 810, 212, 660, 190);
            string[] cache = { "EPU转速1", "EPU转速2", "备用XSAI16", "备用XSAI17", "右ATS转速", "备用XSAZ10" };
            for (int i = 0; i < cache.Length; i++)
            {
                cp.Controls.Add(Ui.Label(cache[i], 8 + (i % 2) * 322, 22 + (i / 2) * 30, 130, 18));
                cp.Controls.Add(Ui.Value(cache[i], 142 + (i % 2) * 322, 20 + (i / 2) * 30, 120, 21, ""));
            }
            this.Controls.Add(cp);

            Panel sr = Ui.Group("信号回采", 6, 312, 796, 548);
            for (int r = 0; r < 24; r++)
            {
                for (int c = 0; c < 3; c++)
                {
                    sr.Controls.Add(Ui.Led("", 8 + c * 258, 20 + r * 22, 16, 18));
                    sr.Controls.Add(Ui.Value("回采" + (c * 24 + r), 28 + c * 258, 21 + r * 22, 212, 18, ""));
                }
            }
            this.Controls.Add(sr);

            Panel pp = Ui.Group("产品协议位监控", 810, 412, 660, 246);
            string[] bits = { "总线-地面", "轮载信号", "识别信号0", "识别信号1", "识别信号2", "辅助开关-开", "维护开关", "" };
            for (int i = 0; i < 8; i++)
            {
                int c = i % 2, r = i / 2;
                pp.Controls.Add(Ui.Value("协议位" + i, 8 + c * 322, 22 + r * 27, 190, 21, ""));
                pp.Controls.Add(Ui.Led("", 204 + c * 322, 22 + r * 27, 18, 21));
                pp.Controls.Add(Ui.Label(bits[i], 228 + c * 322, 23 + r * 27, 88, 18));
            }
            this.Controls.Add(pp);

            Panel jb = Ui.Group("台架产品软控", 940, 668, 620, 170);
            for (int i = 0; i < 10; i++)
            {
                int c = i % 2, r = i / 2;
                jb.Controls.Add(Ui.Value("台架" + i, 8 + c * 300, 22 + r * 30, 168, 21, ""));
                jb.Controls.Add(Ui.Led("", 182 + c * 300, 22 + r * 30, 18, 21));
            }
            jb.Location = new Point(810, 668); jb.Size = new Size(660, 170);
            this.Controls.Add(jb);

            Panel av = Ui.Group("ATS阀控制", 6, 868, 796, 84);
            av.Controls.Add(Ui.Label("左ATS台架控制", 8, 22, 110, 17));
            av.Controls.Add(Ui.Label("指令", 122, 22, 36, 17));
            av.Controls.Add(Ui.Value("左ATS电磁铁指令采集", 160, 20, 66, 21, ""));
            av.Controls.Add(Ui.Label("输出", 234, 22, 36, 17));
            av.Controls.Add(Ui.Value("左ATS电磁铁输出采集", 272, 20, 66, 21, ""));
            av.Controls.Add(Ui.Btn("切断", 346, 20, 70, 24));
            av.Controls.Add(Ui.Label("右ATS台架控制", 8, 54, 110, 17));
            av.Controls.Add(Ui.Label("指令", 122, 54, 36, 17));
            av.Controls.Add(Ui.Value("右ATS电磁铁指令采集", 160, 52, 66, 21, ""));
            av.Controls.Add(Ui.Label("输出", 234, 54, 36, 17));
            av.Controls.Add(Ui.Value("右ATS电磁铁输出采集", 272, 52, 66, 21, ""));
            av.Controls.Add(Ui.Btn("切断", 346, 52, 70, 24));
            this.Controls.Add(av);

            Panel am = Ui.Group("ATS力矩马达电流模拟", 810, 868, 660, 84);
            am.Controls.Add(Ui.Label("ATS力矩马达控制电流 (mA)", 8, 22, 190, 17));
            am.Controls.Add(Ui.Value("左ATS力矩马达控制电流（mA）", 204, 20, 100, 21, ""));
            am.Controls.Add(Ui.Label("ATS力矩马达控制电流 (mA)", 8, 54, 190, 17));
            am.Controls.Add(Ui.Value("右ATS力矩马达控制电流（mA）", 204, 52, 100, 21, ""));
            this.Controls.Add(am);

            // 原版右侧的蓝色空白装饰栏
            Panel blank = new Panel();
            blank.Location = new Point(1480, 54); blank.Size = new Size(432, 898);
            blank.BackColor = Ui.PanelBg; blank.BorderStyle = BorderStyle.FixedSingle;
            this.Controls.Add(blank);
        }

        public void RefreshValues()
        {
            if (VarBus.TotalVersion == lastVersion) return;
            lastVersion = VarBus.TotalVersion;
            Ui.BindTree(this);
        }
    }

    // ============================================================
    // 产品参数曲线
    // ============================================================
    public class CurveFaithfulPanel : Panel
    {
        private static readonly string[] SeriesNames = {
            "APU转速(%)","EPU转速(%)","APU排气温度(℃)","EPU排气温度(℃)","滑油压力(kPa)",
            "滑油温度(℃)","燃油压力(kPa)","EPU管路压力(kPa)","左ATS转速(%)","右ATS转速(%)"
        };
        private static readonly Color[] SeriesColors = {
            Color.Red, Color.OrangeRed, Color.Orange, Color.Yellow, Color.Lime,
            Color.Cyan, Color.DodgerBlue, Color.Violet, Color.Magenta, Color.LightPink
        };
        private ChartCanvas canvas;
        private long lastVersion = 0;

        public CurveFaithfulPanel() { this.BackColor = Ui.Bg; Build(); }

        private void Build()
        {
            const int W = 1920;
            Ui.TitleBar(this, "产品控制器总线重要参数", W, 0, true);

            canvas = new ChartCanvas();
            canvas.Location = new Point(6, 52); canvas.Size = new Size(1508, 898);
            canvas.BackColor = Color.Black;
            this.Controls.Add(canvas);

            Panel lg = Ui.Group("曲线图例", 1522, 52, 390, 430);
            for (int i = 0; i < SeriesNames.Length; i++)
            {
                int c = i % 2, r = i / 2;
                int x = 8 + c * 186, y = 22 + r * 76;
                CheckBox cb = new CheckBox();
                cb.Text = SeriesNames[i]; cb.Font = Ui.FS;
                cb.Location = new Point(x, y); cb.Size = new Size(174, 20);
                cb.Checked = true; cb.Tag = i;
                cb.CheckedChanged += delegate(object s, EventArgs e)
                {
                    CheckBox ck = (CheckBox)s;
                    canvas.SetVisible((int)ck.Tag, ck.Checked);
                };
                lg.Controls.Add(cb);
                lg.Controls.Add(Ui.Value(SeriesNames[i], x + 6, y + 23, 168, 23, ""));
            }
            this.Controls.Add(lg);

            Panel log = Ui.Group("总线状态字日志", 1522, 490, 390, 460);
            TextBox t = Ui.Txt(8, 20, 372, 428);
            t.Name = "状态文本"; t.ReadOnly = true; t.BackColor = Color.White;
            log.Controls.Add(t);
            this.Controls.Add(log);
        }

        public void RefreshValues()
        {
            if (VarBus.TotalVersion == lastVersion) return;
            lastVersion = VarBus.TotalVersion;
            canvas.PushFromGlobal();
            canvas.Invalidate();
            Ui.BindTree(this);
        }

        private class ChartCanvas : Panel
        {
            private List<List<double>> series = new List<List<double>>();
            private bool[] vis = new bool[10];
            public ChartCanvas()
            {
                for (int i = 0; i < 10; i++) { series.Add(new List<double>()); vis[i] = true; }
                this.Paint += new PaintEventHandler(Draw);
            }
            public void SetVisible(int i, bool v) { if (i >= 0 && i < 10) vis[i] = v; Invalidate(); }
            public void PushFromGlobal()
            {
                for (int i = 0; i < 10; i++)
                {
                    double d;
                    if (VarBus.TryGetDouble(SeriesNames[i], out d))
                    {
                        series[i].Add(d);
                        if (series[i].Count > 900) series[i].RemoveAt(0);
                    }
                }
            }
            private void Draw(object sender, PaintEventArgs e)
            {
                Graphics g = e.Graphics; g.Clear(Color.Black);
                int W = this.Width, H = this.Height;
                int left = 70, bottom = H - 40;
                using (Pen grid = new Pen(Color.FromArgb(55, 55, 55)))
                {
                    for (int x = left; x <= W - 10; x += 60) g.DrawLine(grid, x, 10, x, bottom);
                    for (int y = 10; y <= bottom; y += 43) g.DrawLine(grid, left, y, W - 10, y);
                }
                using (Font f = new Font("Microsoft YaHei", 8.5f))
                using (Brush br = new SolidBrush(Color.White))
                {
                    for (int i = 0; i <= 21; i++)
                    {
                        double val = 5 + i * 5;
                        int y = bottom - (int)(val / 110.0 * (bottom - 10));
                        g.DrawString(val.ToString("0.0"), f, br, 4, y - 8);
                    }
                    g.DrawString("百分比(%)", f, br, 4, 6);
                }
                double min = 0, max = 110;
                for (int i = 0; i < 10; i++)
                {
                    if (!vis[i]) continue;
                    List<double> s = series[i];
                    if (s.Count < 2) continue;
                    using (Pen p = new Pen(SeriesColors[i], 1.4f))
                    {
                        for (int k = 1; k < s.Count; k++)
                        {
                            double v1 = s[k - 1], v2 = s[k];
                            float x1 = (float)(left + (k - 1) * (W - left - 10) / 899.0);
                            float x2 = (float)(left + k * (W - left - 10) / 899.0);
                            float y1 = (float)(bottom - (v1 - min) / (max - min) * (bottom - 10));
                            float y2 = (float)(bottom - (v2 - min) / (max - min) * (bottom - 10));
                            g.DrawLine(p, x1, y1, x2, y2);
                        }
                    }
                }
            }
        }
    }

    // ============================================================
    // 系统校准
    // ============================================================
    public class CalibFaithfulPanel : Panel
    {
        private long lastVersion = 0;
        public CalibFaithfulPanel() { this.BackColor = Color.FromArgb(242, 242, 242); Build(); }

        private void Build()
        {
            const int W = 1920;
            Ui.TitleBar(this, "系  统  校  准", W, 0, true);

            string[] kinds = { "模拟量输入", "离散量输入", "模拟量输出", "离散量输出" };
            for (int i = 0; i < kinds.Length; i++)
            {
                Button b = new Button();
                b.Text = kinds[i]; b.Font = Ui.F;
                b.Location = new Point(8, 62 + i * 120); b.Size = new Size(150, 100);
                b.FlatStyle = FlatStyle.Flat; b.BackColor = Color.FromArgb(232, 232, 232);
                b.TextAlign = ContentAlignment.BottomCenter;
                this.Controls.Add(b);
            }

            Panel top = Ui.Group(null, 168, 54, 1742, 50);
            string[] tf = { "信号名称", "信号ID", "参数范围", "板卡通道", "断点板号", "设备连接器" };
            int[] tw = { 200, 200, 250, 250, 250, 300 };
            int[] tx = { 8, 218, 428, 688, 948, 1208 };
            for (int i = 0; i < tf.Length; i++)
                top.Controls.Add(Ui.Combo(new string[] { tf[i] }, tx[i], 17, tw[i], 26));
            this.Controls.Add(top);

            Panel cal = Ui.Group("系统标定", 168, 116, 640, 240);
            cal.Controls.Add(Ui.Label("采集值", 10, 26, 60, 18));
            cal.Controls.Add(Ui.Value("采集值", 70, 24, 110, 22, ""));
            cal.Controls.Add(Ui.Label("标定值", 262, 26, 60, 18));
            cal.Controls.Add(Ui.Value("标定值", 322, 24, 110, 22, ""));
            cal.Controls.Add(Ui.Label("实际值", 10, 70, 60, 18));
            cal.Controls.Add(Ui.Value("实际值", 70, 68, 110, 22, ""));
            cal.Controls.Add(Ui.Btn("添 加", 398, 58, 180, 40));
            this.Controls.Add(cal);

            Panel co = Ui.Group("校准系数", 168, 368, 640, 240);
            co.Controls.Add(Ui.Label("原系数K", 10, 28, 60, 18));
            co.Controls.Add(Ui.Value("原系数K", 74, 26, 140, 22, ""));
            co.Controls.Add(Ui.Label("原系数B", 248, 28, 60, 18));
            co.Controls.Add(Ui.Value("原系数B", 312, 26, 140, 22, ""));
            co.Controls.Add(Ui.Label("新系数K", 10, 70, 60, 18));
            co.Controls.Add(Ui.Value("新系数K", 74, 68, 140, 22, ""));
            co.Controls.Add(Ui.Label("新系数B", 248, 70, 60, 18));
            co.Controls.Add(Ui.Value("新系数B", 312, 68, 140, 22, ""));
            co.Controls.Add(Ui.Btn("清 除", 10, 122, 130, 40));
            co.Controls.Add(Ui.Btn("保存系数", 152, 122, 130, 40));
            co.Controls.Add(Ui.Btn("线性拟合", 294, 122, 160, 40));
            this.Controls.Add(co);

            Panel fit = Ui.Group("拟合曲线", 828, 116, 1082, 520);
            DataGridView g = new DataGridView();
            g.Location = new Point(8, 20); g.Size = new Size(228, 490);
            g.ReadOnly = true; g.AllowUserToAddRows = false; g.RowHeadersVisible = false;
            g.Font = Ui.FS; g.BackgroundColor = Color.White;
            g.Columns.Add("a", "采集值"); g.Columns.Add("b", "实际值");
            g.Columns[0].Width = 108; g.Columns[1].Width = 108;
            System.Collections.Generic.List<double[]> pts = new System.Collections.Generic.List<double[]>();
            for (int i = 0; i < 10; i++)
            {
                double xv = i * 10.0;
                double yv = 1.92 * xv + 3.15;
                g.Rows.Add(xv.ToString("0.000"), yv.ToString("0.000"));
                pts.Add(new double[] { xv, yv });
            }
            fit.Controls.Add(g);
            FitCanvas fc = new FitCanvas();
            fc.Location = new Point(246, 20); fc.Size = new Size(824, 490);
            fc.Points = pts;
            fit.Controls.Add(fc);
            this.Controls.Add(fit);

            Button load = Ui.Btn("加载系数", 1600, 906, 140, 40);
            Button exit = Ui.Btn("退    出", 1762, 906, 140, 40);
            exit.Click += delegate { if (this.FindForm() != null) this.FindForm().Close(); };
            this.Controls.Add(load); this.Controls.Add(exit);
        }

        public void RefreshValues()
        {
            if (VarBus.TotalVersion == lastVersion) return;
            lastVersion = VarBus.TotalVersion;
            Ui.BindTree(this);
        }

        private class FitCanvas : Panel
        {
            public System.Collections.Generic.List<double[]> Points;
            public FitCanvas() { this.Paint += new PaintEventHandler(Draw); }
            private void Draw(object sender, PaintEventArgs e)
            {
                Graphics g = e.Graphics; g.Clear(Color.Black);
                int W = this.Width, H = this.Height;
                using (Pen grid = new Pen(Color.FromArgb(80, 80, 0)))
                {
                    for (int x = 40; x < W - 10; x += 55) g.DrawLine(grid, x, 10, x, H - 30);
                    for (int y = 10; y < H - 30; y += 40) g.DrawLine(grid, 40, y, W - 10, y);
                }
                using (Pen axis = new Pen(Color.Gray))
                {
                    g.DrawLine(axis, 40, H - 30, W - 10, H - 30);
                    g.DrawLine(axis, 40, 10, 40, H - 30);
                }
                if (Points != null && Points.Count > 1)
                {
                    using (Pen p = new Pen(Color.Yellow, 2))
                    {
                        for (int i = 1; i < Points.Count; i++)
                        {
                            float x1 = (float)(40 + Points[i - 1][0] / 100.0 * (W - 50));
                            float y1 = (float)(H - 30 - Points[i - 1][1] / 100.0 * (H - 45));
                            float x2 = (float)(40 + Points[i][0] / 100.0 * (W - 50));
                            float y2 = (float)(H - 30 - Points[i][1] / 100.0 * (H - 45));
                            g.DrawLine(p, x1, y1, x2, y2);
                        }
                    }
                }
            }
        }
    }

    // ============================================================
    // 429通信
    // ============================================================
    public class Comm429FaithfulPanel : Panel
    {
        private long lastVersion = 0;
        private DataGridView grid;
        public Comm429FaithfulPanel() { this.BackColor = Color.FromArgb(242, 242, 242); Build(); }

        private void Build()
        {
            const int W = 1920;
            Ui.TitleBar(this, "429通信", W, 0, true);

            Label a = Ui.Label("发送参数", 8, 52, 150, 18); a.Font = Ui.FB;
            Label b = Ui.Label("接收", 478, 52, 80, 18); b.Font = Ui.FB;
            Label sn = Ui.Label("SN", 1410, 52, 30, 18);
            Label snv = Ui.Label("x00000000", 1440, 52, 120, 18);
            Label ws = Ui.Label("工作状态", 1700, 52, 80, 18);
            Button led = Ui.Led("", 1782, 52, 18, 18);
            this.Controls.Add(a); this.Controls.Add(b); this.Controls.Add(sn); this.Controls.Add(snv);
            this.Controls.Add(ws); this.Controls.Add(led);

            Panel f = Ui.Group("飞机发送给APU的数据", 6, 74, 500, 210);
            string[] fl = { "左发转速(%)", "右发转速(%)", "气压高度(m)", "马赫数", "校准空速(km/h)", "俯仰角(°)" };
            string[] fl2 = { "横滚角(°)", "能源系统气瓶压力(MPa)", "能源系统气瓶气量(%)", "高压空气瓶(左)温度", "大气总温(℃)" };
            for (int i = 0; i < fl.Length; i++)
            {
                f.Controls.Add(Ui.Label(fl[i], 8, 22 + i * 27, 150, 17));
                f.Controls.Add(Ui.Value(fl[i], 162, 22 + i * 27, 78, 21, ""));
            }
            for (int i = 0; i < fl2.Length; i++)
            {
                f.Controls.Add(Ui.Label(fl2[i], 250, 22 + i * 27, 170, 17));
                f.Controls.Add(Ui.Value(fl2[i], 424, 22 + i * 27, 68, 21, ""));
            }
            this.Controls.Add(f);

            Panel s = Ui.Group("飞机状态与APUC故障字", 6, 280, 500, 190);
            string[] sl = { "ARINC429通讯丢失", "ARINC429A通讯丢失", "ARINC429B通讯丢失" };
            for (int i = 0; i < sl.Length; i++)
            {
                s.Controls.Add(Ui.Led("", 10, 24 + i * 32, 22, 24));
                s.Controls.Add(Ui.Label(sl[i], 40, 26 + i * 32, 250, 22));
            }
            s.Controls.Add(Ui.Label("空中|地面", 10, 130, 80, 16));
            s.Controls.Add(Ui.Combo(new string[] { "空中", "地面" }, 10, 150, 120, 24));
            this.Controls.Add(s);

            Panel c = Ui.Group("飞机操作命令字1APUCMD", 6, 476, 500, 106);
            c.Controls.Add(Ui.Led("", 10, 24, 22, 24));
            c.Controls.Add(Ui.Label("引气调节阀", 40, 26, 150, 22));
            c.Controls.Add(Ui.Led("", 10, 60, 22, 24));
            c.Controls.Add(Ui.Label("紧急停车", 40, 62, 150, 22));
            this.Controls.Add(c);

            Panel d = Ui.Group("年/月/日", 6, 588, 150, 96);
            string[] dn = { "年", "月", "日" };
            for (int i = 0; i < 3; i++)
            {
                d.Controls.Add(Ui.Label(dn[i], 10 + i * 45, 20, 18, 16));
                d.Controls.Add(Ui.Value(dn[i], 8 + i * 45, 38, 40, 21, ""));
            }
            this.Controls.Add(d);
            Panel t = Ui.Group("时/分/秒", 164, 588, 142, 96);
            string[] tn = { "时", "分", "秒" };
            for (int i = 0; i < 3; i++)
            {
                t.Controls.Add(Ui.Label(tn[i], 10 + i * 42, 20, 18, 16));
                t.Controls.Add(Ui.Value(tn[i], 8 + i * 42, 38, 36, 21, ""));
            }
            this.Controls.Add(t);

            Panel o = Ui.Group("其他参数", 6, 690, 500, 180);
            o.Controls.Add(Ui.Label("SSD", 10, 22, 60, 16));
            o.Controls.Add(Ui.Combo(new string[] { "ARINC429A", "ARINC429B" }, 10, 40, 150, 24));
            o.Controls.Add(Ui.Label("SSM", 10, 72, 60, 16));
            o.Controls.Add(Ui.Combo(new string[] { "正常", "故障", "无效", "测试" }, 10, 90, 150, 24));
            o.Controls.Add(Ui.Label("校验位", 10, 122, 60, 16));
            o.Controls.Add(Ui.Combo(new string[] { "奇校验", "偶校验", "无" }, 10, 140, 150, 24));
            this.Controls.Add(o);

            Panel card = Ui.Group("板卡参数", 6, 876, 500, 78);
            card.Controls.Add(Ui.Label("发送通道", 8, 20, 70, 16));
            card.Controls.Add(Ui.Value("发送通道", 82, 18, 56, 21, ""));
            card.Controls.Add(Ui.Label("接受通道", 8, 46, 70, 16));
            card.Controls.Add(Ui.Value("接受通道", 82, 44, 56, 21, ""));
            card.Controls.Add(Ui.Label("CardId", 154, 20, 54, 16));
            card.Controls.Add(Ui.Value("CardId", 210, 18, 56, 21, ""));
            this.Controls.Add(card);

            grid = new DataGridView();
            grid.Location = new Point(520, 74); grid.Size = new Size(1390, 880);
            grid.ReadOnly = true; grid.AllowUserToAddRows = false;
            grid.RowHeadersVisible = false; grid.Font = Ui.FS;
            grid.BackgroundColor = Color.White;
            grid.Columns.Add("c0", "协议"); grid.Columns.Add("c1", "标号"); grid.Columns.Add("c2", "信号名称");
            grid.Columns.Add("c3", "SSD"); grid.Columns.Add("c4", "参数值");
            grid.Columns.Add("c5", "单位"); grid.Columns.Add("c6", "SSM");
            grid.Columns[0].Width = 150; grid.Columns[1].Width = 70; grid.Columns[2].Width = 420;
            grid.Columns[3].Width = 100; grid.Columns[4].Width = 120;
            grid.Columns[5].Width = 90; grid.Columns[6].Width = 100;
            foreach (ArincSignal sig in ProtocolRepo.Signals)
                grid.Rows.Add(sig.Protocol, sig.LabelOct, sig.Name, "ARINC", "", sig.Unit, sig.SsmText);
            grid.Tag = "429grid";
            this.Controls.Add(grid);
        }

        public void RefreshValues()
        {
            if (VarBus.TotalVersion == lastVersion) return;
            lastVersion = VarBus.TotalVersion;
            Ui.BindTree(this);
            BindGrid(this);
        }

        private void BindGrid(Control c)
        {
            DataGridView g = c as DataGridView;
            if (g != null && "429grid".Equals(g.Tag))
            {
                int n = Math.Min(g.Rows.Count, ProtocolRepo.Signals.Count);
                for (int i = 0; i < n; i++)
                {
                    ArincSignal s = ProtocolRepo.Signals[i];
                    g.Rows[i].Cells[4].Value = s.Value.ToString("0.0");
                    g.Rows[i].Cells[6].Value = s.SsmText;
                }
                return;
            }
            foreach (Control ch in c.Controls) BindGrid(ch);
        }
    }
}
