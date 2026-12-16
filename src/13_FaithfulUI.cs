using System;
using System.Collections.Generic;
using System.Drawing;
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

        // 字体整体放大一档（原 9/8/9/17），布局坐标保持不变
        public static Font F = new Font("Microsoft YaHei", 10f);
        public static Font FS = new Font("Microsoft YaHei", 9f);
        public static Font FB = new Font("Microsoft YaHei", 10f, FontStyle.Bold);
        public static Font FT = new Font("Microsoft YaHei", 18f, FontStyle.Bold);

        // 配色统一到浅灰蓝背景 + 更干净的边框，控件位置与尺寸不动
        public static Color Bg = Color.FromArgb(241, 244, 249);
        public static readonly Color FpBg = Color.FromArgb(241, 244, 249);
        public static readonly Color FpField = Color.White;
        public static readonly Color FpFrame = Color.FromArgb(176, 186, 200);
        public static readonly Color FpLedOn = Color.FromArgb(23, 163, 74);
        public static readonly Color FpLedOff = Color.FromArgb(150, 160, 172);
        public static Font FV = new Font("宋体", 11f);
        public static Color PanelBg = Color.FromArgb(232, 239, 248);
        public static Color Blue = Color.FromArgb(31, 111, 235);
        public static Color FieldBg = Color.White;
        public static Color LedOn = Color.FromArgb(23, 163, 74);
        public static Color LedOff = Color.FromArgb(170, 176, 186);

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

        // 数值框后缀：优先用设计时设定的量纲（AccessibleDescription），
        // 未设定时回退到全局变量自带的单位；同级标签已写明该单位则不重复显示。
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
                c.Font = new Font(c.Font.FontFamily, (float)(c.Font.Size * fs), c.Font.Style);
            DataGridView dg = c as DataGridView;
            if (dg != null)
                foreach (DataGridViewColumn col in dg.Columns) col.Width = Math.Max(24, (int)(col.Width * fs));
            foreach (Control ch in c.Controls) ScaleOne(ch, fs);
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
}
