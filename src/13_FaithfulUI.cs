using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ProductCtrl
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

        // 字体按「像素」定义（与综合台软件 Common\Look.cs 同规范）：
        // 面板本身按 1:1 像素设计，不再做 pt→px 放大，避免行高超过控件高度造成压字。
        // 字号整体上提一档（13→16），配套行高/构件高度同步放大，保证 1920×1080 下可读。
        public static float FontScale = 1.0f;
        public static Font F = new Font("Microsoft YaHei", 16f * FontScale, FontStyle.Regular, GraphicsUnit.Pixel);
        public static Font FS = new Font("Microsoft YaHei", 15f * FontScale, FontStyle.Regular, GraphicsUnit.Pixel);
        public static Font FB = new Font("Microsoft YaHei", 16f * FontScale, FontStyle.Bold, GraphicsUnit.Pixel);
        public static Font FT = new Font("Microsoft YaHei", 26f * FontScale, FontStyle.Bold, GraphicsUnit.Pixel);
        public static Font FV = new Font("Microsoft YaHei", 16f * FontScale, FontStyle.Regular, GraphicsUnit.Pixel);

        // 统一行高（像素）：单行文字 ≥22 才不会被 YaHei 16px 的行高裁掉
        public const int LabelH = 22;      // 单行标签
        public const int ValueH = 24;      // 凹陷数值框
        public const int HeadH = 28;       // 表头条
        public const int TitleH = 48;      // 标题条
        public const int TabH = 30;        // 页签高

        // ===== LabVIEW 经典灰配色（同综合台软件 Look.cs / Lv.cs） =====
        public static readonly Color Face = Color.FromArgb(224, 224, 224);      // 面板 / 卡片底
        public static readonly Color Hi = Color.FromArgb(255, 255, 255);        // 凸起高光
        public static readonly Color Sh = Color.FromArgb(140, 140, 140);        // 边框 / 阴影
        public static readonly Color Sh2 = Color.FromArgb(180, 180, 180);       // 次阴影
        public static readonly Color Head = Color.FromArgb(236, 236, 236);      // 表头条
        public static readonly Color TitleA = Color.FromArgb(250, 250, 250);    // 标题条渐变上
        public static readonly Color TitleB = Color.FromArgb(212, 212, 212);    // 标题条渐变下
        public static readonly Color Line = Color.FromArgb(200, 200, 200);      // 普通分隔线
        public static readonly Color Text = Color.FromArgb(26, 26, 26);         // 正文
        public static readonly Color Sub = Color.FromArgb(90, 106, 122);        // 次要文字
        public static readonly Color Nav = Color.FromArgb(0, 60, 140);          // 深蓝强调
        public static readonly Color Ok = Color.FromArgb(0, 138, 0);
        public static readonly Color Warn = Color.FromArgb(200, 120, 0);
        public static readonly Color Err = Color.FromArgb(200, 40, 40);

        public static Color Bg = Face;
        public static readonly Color FpBg = Face;
        public static readonly Color FpField = Color.White;
        public static readonly Color FpFrame = Sh;
        public static readonly Color FpLedOn = Ok;
        public static readonly Color FpLedOff = Color.FromArgb(200, 202, 205);
        public static Color PanelBg = Face;
        public static Color Blue = Nav;
        public static Color FieldBg = Color.White;
        public static Color LedOn = Ok;
        public static Color LedOff = Color.FromArgb(200, 202, 205);
        public static readonly Color PaletteBlue = Color.FromArgb(30, 111, 235);

        public static readonly List<string> ValueKeys = new List<string>();
        public static readonly List<string> LedKeys = new List<string>();

        // ---------------- LabVIEW 经典 3D 构件 ----------------
        // 凸起边框：上左高光 + 下右阴影
        public static void Etch(Graphics g, int w, int h)
        {
            using (Pen p = new Pen(Hi))
            {
                g.DrawLine(p, 0, 0, w - 2, 0);
                g.DrawLine(p, 0, 0, 0, h - 2);
            }
            using (Pen p = new Pen(Color.FromArgb(246, 246, 246)))
            {
                g.DrawLine(p, 1, 1, w - 3, 1);
                g.DrawLine(p, 1, 1, 1, h - 3);
            }
            using (Pen p = new Pen(Sh))
            {
                g.DrawLine(p, 1, h - 1, w - 1, h - 1);
                g.DrawLine(p, w - 1, 1, w - 1, h - 1);
            }
            using (Pen p = new Pen(Sh2))
            {
                g.DrawLine(p, 2, h - 2, w - 2, h - 2);
                g.DrawLine(p, w - 2, 2, w - 2, h - 2);
            }
        }

        // 凸起面板
        public static Panel Raised(Control parent, int x, int y, int w, int h)
        {
            Panel p = new Panel();
            p.Location = new Point(x, y); p.Size = new Size(w, h);
            p.BackColor = Face;
            p.Paint += delegate(object s, PaintEventArgs e)
            {
                Control c = (Control)s;
                Etch(e.Graphics, c.Width, c.Height);
            };
            parent.Controls.Add(p);
            return p;
        }

        // 凹陷容器（图表 / 表格外框）
        public static Panel Sunken(Control parent, int x, int y, int w, int h, Color back)
        {
            Panel p = new Panel();
            p.Location = new Point(x, y); p.Size = new Size(w, h);
            p.BackColor = back;
            p.Paint += delegate(object s, PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                Control c = (Control)s;
                int w2 = c.Width, h2 = c.Height;
                if (w2 < 4 || h2 < 4) return;
                using (Pen a = new Pen(Sh))
                {
                    g.DrawLine(a, 0, 0, w2 - 1, 0);
                    g.DrawLine(a, 0, 0, 0, h2 - 1);
                }
                using (Pen d = new Pen(Sh2))
                {
                    g.DrawLine(d, 1, 1, w2 - 2, 1);
                    g.DrawLine(d, 1, 1, 1, h2 - 2);
                }
                using (Pen b = new Pen(Hi))
                {
                    g.DrawLine(b, 1, h2 - 1, w2 - 1, h2 - 1);
                    g.DrawLine(b, w2 - 1, 1, w2 - 1, h2 - 1);
                }
            };
            parent.Controls.Add(p);
            return p;
        }

        // 表头条：HeadH 渐变 + 深蓝粗体标题 + 右侧计数（Tag 指向右侧 Label）
        public static Panel HeadBar(Control parent, string title, string right, int x, int y, int w)
        {
            Panel p = new Panel();
            p.Location = new Point(x, y); p.Size = new Size(w, HeadH);
            p.BackColor = Head;
            p.Paint += delegate(object s, PaintEventArgs e)
            {
                Control c = (Control)s;
                if (c.Width < 2 || c.Height < 2) return;
                using (LinearGradientBrush b = new LinearGradientBrush(
                    new Rectangle(0, 0, c.Width, c.Height), TitleA, TitleB, LinearGradientMode.Vertical))
                    e.Graphics.FillRectangle(b, 0, 0, c.Width, c.Height);
                using (Pen pen = new Pen(Sh2)) e.Graphics.DrawLine(pen, 0, c.Height - 1, c.Width, c.Height - 1);
            };
            Label l = new Label();
            l.Text = title; l.Font = FB; l.ForeColor = Nav;
            l.Location = new Point(7, 0); l.Size = new Size(w - 110, HeadH);
            l.TextAlign = ContentAlignment.MiddleLeft; l.BackColor = Color.Transparent;
            l.UseCompatibleTextRendering = false;
            p.Controls.Add(l);
            Label r = new Label();
            r.Text = right; r.Font = FS; r.ForeColor = Sub;
            r.Location = new Point(w - 104, 0); r.Size = new Size(96, HeadH);
            r.TextAlign = ContentAlignment.MiddleRight; r.BackColor = Color.Transparent;
            r.UseCompatibleTextRendering = false;
            p.Controls.Add(r);
            p.Tag = r;
            parent.Controls.Add(p);
            return p;
        }

        // 标题条（经典灰渐变 + 深蓝字，不再用整块蓝色）
        public static Panel TitleBar(Control parent, string text, int w, int y, bool center)
        {
            Panel p = new Panel();
            p.Location = new Point(0, y); p.Size = new Size(w, TitleH);
            p.BackColor = Head;
            p.Paint += delegate(object s, PaintEventArgs e)
            {
                Control c = (Control)s;
                using (LinearGradientBrush b = new LinearGradientBrush(
                    new Rectangle(0, 0, Math.Max(2, c.Width), Math.Max(2, c.Height)),
                    TitleA, TitleB, LinearGradientMode.Vertical))
                    e.Graphics.FillRectangle(b, 0, 0, c.Width, c.Height);
                using (Pen pen = new Pen(Sh2)) e.Graphics.DrawLine(pen, 0, c.Height - 1, c.Width, c.Height - 1);
            };
            Label l = new Label();
            l.Text = text; l.Font = FT; l.ForeColor = Nav;
            l.Size = new Size(w, TitleH);
            l.TextAlign = center ? ContentAlignment.MiddleCenter : ContentAlignment.MiddleLeft;
            if (!center) l.Padding = new Padding(14, 0, 0, 0);
            l.BackColor = Color.Transparent;
            l.UseCompatibleTextRendering = false;
            p.Controls.Add(l);
            parent.Controls.Add(p);
            return p;
        }

        public static Panel TabStrip(Control parent, string[] tabs, int w, int y)
        {
            Panel p = new Panel();
            p.Location = new Point(0, y); p.Size = new Size(w, TabH + 6);
            p.BackColor = Face;
            int x = 6;
            for (int i = 0; i < tabs.Length; i++)
            {
                Button b = new Button();
                b.Text = tabs[i];
                b.Font = F;
                b.FlatStyle = FlatStyle.Flat;
                b.FlatAppearance.BorderColor = Sh;
                b.BackColor = i == 0 ? Face : Head;
                b.ForeColor = i == 0 ? Nav : Sub;
                b.Size = new Size(148, TabH);
                b.Location = new Point(x, 2);
                b.UseVisualStyleBackColor = false;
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
            g.BackColor = Face;
            g.Paint += delegate(object s, PaintEventArgs e)
            {
                Control c = (Control)s;
                using (Pen pen = new Pen(Sh)) e.Graphics.DrawRectangle(pen, 0, 0, c.Width - 1, c.Height - 1);
            };
            if (text != null && text.Length > 0)
            {
                Label t = new Label();
                t.Text = text; t.Font = FB; t.ForeColor = Nav;
                t.Location = new Point(8, 1); t.Size = new Size(w - 16, LabelH);
                t.BackColor = Face;
                t.UseCompatibleTextRendering = false;
                g.Controls.Add(t);
            }
            return g;
        }

        public static Label Label(string text, int x, int y, int w, int h)
        {
            if (h < LabelH) h = LabelH;
            Label l = new Label();
            l.Text = text;
            l.Location = new Point(x, y); l.Size = new Size(w, h);
            l.Font = F; l.BackColor = Color.Transparent; l.ForeColor = Text;
            l.TextAlign = ContentAlignment.MiddleLeft;
            // 用 GDI 原生绘制：GDI+ 在 22px 高里放不下 16px 微软雅黑的行高，字头会被切掉
            l.UseCompatibleTextRendering = false;
            return l;
        }

        public static Label Value(string key, int x, int y, int w, int h, string suffix)
        {
            if (h < ValueH) h = ValueH;
            if (!ValueKeys.Contains(key)) ValueKeys.Add(key);
            Label l = new Label();
            l.Name = "V_" + key;
            l.Text = suffix == null ? "" : suffix;
            l.Location = new Point(x, y); l.Size = new Size(w, h);
            l.Font = FV;
            l.BackColor = FieldBg;
            l.ForeColor = Text;
            l.BorderStyle = BorderStyle.Fixed3D;   // LabVIEW 凹陷数值框
            l.TextAlign = ContentAlignment.MiddleRight;
            l.Padding = new Padding(0, 0, 4, 0);
            l.UseCompatibleTextRendering = false;
            l.Tag = key;
            l.AccessibleDescription = suffix == null ? "" : suffix;
            return l;
        }

        public static Button Led(string text, int x, int y, int w, int h)
        {
            if (h < 16) h = 16;
            LedButton c = new LedButton();
            c.Text = text;
            c.Location = new Point(x, y); c.Size = new Size(w, h);
            c.Font = FS;
            c.BackColor = LedOff;
            c.ForeColor = Text;
            c.TextAlign = ContentAlignment.MiddleLeft;
            c.UseCompatibleTextRendering = false;
            c.UseVisualStyleBackColor = false;
            c.Enabled = true;
            c.TabStop = false;
            c.Tag = text;
            if (!LedKeys.Contains(text)) LedKeys.Add(text);
            return c;
        }

        // 布尔量统一走这里：兼容老代码直接改 BackColor 的写法（等于 LedOn 即点亮）
        public static void SetLed(Control c, bool on)
        {
            LedButton led = c as LedButton;
            if (led != null) { led.On = on; return; }
            if (c != null) c.BackColor = on ? LedOn : LedOff;
        }

        public static Button Btn(string text, int x, int y, int w, int h)
        {
            Button b = new Button();
            b.Text = text;
            b.Location = new Point(x, y); b.Size = new Size(w, h);
            b.Font = F;
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 1;
            b.FlatAppearance.BorderColor = Sh;
            b.BackColor = Color.FromArgb(233, 233, 233);
            b.ForeColor = Text;
            b.UseVisualStyleBackColor = false;
            b.Cursor = Cursors.Hand;
            return b;
        }

        public static TextBox Txt(int x, int y, int w, int h)
        {
            TextBox t = new TextBox();
            t.Location = new Point(x, y); t.Size = new Size(w, h); t.Font = FS;
            t.BorderStyle = BorderStyle.Fixed3D;
            t.Multiline = true; t.ScrollBars = ScrollBars.Vertical;
            return t;
        }

        public static ComboBox Combo(string[] items, int x, int y, int w, int h)
        {
            ComboBox c = new ComboBox();
            c.Location = new Point(x, y); c.Size = new Size(w, h); c.Font = FS;
            c.BackColor = Color.White;
            c.ForeColor = Text;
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
                // 「协议版本」框：实时/仿真统一显示当前实际载入的版本名称。
                // 以前仿真靠 SimEngine 填 "2019 / 2034"、实时则落空显示 0.00，
                // 都与原工程 6 个协议版本按钮不符；这里直接按版本键从规则表取名。
                if (k == "协议版本")
                {
                    // 版本名较长（控制器-1A（090）版本协议 / 2034全电台（2034新版））：
                    // 按值框宽度自动缩小字号，避免文字被截断；短名恢复设计字号
                    string pv = CommHub.ProtocolVersionDisplayName();
                    if (l.Text != pv)
                    {
                        l.Text = pv;
                        FitLabelFont(l, pv);
                    }
                    return;
                }
                object raw = VarBus.Get(k);
                if (raw is double)
                {
                    // 试验时间按 HH:MM:SS 显示（原界面是计时器，不是秒数小数）
                    if (k == "试验时间")
                    {
                        double sec = (double)raw;
                        if (sec < 0) sec = 0;
                        l.Text = TimeSpan.FromSeconds(sec).ToString("hh\\:mm\\:ss");
                        return;
                    }
                    l.Text = ((double)raw).ToString("0.00") + Suffix(l, k);
                }
                else if (raw is int)
                    l.Text = ((int)raw).ToString() + Suffix(l, k);
                else if (raw == null && !App.SimulateMode && l.BorderStyle == BorderStyle.Fixed3D)
                {
                    // 实时采集模式且该数值框从未收到真实数据 → 显示 0.00，而不是留空或沿用假数据
                    l.Text = "0.00" + Suffix(l, k);
                }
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
                if (VarBus.TryGetBool(k, out on))
                {
                    b.BackColor = on ? LedOn : LedOff;
                    b.ForeColor = on ? Color.White : Text;
                }
            }
        }

        // 固定宽度标签的长文本自适应：按控件可用宽度逐级缩小字号（最小 7），
        // 设计字号记在 AccessibleName（前缀 \u0002），文本变短时恢复原字号
        private static void FitLabelFont(Label l, string text)
        {
            if (l == null) return;
            Font f = l.Font;
            string mark = l.AccessibleName;
            float orig;
            if (mark != null && mark.Length > 1 && mark[0] == '\u0002')
            {
                if (!float.TryParse(mark.Substring(1), System.Globalization.NumberStyles.Any,
                        System.Globalization.CultureInfo.InvariantCulture, out orig) || orig <= 0f)
                    orig = f.Size;
            }
            else
            {
                orig = f.Size;
                l.AccessibleName = "\u0002" + orig.ToString(System.Globalization.CultureInfo.InvariantCulture);
            }
            if (text == null) text = "";
            int avail = l.ClientSize.Width - 6;
            if (avail < 20) avail = l.Width - 6;
            if (avail < 20) return;
            float size = orig;
            while (size > 7f)
            {
                bool fit;
                using (Font tf = new Font(f.FontFamily, size, f.Style, f.Unit))
                    fit = TextRenderer.MeasureText(text, tf).Width <= avail;
                if (fit) break;
                size -= 0.5f;
            }
            if (Math.Abs(l.Font.Size - size) > 0.01f || l.Font.Unit != f.Unit)
                l.Font = new Font(f.FontFamily, size, f.Style, f.Unit);
        }

        // 数值框后缀：优先用设计时设定的量纲（AccessibleDescription），        // 未设定时回退到全局变量自带的单位；同级标签已写明该单位则不重复显示。
        // 结果缓存在 AccessibleName（前缀 \u0001 标记已计算），避免每帧重复遍历。
        private static string Suffix(Label l, string key)
        {
            if (!string.IsNullOrEmpty(l.AccessibleDescription)) return l.AccessibleDescription;
            string cached = l.AccessibleName;
            if (cached != null && cached.Length > 0 && cached[0] == '\u0001')
                return cached.Substring(1);

            string u = VarBus.UnitOf(key);
            string res = (u == null || u == "/" || u == "无") ? "" : u;
            if (res.Length > 0 && SiblingHasUnit(l, res)) res = "";
            // 字母单位（Bar / kPa / mA …）前面留一个空格，避免和数值粘成「310.00Bar」
            else if (res.Length > 1 && res[0] < 128 && char.IsLetter(res[0])) res = " " + res;
            l.AccessibleName = "\u0001" + res;
            return res;
        }

        private static bool SiblingHasUnit(Label l, string unit)
        {
            if (l.Parent == null) return false;
            foreach (Control c in l.Parent.Controls)
            {
                Label s = c as Label;
                if (s == null || s == l || s.Text == null) continue;
                if (s.Text.IndexOf(unit, StringComparison.Ordinal) >= 0) return true;
            }
            return false;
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

        // 铺满窗口：横纵各自缩放（避免等比缩放后右侧/下方留大片空白），
        // 字号取较小的一档，文字不会被拉长压扁
        public static void FitStretch(Control root, double designW, double designH, double targetW, double targetH)
        {
            if (designW <= 0 || designH <= 0 || targetW <= 0 || targetH <= 0) return;
            double sx = targetW / designW;
            double sy = targetH / designH;
            double fs = Math.Min(sx, sy);
            foreach (Control c in root.Controls) FitOne(c, sx, sy, fs);
        }

        // 按统一比例缩放整块面板（保持原前面板比例；放大用于小面板填充窗口）
        public static void Scale(Control root, double fs)
        {
            if (Math.Abs(fs - 1.0) < 0.001) return;
            foreach (Control c in root.Controls) ScaleOne(c, fs);
        }
        private static void ScaleOne(Control c, double fs)
        {
            c.Location = new Point((int)Math.Round(c.Left * fs), (int)Math.Round(c.Top * fs));
            c.Size = new Size(Math.Max(2, (int)Math.Round(c.Width * fs)), Math.Max(2, (int)Math.Round(c.Height * fs)));
            if (c.Font != null && c.Font.Size > 5f)
                c.Font = new Font(c.Font.FontFamily, (float)(c.Font.Size * fs), c.Font.Style, c.Font.Unit);
            FitTabItem(c);
            DataGridView dg = c as DataGridView;
            if (dg != null) ScaleGrid(dg, fs);
            foreach (Control ch in c.Controls) ScaleOne(ch, fs);
        }

        // 表格随字体缩放：字体变大时行高/表头高必须同步放大，否则文字上下被裁掉；列宽交给 Fill/已有逻辑
        private static void ScaleGrid(DataGridView dg, double fs)
        {
            if (dg == null || Math.Abs(fs - 1.0) < 0.001) return;
            try
            {
                if (dg.RowTemplate.Height > 0)
                    dg.RowTemplate.Height = Math.Max(16, (int)Math.Round(dg.RowTemplate.Height * fs));
                if (dg.ColumnHeadersHeightSizeMode == DataGridViewColumnHeadersHeightSizeMode.DisableResizing)
                    dg.ColumnHeadersHeight = Math.Max(18, (int)Math.Round(dg.ColumnHeadersHeight * fs));
                for (int i = 0; i < dg.Rows.Count; i++)
                {
                    int h = Math.Max(16, (int)Math.Round(dg.Rows[i].Height * fs));
                    dg.Rows[i].Height = h;
                }
            }
            catch { }
        }

        // 缩放后选项卡变窄：页签固定宽度不跟着缩就会溢出成滚动箭头，这里按新宽度收一档
        private static void FitTabItem(Control c)
        {
            TabControl tc = c as TabControl;
            if (tc == null || tc.TabPages.Count == 0) return;
            int fitW = tc.Width / tc.TabPages.Count - 4;
            if (fitW >= 40 && fitW < tc.ItemSize.Width)
                tc.ItemSize = new Size(fitW, tc.ItemSize.Height);
        }

        private static void FitOne(Control c, double sx, double sy, double fs)
        {
            // 429 下发面板自带行式布局与 AutoScroll，按父容器客户区自适应铺满（不参与整体缩放）
            if (c is Aircraft429SendPanel) return;
            c.Location = new Point((int)(c.Left * sx), (int)(c.Top * sy));
            c.Size = new Size((int)(c.Width * sx), (int)(c.Height * sy));
            if (c.Font != null)
                c.Font = new Font(c.Font.FontFamily, (float)(c.Font.Size * fs), c.Font.Style, c.Font.Unit);
            FitTabItem(c);
            DataGridView dg = c as DataGridView;
            if (dg != null)
            {
                foreach (DataGridViewColumn col in dg.Columns) col.Width = (int)(col.Width * sx);
                ScaleGrid(dg, fs);
            }
            foreach (Control ch in c.Controls) FitOne(ch, sx, sy, fs);
        }
    }

    // ============================================================
    // LabVIEW 风格单选框组：凹陷外框 + 圆形指示（选中实心绿、未选中空心）
    //   点名称或圆点都能切换，互斥
    // ============================================================
    internal sealed class RadioCluster : Panel
    {
        private readonly string[] texts;
        private readonly int itemW;
        private int sel;

        public RadioCluster(string[] texts, int itemW, int sel)
        {
            this.texts = texts;
            this.itemW = itemW;
            this.sel = sel;
            BackColor = Color.FromArgb(246, 246, 246);
            SetStyle(ControlStyles.ResizeRedraw | ControlStyles.OptimizedDoubleBuffer
                   | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);
            for (int i = 0; i < texts.Length; i++)
            {
                int idx = i;
                Label l = new Label();
                l.Text = texts[i];
                l.Font = Ui.F;
                l.ForeColor = Ui.Text;
                l.BackColor = Color.Transparent;
                l.TextAlign = ContentAlignment.MiddleLeft;
                l.Cursor = Cursors.Hand;
                l.Click += delegate { Select(idx); };
                Controls.Add(l);
            }
        }

        public int Selected { get { return sel; } }

        public void Select(int i)
        {
            if (i < 0 || i >= texts.Length || sel == i) return;
            sel = i;
            Invalidate();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            for (int i = 0; i < Controls.Count; i++)
                Controls[i].SetBounds(6 + i * itemW + 24, 1, itemW - 26, Height - 2);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            // 凹陷框：左上阴影、右下高光
            using (Pen p = new Pen(Ui.Sh)) g.DrawLine(p, 0, 0, Width - 1, 0);
            using (Pen p = new Pen(Ui.Sh)) g.DrawLine(p, 0, 0, 0, Height - 1);
            using (Pen p = new Pen(Color.White)) g.DrawLine(p, 1, Height - 1, Width - 1, Height - 1);
            using (Pen p = new Pen(Color.White)) g.DrawLine(p, Width - 1, 1, Width - 1, Height - 1);

            System.Drawing.Drawing2D.SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            for (int i = 0; i < texts.Length; i++)
            {
                int cx = 6 + i * itemW + 8;
                int cy = Height / 2;
                int r = 7;
                bool on = (i == sel);
                using (SolidBrush b = new SolidBrush(Color.White))
                    g.FillEllipse(b, cx - r, cy - r, r * 2, r * 2);
                using (Pen p = new Pen(on ? Ui.Ok : Color.FromArgb(120, 120, 120), on ? 2f : 1.4f))
                    g.DrawEllipse(p, cx - r, cy - r, r * 2, r * 2);
                if (on)
                    using (SolidBrush b = new SolidBrush(Ui.Ok))
                        g.FillEllipse(b, cx - 4, cy - 4, 8, 8);
            }
            g.SmoothingMode = old;
        }
    }

    // ============================================================
    // LabVIEW 风格布尔指示灯：凹陷方灯 + 绿/灰渐变，文字排在灯右侧
    // 老代码直接给 BackColor 赋 LedOn/LedOff 也能生效（见 OnPaint 的 lit 判定）
    // ============================================================
    internal sealed class LedButton : Button
    {
        private bool on;
        public bool On
        {
            get { return on; }
            set { if (on == value) return; on = value; Invalidate(); }
        }

        // 命令类布尔（发送 / 退出）：画成 LabVIEW 凸起按钮，不当灯用
        public bool KeyButton;

        // 圆形灯：布尔型状态位/命令位统一用圆形，绿=选中、灰=未选中
        public bool Round = true;

        public LedButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
                   | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            UseVisualStyleBackColor = false;
            Cursor = Cursors.Default;
            TabStop = false;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Rectangle r = ClientRectangle;
            bool lit = on || BackColor == Ui.LedOn || BackColor == Ui.FpLedOn;

            if (KeyButton)
            {
                // 凸起按钮：灰底 + 上左高光 / 下右阴影 + 居中文字
                bool down = MouseButtons != MouseButtons.None;
                using (SolidBrush b = new SolidBrush(down ? Color.FromArgb(214, 214, 214) : Ui.Face))
                    g.FillRectangle(b, r);
                Ui.Etch(g, r.Width, r.Height);
                Rectangle tr2 = new Rectangle(2, 1, r.Width - 4, r.Height - 3);
                TextRenderer.DrawText(g, Text, Font, tr2, Ui.Text,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
                    | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                return;
            }

            // 背景：平时与面板同色；按下时略深，保持“按钮”手感
            Color bg = MouseButtons != MouseButtons.None ? Color.FromArgb(206, 206, 206) : Ui.Face;
            using (SolidBrush b = new SolidBrush(bg)) g.FillRectangle(b, r);

            bool hasText = !string.IsNullOrEmpty(Text);
            int side = hasText ? Math.Min(r.Height - 10, 18) : Math.Min(r.Width, r.Height) - 4;
            if (side < 6) side = Math.Max(4, Math.Min(r.Width, r.Height) - 2);
            int lx = hasText ? 4 : (r.Width - side) / 2;
            int ly = (r.Height - side) / 2;

            DrawLamp(g, lx, ly, side, lit, Round);

            if (hasText)
            {
                Rectangle tr = new Rectangle(lx + side + 6, 0, r.Width - (lx + side + 8), r.Height);
                if (tr.Width > 4)
                {
                    TextRenderer.DrawText(g, Text, Font, tr, Ui.Text,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter
                        | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                }
            }
        }

        // 凹陷外框 + 对角渐变灯芯 + 点亮时左上高光
        private static void DrawLamp(Graphics g, int x, int y, int side, bool lit, bool round)
        {
            if (side < 6) return;
            int w = side, h = side;
            Color c1 = lit ? Color.FromArgb(130, 240, 130) : Color.FromArgb(214, 216, 214);
            Color c2 = lit ? Color.FromArgb(0, 128, 0) : Color.FromArgb(158, 162, 160);

            // 圆形灯：绿=选中、灰=未选中，同心渐变 + 左上高光点（不画投影）
            if (round)
            {
                System.Drawing.Drawing2D.SmoothingMode old = g.SmoothingMode;
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                using (System.Drawing.Drawing2D.LinearGradientBrush b =
                    new System.Drawing.Drawing2D.LinearGradientBrush(
                        new Rectangle(x, y, w, h), c1, c2,
                        System.Drawing.Drawing2D.LinearGradientMode.ForwardDiagonal))
                    g.FillEllipse(b, x, y, w, h);
                using (Pen p = new Pen(Color.FromArgb(85, 85, 85))) g.DrawEllipse(p, x, y, w - 1, h - 1);
                if (lit)
                {
                    using (SolidBrush gb = new SolidBrush(Color.FromArgb(210, 255, 255, 255)))
                        g.FillEllipse(gb, x + side / 4, y + side / 5,
                            Math.Max(2, side / 4), Math.Max(2, side / 4));
                }
                g.SmoothingMode = old;
                return;
            }

            // 阴影（右下）
            using (SolidBrush sb = new SolidBrush(Color.FromArgb(120, 120, 120)))
                g.FillRectangle(sb, x + 1, y + 1, w, h);
            // 高光（左上）
            using (SolidBrush hb = new SolidBrush(Color.White))
                g.FillRectangle(hb, x - 1 <= 0 ? 0 : x - 1, y - 1 <= 0 ? 0 : y - 1, w, h);

            using (System.Drawing.Drawing2D.LinearGradientBrush b =
                new System.Drawing.Drawing2D.LinearGradientBrush(
                    new Rectangle(x, y, w, h), c1, c2,
                    System.Drawing.Drawing2D.LinearGradientMode.ForwardDiagonal))
                g.FillRectangle(b, x, y, w, h);
            using (Pen p = new Pen(Color.FromArgb(90, 90, 90))) g.DrawRectangle(p, x, y, w - 1, h - 1);
            if (lit)
            {
                using (SolidBrush gb = new SolidBrush(Color.FromArgb(220, 255, 255, 255)))
                    g.FillRectangle(gb, x + 2, y + 2, Math.Max(2, w / 3), Math.Max(2, h / 4));
            }
        }
    }
}
