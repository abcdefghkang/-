using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace ProductCtrl
{

    // ============================================================
    // 前面板几何单元（直接从 LabVIEW *.vi 的 FPHb 提取）
    // ============================================================
    internal sealed class FpItem
    {
        public string Cls;
        public string Label;
        public int X, Y, W, H;
        public FpItem(string cls, string label, int x, int y, int w, int h)
        {
            Cls = cls; Label = label; X = x; Y = y; W = w; H = h;
        }
        public override string ToString()
        {
            return Cls + "|" + Label + "|" + X + "|" + Y + "|" + W + "|" + H;
        }
    }

    // ============================================================
    // 按原 LabVIEW 前面板几何绘制控件
    // ============================================================
    internal static class Fp
    {
        public static Color Bg = Ui.FpBg;
        private static readonly Dictionary<string, Panel> XPanels = new Dictionary<string, Panel>();

        public static void ClearRegistries()
        {
            XPanels.Clear();
        }

        // 前面板背景（原 VI 用图片做底：总线界面为蓝色渐变，监控界面为淡紫）
        public static void Gradient(Control c, Color top, Color bottom)
        {
            c.Paint += delegate(object s, PaintEventArgs e)
            {
                Control ctl = (Control)s;
                Rectangle r = ctl.ClientRectangle;
                if (r.Width <= 0 || r.Height <= 0) return;
                using (System.Drawing.Drawing2D.LinearGradientBrush br =
                    new System.Drawing.Drawing2D.LinearGradientBrush(r, top, bottom,
                        System.Drawing.Drawing2D.LinearGradientMode.Vertical))
                {
                    e.Graphics.FillRectangle(br, r);
                }
            };
        }

        public static void Title(Control c, string text, float size, int y, Color color)
        {
            if (size > 18f) size = 18f;   // 原版面 20pt 起的大标题收敛到 18px，避免笨重
            c.Paint += delegate(object s, PaintEventArgs e)
            {
                Control ctl = (Control)s;
                using (Font f = new Font("Microsoft YaHei", size, FontStyle.Bold, GraphicsUnit.Pixel))
                using (Brush br = new SolidBrush(color))
                {
                    SizeF sz = e.Graphics.MeasureString(text, f);
                    e.Graphics.DrawString(text, f, br, (ctl.Width - sz.Width) / 2f, y);
                }
            };
        }

        // 选项卡：LabVIEW 经典灰页签（选中页与面板同色、深蓝字）
        // 页宽是等分的，字号按最长的页名反算，避免出现「RIU4B_命令与...」截断
        public static void StyleTabs(TabControl tabs, int itemW, int itemH)
        {
            float tabFont = 16f;
            for (; tabFont > 12f; tabFont -= 0.5f)
            {
                using (Font f = new Font("Microsoft YaHei", tabFont, FontStyle.Bold, GraphicsUnit.Pixel))
                {
                    bool fit = true;
                    foreach (TabPage pg in tabs.TabPages)
                        if (TextRenderer.MeasureText(pg.Text, f).Width > itemW - 12) { fit = false; break; }
                    if (fit) break;
                }
            }
            tabs.DrawMode = TabDrawMode.OwnerDrawFixed;
            tabs.Multiline = false;
            tabs.ItemSize = new Size(itemW, itemH);
            tabs.SizeMode = TabSizeMode.Fixed;
            tabs.Padding = new Point(0, 0);
            tabs.DrawItem += delegate(object s, DrawItemEventArgs e)
            {
                TabControl tc = (TabControl)s;
                if (e.Index < 0 || e.Index >= tc.TabPages.Count) return;
                bool sel = (tc.SelectedIndex == e.Index);
                Rectangle r = e.Bounds;
                using (SolidBrush b = new SolidBrush(sel ? Ui.Face : Ui.Head))
                    e.Graphics.FillRectangle(b, r);
                using (Pen p = new Pen(sel ? Ui.Sh : Ui.Sh2))
                    e.Graphics.DrawRectangle(p, r.Left, r.Top, r.Width - 1, r.Height - 1);
                if (sel)
                    using (Pen p = new Pen(Ui.Hi))
                        e.Graphics.DrawLine(p, r.Left + 1, r.Top + 1, r.Right - 2, r.Top + 1);
                string t = tc.TabPages[e.Index].Text;
                using (Font f = new Font("Microsoft YaHei", tabFont, sel ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel))
                using (SolidBrush tb = new SolidBrush(sel ? Ui.Nav : Ui.Sub))
                using (StringFormat sf = new StringFormat())
                {
                    sf.Alignment = StringAlignment.Center;
                    sf.LineAlignment = StringAlignment.Center;
                    sf.Trimming = StringTrimming.EllipsisCharacter;
                    sf.FormatFlags = StringFormatFlags.NoWrap;
                    e.Graphics.DrawString(t, f, tb, r, sf);
                }
            };
        }

        public static Panel GetX(string label)
        {
            Panel p;
            return (label != null && XPanels.TryGetValue(label, out p)) ? p : null;
        }

        /// <summary>解析 "cls|label|x|y|w|h;..." 形式的面板描述</summary>
        public static FpItem[] Parse(string spec)
        {
            List<FpItem> list = new List<FpItem>();
            if (spec == null) return list.ToArray();
            string[] rows = spec.Split(new char[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < rows.Length; i++)
            {
                string[] f = rows[i].Trim().Split('|');
                if (f.Length < 6) continue;
                list.Add(new FpItem(f[0], f[1], I(f[2]), I(f[3]), I(f[4]), I(f[5])));
            }
            return list.ToArray();
        }

        private static int I(string s)
        {
            int v;
            return int.TryParse(s.Trim(), out v) ? v : 0;
        }

        /// <summary>按几何数据渲染到宿主控件，dx/dy 为整体平移</summary>
        public static void Render(Control host, int dx, int dy, string spec)
        {
            FpItem[] items = Parse(spec);
            for (int i = 0; i < items.Length; i++)
            {
                FpItem it = items[i];
                it.X += dx; it.Y += dy;
                Control c = Make(it);
                if (c != null) host.Controls.Add(c);
            }
        }

        public static void Render(Control host, string spec)
        {
            Render(host, 0, 0, spec);
        }

        /// <summary>创建单个控件（原样像素尺寸）</summary>
        public static Control Make(FpItem it)
        {
            string cls = it.Cls;
            // 原 VI 内部的辅助字符串控件（未被使用）不显示，避免出现无意义小框
            if ((cls == "stdString") && it.Label != null &&
                (it.Label.StartsWith("字符串") || it.Label.StartsWith("AITag") || it.Label.StartsWith("AOTag")))
                return null;
            Control c;
            if (cls == "stdNum") return Num(it, false);
            if (cls == "stdString") return Num(it, true);
            if (cls == "stdBool") return Led(it);
            if (cls == "stdClust" || cls == "stdCluster") return Frame(it);
            if (cls == "stdRing") return Ring(it);
            if (cls == "radioClust" || cls == "radioCluster") return RadioFrame(it);
            if (cls == "indArr") return TextArr(it);
            if (cls == "xControl") return XCtl(it);
            if (cls == "stdGraph") return Graph(it);
            if (cls == "tableControl") return Table(it);
            if (cls == "listbox") return ListBoxCtl(it);
            if (cls == "stdSlide") return Slide(it);
            if (cls == "stdCont") { c = new Panel(); Place(c, it); return c; }
            c = Frame(it);
            return c;
        }

        private static void Place(Control c, FpItem it)
        {
            c.Location = new Point(it.X, it.Y);
            c.Size = new Size(it.W, it.H);
        }

        // ---- 数值 / 字符串 显示控件 ----
        private static Control Num(FpItem it, bool isStr)
        {
            Panel box = new Panel();
            Place(box, it);
            box.BackColor = Bg;
            bool capTop = it.H >= 40;
            int labH = capTop ? Ui.LabelH : 0;
            Label v = new Label();
            v.Font = Ui.FV;
            v.BackColor = Ui.FpField;
            v.ForeColor = Ui.Text;
            v.BorderStyle = BorderStyle.Fixed3D;
            v.TextAlign = isStr ? ContentAlignment.MiddleLeft : ContentAlignment.MiddleRight;
            v.Padding = isStr ? new Padding(4, 0, 0, 0) : new Padding(0, 0, 4, 0);
            v.UseCompatibleTextRendering = true;
            v.Tag = it.Label;
            if (!Ui.ValueKeys.Contains(it.Label)) Ui.ValueKeys.Add(it.Label);

            if (it.Label != null && it.Label.Length > 0)
            {
                Label cap = new Label();
                cap.Text = it.Label;
                cap.Font = Ui.F;
                cap.ForeColor = Ui.Text;
                cap.UseCompatibleTextRendering = true;
                cap.TextAlign = ContentAlignment.MiddleLeft;
                if (capTop)
                {
                    cap.Location = new Point(0, 0);
                    cap.Size = new Size(it.W, labH);
                    v.Location = new Point(0, labH);
                    v.Size = new Size(it.W, it.H - labH);
                }
                else
                {
                    // 控件太矮：名称放左侧，数值框在右，避免只剩下一条细线
                    int cw = it.W * 42 / 100;
                    if (cw > 92) cw = 92;
                    // 名称较长时按实际文字宽度放宽，但给数值框至少留 40px
                    Size need = System.Windows.Forms.TextRenderer.MeasureText(it.Label, cap.Font);
                    if (need.Width + 4 > cw && it.W - 40 > cw)
                        cw = Math.Min(it.W - 40, need.Width + 4);
                    cap.Location = new Point(0, 0);
                    cap.Size = new Size(cw, it.H);
                    v.Location = new Point(cw + 2, 0);
                    v.Size = new Size(it.W - cw - 2, it.H);
                }
                box.Controls.Add(cap);
            }
            else
            {
                v.Location = new Point(0, 0);
                v.Size = new Size(it.W, it.H);
            }
            if (v.Height < 14) { v.Location = new Point(v.Left, 0); v.Size = new Size(v.Width, it.H); }
            box.Controls.Add(v);

            // 「电压设置」在原软件是可输入的数值控件：这里叠加一个文本框以便下发
            if (!isStr && it.Label == "电压设置")
            {
                TextBox tb = new TextBox();
                tb.Font = Ui.FV;
                tb.TextAlign = HorizontalAlignment.Right;
                tb.BorderStyle = BorderStyle.Fixed3D;
                tb.Text = "28.00";
                tb.Bounds = v.Bounds;
                box.Controls.Add(tb);
                tb.BringToFront();
                tb.KeyDown += delegate(object s, KeyEventArgs e)
                {
                    if (e.KeyCode == Keys.Enter) SetVoltage((TextBox)s);
                };
                tb.Leave += delegate(object s, EventArgs e) { SetVoltage((TextBox)s); };
            }
            return box;
        }

        private static void SetVoltage(TextBox tb)
        {
            double v;
            if (!double.TryParse(tb.Text, out v)) return;
            Devices.Power.SetVoltage = v;
            Devices.Power.Apply();
            VarBus.Set("电压设置", v, "V", "人工设定");
            App.Log("电压设置下发 " + v.ToString("F2") + " V");
        }

        // ---- 布尔（LED / 命令按钮） ----
        // 原前面板里同是布尔控件，但「发送/退出/加载系数…」是命令键，「通讯状态/试验状态…」是指示灯
        private static readonly string[] CmdWords = {
            "发送","退出","加载","保存","删除","拟合","添加","确定","取消","切断","下发","复位","返回"
        };

        private static bool IsCommandLabel(string t)
        {
            if (string.IsNullOrEmpty(t)) return false;
            for (int i = 0; i < CmdWords.Length; i++)
                if (t.IndexOf(CmdWords[i], StringComparison.Ordinal) >= 0) return true;
            return false;
        }

        private static Control Led(FpItem it)
        {
            string label = it.Label == null ? "" : it.Label;
            bool isKey = IsCommandLabel(label);
            LedButton b = new LedButton();
            Place(b, it);
            b.Text = "";
            b.KeyButton = isKey;
            b.BackColor = Ui.FpLedOff;
            b.ForeColor = Ui.Text;
            b.TabStop = false;
            b.Tag = it.Label;
            if (!Ui.LedKeys.Contains(it.Label)) Ui.LedKeys.Add(it.Label);
            // 文字直接写在按钮上（不再叠加透明 Label，否则透明底色会露出父窗口的灰，出现半块灰）
            if (it.Label != null && it.Label.Length > 0)
            {
                string t = it.Label;
                // 小尺寸命令按钮（发送<RIU4B>/<RIU4C>）：按钮只有 60px 宽，去掉尖括号通道标记只留「发送」
                if (it.W < 90 && it.H < 30)
                {
                    int lt = t.IndexOf('<');
                    if (lt > 0) t = t.Substring(0, lt);
                }
                b.Text = t;
                b.Font = Ui.FS;
                b.ForeColor = Ui.Text;
                b.TextAlign = ContentAlignment.MiddleCenter;
                b.Padding = new Padding(2, 0, 2, 0);
            }
            return b;
        }

        // ---- 簇框（原 LabVIEW：灰底 + 标题在框外上方 + 蚀刻边框）----
        private static Control Frame(FpItem it)
        {
            Panel g = new Panel();
            Place(g, it);
            g.BackColor = Bg;
            int top = 0;
            if (it.Label != null && it.Label.Length > 0)
            {
                // 矮簇（如 附加数据段/年月日）：标题条压缩，把高度让给内部控件
                top = it.H < 64 ? 18 : Ui.LabelH;
                Label t = new Label();
                t.Text = it.Label;
                t.Font = top < Ui.LabelH ? Ui.FS : Ui.F;
                t.ForeColor = Ui.Nav;
                t.Location = new Point(4, 0);
                t.Size = new Size(it.W - 8, top);
                t.BackColor = Bg;
                t.TextAlign = ContentAlignment.MiddleLeft;
                t.UseCompatibleTextRendering = true;
                g.Controls.Add(t);
            }
            Panel inner = new Panel();
            inner.Location = new Point(0, top);
            inner.Size = new Size(it.W, it.H - top);
            inner.BackColor = Ui.Face;
            // LabVIEW 簇内框：蚀刻凸起（上左高光 / 下右阴影）
            inner.Paint += delegate(object s, PaintEventArgs e)
            {
                Control ip = (Control)s;
                Ui.Etch(e.Graphics, ip.Width, ip.Height);
            };
            g.Controls.Add(inner);
            // 标题下方压一条分隔线 + 左侧深蓝竖条，让各区块边界一眼可辨
            if (top > 0)
            {
                int ty = top;
                g.Paint += delegate(object s, PaintEventArgs e)
                {
                    Control c = (Control)s;
                    if (c.Width < 8 || ty < 2) return;
                    using (Pen pen = new Pen(Ui.Sh2)) e.Graphics.DrawLine(pen, 0, ty - 1, c.Width, ty - 1);
                    using (SolidBrush b = new SolidBrush(Ui.Nav)) e.Graphics.FillRectangle(b, 0, 0, 3, ty - 1);
                };
            }
            if (it.Label != null && it.Label.Length > 0 && !XPanels.ContainsKey(it.Label))
                XPanels[it.Label] = inner;
            FillFrame(inner, it);
            return g;
        }

        private static Control RadioFrame(FpItem it)
        {
            Panel g = new Panel();
            Place(g, it);
            g.BackColor = Bg;
            Label t = new Label();
            t.Text = it.Label;
            t.Font = Ui.F;
            t.ForeColor = Ui.Text;
            t.Location = new Point(0, 0);
            t.Size = new Size(146, Ui.LabelH);
            t.UseCompatibleTextRendering = true;
            g.Controls.Add(t);
            string[] opts = { "1B", "4B" };
            for (int i = 0; i < opts.Length; i++)
            {
                RadioButton r = new RadioButton();
                r.Text = opts[i];
                r.Font = Ui.FS;
                r.ForeColor = Ui.Text;
                r.BackColor = Color.Transparent;
                r.Location = new Point(150 + i * 68, 2);
                r.Size = new Size(66, Ui.LabelH);
                if (i == 0) r.Checked = true;
                g.Controls.Add(r);
            }
            return g;
        }

        private static Control Ring(FpItem it)
        {
            Panel g = new Panel();
            Place(g, it);
            g.BackColor = Bg;
            Label t = new Label();
            t.Text = it.Label;
            t.Font = Ui.F;
            t.ForeColor = Ui.Text;
            t.Location = new Point(0, 0);
            t.Size = new Size(it.W, Ui.LabelH);
            t.UseCompatibleTextRendering = true;
            g.Controls.Add(t);
            ComboBox cb = new ComboBox();
            cb.Location = new Point(0, Ui.LabelH);
            cb.Size = new Size(it.W, it.H - Ui.LabelH);
            cb.Font = Ui.FS;
            cb.BackColor = Color.White;
            cb.ForeColor = Ui.Text;
            cb.DropDownStyle = ComboBoxStyle.DropDownList;
            cb.Items.Add("正常加载模式");
            cb.Items.Add("OFP加载模式");
            cb.Items.Add("VMC/BFCC自身加载中");
            cb.SelectedIndex = 0;
            cb.Tag = it.Label;
            g.Controls.Add(cb);
            return g;
        }

        private static Control TextArr(FpItem it)
        {
            Panel box = new Panel();
            Place(box, it);
            box.BackColor = Bg;
            int top = 0;
            if (it.Label != null && it.Label.Length > 0)
            {
                top = Ui.LabelH;
                Label cap = new Label();
                cap.Text = it.Label;
                cap.Font = Ui.F;
                cap.ForeColor = Ui.Text;
                cap.Location = new Point(0, 0);
                cap.Size = new Size(it.W, top);
                cap.UseCompatibleTextRendering = true;
                box.Controls.Add(cap);
            }
            TextBox t = new TextBox();
            t.Location = new Point(0, top);
            t.Size = new Size(it.W, it.H - top);
            t.Multiline = true;
            t.ScrollBars = ScrollBars.Vertical;
            t.ReadOnly = true;
            t.Font = Ui.FS;
            t.BorderStyle = BorderStyle.Fixed3D;
            t.BackColor = Color.White;
            t.ForeColor = Ui.Text;
            t.Name = it.Label;
            box.Controls.Add(t);
            return box;
        }

        // 原 VI 内部 xControl 的标题：其中「APSC运行命令字(1B)/(4C)」与旁边单选簇的
        // 标题重复，画出会压字，这里不再显示
        private static bool SkipTitle(string label)
        {
            return label != null && label.StartsWith("APSC运行命令字(");
        }

        private static Control XCtl(FpItem it)
        {
            Panel p = new Panel();
            Place(p, it);
            p.BackColor = Bg;
            p.BorderStyle = BorderStyle.None;
            if (it.Label != null && it.Label.Length > 0 && !SkipTitle(it.Label))
            {
                Label t = new Label();
                t.Text = it.Label;
                t.Font = Ui.F;
                t.ForeColor = Ui.Nav;
                t.Location = new Point(8, 0);
                t.Size = new Size(it.W - 12, Ui.LabelH);
                t.UseCompatibleTextRendering = true;
                p.Controls.Add(t);
                // 标题分隔线 + 左侧深蓝竖条，强化区块边界
                p.Paint += delegate(object s, PaintEventArgs e)
                {
                    Control c = (Control)s;
                    if (c.Width < 8) return;
                    using (Pen pen = new Pen(Ui.Sh2)) e.Graphics.DrawLine(pen, 0, Ui.LabelH - 1, c.Width, Ui.LabelH - 1);
                    using (SolidBrush b = new SolidBrush(Ui.Nav)) e.Graphics.FillRectangle(b, 0, 0, 3, Ui.LabelH - 1);
                };
            }
            if (!XPanels.ContainsKey(it.Label)) XPanels[it.Label] = p;
            p.Tag = it.Label;
            return p;
        }

        private static Control Graph(FpItem it)
        {
            Panel p = new Panel();
            Place(p, it);
            p.BackColor = Color.White;
            p.Tag = it.Label;
            p.Paint += delegate(object s, PaintEventArgs e)
            {
                Panel gp = (Panel)s;
                int W = gp.Width, H = gp.Height;
                using (Pen grid = new Pen(Color.FromArgb(228, 228, 228)))
                {
                    for (int x = 40; x < W; x += 50) e.Graphics.DrawLine(grid, x, 6, x, H - 24);
                    for (int y = 10; y < H - 24; y += 40) e.Graphics.DrawLine(grid, 40, y, W - 6, y);
                }
                using (Pen ax = new Pen(Color.FromArgb(150, 150, 150)))
                {
                    e.Graphics.DrawLine(ax, 40, H - 24, W - 6, H - 24);
                    e.Graphics.DrawLine(ax, 40, 6, 40, H - 24);
                }
                using (Font f = new Font("Microsoft YaHei", 15f, FontStyle.Regular, GraphicsUnit.Pixel))
                using (Brush br = new SolidBrush(Ui.Text))
                {
                    e.Graphics.DrawString(it.Label, f, br, 6, 4);
                }
            };
            return p;
        }

        private static Control Table(FpItem it)
        {
            DataGridView g = new DataGridView();
            Place(g, it);
            g.Tag = it.Label;
            g.ReadOnly = true;
            g.AllowUserToAddRows = false;
            g.RowHeadersVisible = false;
            g.Font = Ui.FS;
            g.BackgroundColor = Color.White;
            StyleGrid(g);
            g.Columns.Add("c0", "采集值");
            g.Columns.Add("c1", "实际值");
            g.Columns[0].Width = 84;
            g.Columns[1].Width = 84;
            for (int i = 0; i < 14; i++)
                g.Rows.Add((i * 10).ToString("0.000"), (1.92 * i * 10 + 3.15).ToString("0.000"));
            return g;
        }

        // 统一表格样式：经典灰表头 + 白底细线，供各面板复用
        public static void StyleGrid(DataGridView g)
        {
            g.BorderStyle = BorderStyle.None;
            g.AllowUserToResizeRows = false;
            g.RowHeadersVisible = false;
            g.CellBorderStyle = DataGridViewCellBorderStyle.Single;
            g.GridColor = Ui.Line;
            g.RowTemplate.Height = 28;
            g.ColumnHeadersHeight = 34;
            g.EnableHeadersVisualStyles = false;
            g.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
            g.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(237, 237, 237);
            g.ColumnHeadersDefaultCellStyle.ForeColor = Ui.Nav;
            g.ColumnHeadersDefaultCellStyle.Font = new Font("Microsoft YaHei", 15f, FontStyle.Bold, GraphicsUnit.Pixel);
            g.ColumnHeadersDefaultCellStyle.SelectionBackColor = Color.FromArgb(237, 237, 237);
            g.ColumnHeadersDefaultCellStyle.SelectionForeColor = Ui.Nav;
            g.DefaultCellStyle.BackColor = Color.White;
            g.DefaultCellStyle.ForeColor = Ui.Text;
            g.DefaultCellStyle.Font = new Font("Microsoft YaHei", 16f, FontStyle.Regular, GraphicsUnit.Pixel);
            g.DefaultCellStyle.SelectionBackColor = Color.FromArgb(217, 232, 255);
            g.DefaultCellStyle.SelectionForeColor = Ui.Text;
            g.BackgroundColor = Color.White;
        }

        private static Control ListBoxCtl(FpItem it)        {
            ListBox l = new ListBox();
            Place(l, it);
            l.Font = Ui.F;
            return l;
        }

        private static Control Slide(FpItem it)
        {
            // 原 VI 中的滑动条是隐藏的辅助控件，画出会变成一条细线，故不显示
            return null;
        }

        // ---- 簇框内部内容（g 为边框内的内容区）----
        private static void FillFrame(Panel g, FpItem it)
        {
            string n = it.Label;
            if (n == null) n = "";
            if (n == "系统模式和状态字1" || n == "系统模式和状态字2")
            {
                FillLeds(g, 6, 4, it.W - 12, it.H - 12, ModeNames(n == "系统模式和状态字1" ? 0 : 8));
                return;
            }
            if (n.StartsWith("附加数据段"))
            {
                int hh = g.Height - 4;
                if (hh < 14) hh = 14;
                g.Controls.Add(Ui.Value(n, 4, 2, it.W - 8, hh, ""));
                return;
            }
            if (n == "电机参数设置")
            {
                FillRows(g, 6, 4, it.W - 12, MotorSetNames, "电机", " rpm");
                return;
            }
            if (n == "电机参数显示")
            {
                FillRows(g, 6, 4, it.W - 12, MotorShowNames, "电机", " rpm");
                return;
            }
        }

        private static readonly string[] MotorSetNames = {
            "目标转速设定","设定频率","加速度","减速度","控制方式","正转","反转","自由停机","故障复位","参数下发"
        };
        private static readonly string[] MotorShowNames = {
            "电机状态字","电机控制字","反馈转速","输出电压","输出电流","母线电压","设定频率","运行频率","IGBT温度","电机温度","故障码","警告码"
        };

        private static string[] ModeNames(int seed)
        {
            string[] all = {
                "地面","左发假起动","右发假起动","电源系统请求起动辅助动力","工作模式","液压系统故障","左发冷运转","右发冷运转"
            };
            return all;
        }

        private static void FillLeds(Panel g, int x, int y, int w, int h, string[] names)
        {
            int rowH = 26;
            for (int i = 0; i < names.Length; i++)
            {
                Button led = Ui.Led("", x, y + i * rowH + 3, 18, 18);
                led.FlatAppearance.BorderColor = Color.FromArgb(90, 90, 90);
                led.BackColor = Ui.FpLedOff;
                g.Controls.Add(led);
                Label l = Ui.Label(names[i], x + 26, y + i * rowH, w - 26, Ui.LabelH);
                l.BackColor = Color.Transparent;
                g.Controls.Add(l);
            }
        }

        private static void FillRows(Panel g, int x, int y, int w, string[] names, string prefix, string unit)
        {
            int rowH = 30;
            for (int i = 0; i < names.Length; i++)
            {
                int yy = y + i * rowH;
                if (yy + rowH > g.Height) break;
                Label l = Ui.Label(names[i], x, yy, w - 104, Ui.LabelH);
                l.BackColor = Color.Transparent;
                g.Controls.Add(l);
                Label v = Ui.Value(prefix + names[i], x + w - 100, yy, 100, Ui.ValueH, unit);
                g.Controls.Add(v);
            }
        }
    }
}
