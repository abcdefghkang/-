using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace ProductCtrl
{
    // ============================================================
    // 弹窗层：按原 LabVIEW 前面板渲染图（_工程解析报告/assets/*/panel.png）
    // 逐像素还原 启动 / 版本选择 / 登录 / 用户管理 / 板卡自检 / 关于
    //   底色：#3399CC 顶条 → #66CCCC 过渡带 → #66CCFF 主体
    //   表头：#0000FF 蓝底白字（用户管理）/ 白底黑字（板卡自检）
    //   徽标与图标：assets/*.png（由原面板图裁剪）
    // ============================================================
    internal static class Lv
    {
        public static readonly Color TopBlue = Color.FromArgb(51, 153, 204);
        public static readonly Color BandCyan = Color.FromArgb(102, 204, 204);
        public static readonly Color BodyBlue = Color.FromArgb(102, 204, 255);
        public static readonly Color Line = Color.FromArgb(152, 152, 152);
        public static readonly Color Gray = Color.FromArgb(221, 221, 221);
        public static readonly Color CyanLight = Color.FromArgb(204, 255, 255);
        public static readonly Color Violet = Color.FromArgb(204, 204, 255);
        public static readonly Color BlueLight = Color.FromArgb(153, 204, 255);
        public static readonly Color FailRed = Color.FromArgb(255, 0, 0);
        public static readonly Color PassGreen = Color.FromArgb(102, 255, 0);
        public static readonly Color WaitYellow = Color.FromArgb(255, 255, 64);

        private static readonly Dictionary<string, Image> Pics = new Dictionary<string, Image>();

        public static Image Pic(string name)
        {
            Image img;
            if (Pics.TryGetValue(name, out img)) return img;
            img = null;
            try
            {
                string dir = Path.Combine(App.ExeDir == null ? "." : App.ExeDir, "assets");
                string p = Path.Combine(dir, name + ".png");
                if (File.Exists(p))
                {
                    using (Image src = Image.FromFile(p)) { img = new Bitmap(src); }
                }
            }
            catch { img = null; }
            Pics[name] = img;
            return img;
        }

        // 宋体按像素折算磅值（96dpi）
        public static Font CFont(float px) { return new Font("宋体", px * 0.75f); }

        public static Label Text(string s, int x, int y, int w, int h)
        {
            return Text(s, x, y, w, h, false);
        }
        public static Label Text(string s, int x, int y, int w, int h, bool bold)
        {
            Label l = new Label();
            l.Text = s;
            l.SetBounds(x, y, w, h);
            l.Font = bold ? new Font("宋体", 12f, FontStyle.Bold) : CFont(16);
            l.BackColor = Color.Transparent;
            l.TextAlign = ContentAlignment.MiddleLeft;
            l.UseCompatibleTextRendering = true;
            return l;
        }

        public static Label Red(string s, int x, int y, int w, int h)
        {
            Label l = Text(s, x, y, w, h);
            l.ForeColor = Color.Red;
            l.TextAlign = ContentAlignment.MiddleCenter;
            return l;
        }

        public static PictureBox PicBox(string name, int x, int y, int w, int h)
        {
            PictureBox p = new PictureBox();
            p.SetBounds(x, y, w, h);
            p.BackColor = Color.Transparent;
            p.SizeMode = PictureBoxSizeMode.Normal;
            Image img = Pic(name);
            if (img != null)
            {
                p.Image = img;
                if (w <= 0) p.Width = img.Width;
                if (h <= 0) p.Height = img.Height;
            }
            return p;
        }

        // 顶部两条色带 + 主体底色 + 黑色外框
        public static void PaintChrome(Graphics g, int w, int h, int topH, int bandH)
        {
            using (SolidBrush b = new SolidBrush(BodyBlue)) g.FillRectangle(b, 0, 0, w, h);
            using (SolidBrush b = new SolidBrush(TopBlue)) g.FillRectangle(b, 0, 0, w, topH);
            using (SolidBrush b = new SolidBrush(BandCyan)) g.FillRectangle(b, 0, topH, w, bandH);
            g.DrawRectangle(Pens.Black, 0, 0, w - 1, h - 1);
            g.DrawRectangle(Pens.Black, 1, 1, w - 3, h - 3);
        }

        public static void PaintWhite(Graphics g, int w, int h)
        {
            using (SolidBrush b = new SolidBrush(Color.White)) g.FillRectangle(b, 0, 0, w, h);
            g.DrawRectangle(Pens.Black, 0, 0, w - 1, h - 1);
            g.DrawRectangle(Pens.Black, 1, 1, w - 3, h - 3);
        }

        public static DataGridView Grid(int x, int y, int w, int h, Color rowBg, int headH, bool blueHead)
        {
            DataGridView g = new DataGridView();
            g.SetBounds(x, y, w, h);
            g.BackgroundColor = rowBg;
            g.GridColor = Line;
            g.BorderStyle = BorderStyle.FixedSingle;
            g.RowHeadersVisible = false;
            g.AllowUserToAddRows = false;
            g.AllowUserToDeleteRows = false;
            g.AllowUserToResizeRows = false;
            g.AllowUserToResizeColumns = false;
            g.AllowUserToOrderColumns = false;
            g.ReadOnly = true;
            g.AutoGenerateColumns = false;
            g.MultiSelect = false;
            g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            g.ScrollBars = ScrollBars.Vertical;
            g.EnableHeadersVisualStyles = false;
            g.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
            g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            g.ColumnHeadersHeight = headH;
            g.RowTemplate.Height = 19;
            g.Font = new Font("宋体", 10.5f);
            g.DefaultCellStyle.Font = g.Font;
            g.DefaultCellStyle.BackColor = rowBg;
            g.DefaultCellStyle.ForeColor = Color.Black;
            g.DefaultCellStyle.SelectionBackColor = Color.Blue;
            g.DefaultCellStyle.SelectionForeColor = Color.White;
            g.DefaultCellStyle.Padding = new Padding(2, 0, 0, 0);
            g.ColumnHeadersDefaultCellStyle.Font = new Font("宋体", 10.5f);
            g.ColumnHeadersDefaultCellStyle.BackColor = blueHead ? Color.Blue : Color.White;
            g.ColumnHeadersDefaultCellStyle.ForeColor = blueHead ? Color.White : Color.Black;
            g.ColumnHeadersDefaultCellStyle.SelectionBackColor = blueHead ? Color.Blue : Color.White;
            g.ColumnHeadersDefaultCellStyle.SelectionForeColor = blueHead ? Color.White : Color.Black;
            g.ColumnHeadersDefaultCellStyle.Padding = new Padding(2, 0, 0, 0);
            return g;
        }

        public static void AddCol(DataGridView g, string name, int w)
        {
            int i = g.Columns.Add(name, name);
            g.Columns[i].DataPropertyName = name;
            g.Columns[i].Width = w;
            g.Columns[i].SortMode = DataGridViewColumnSortMode.NotSortable;
            g.Columns[i].Resizable = DataGridViewTriState.False;
        }

        // 原面板左下的「错误输出」簇（登录/启动/关于面板上都有）
        public static Panel ErrorCluster(int x, int y, int w, int h)
        {
            Panel box = new Panel();
            box.SetBounds(x, y, w, h);
            box.BackColor = Color.FromArgb(192, 192, 192);
            box.BorderStyle = BorderStyle.Fixed3D;
            return box;
        }
    }

    // 自绘底板的容器
    public sealed class LvCanvas : Panel
    {
        public Action<Graphics> Painter;
        public LvCanvas()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = Lv.BodyBlue;
        }
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            if (Painter != null)
            {
                e.Graphics.Clear(BackColor);
                Painter(e.Graphics);
            }
            else base.OnPaintBackground(e);
        }
    }

    public class LvDialog : Form
    {
        protected readonly LvCanvas Canvas;
        protected readonly int PanelW;
        protected readonly int PanelH;

        public LvDialog(string title, int w, int h)
        {
            PanelW = w; PanelH = h;
            Text = title;
            ClientSize = new Size(w, h);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false;
            ShowInTaskbar = false;
            Font = Lv.CFont(16);
            BackColor = Lv.BodyBlue;
            Canvas = new LvCanvas();
            Canvas.Dock = DockStyle.Fill;
            Canvas.BackColor = Lv.BodyBlue;
            Canvas.Painter = PaintBg;
            Controls.Add(Canvas);
        }

        protected virtual void PaintBg(Graphics g)
        {
            Lv.PaintChrome(g, PanelW, PanelH, 46, 24);
        }

        protected void Add(Control c) { Canvas.Controls.Add(c); }
    }

    // ============================ 启动画面 ============================
    public class SplashForm : Form
    {
        public SplashForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(552, 316);
            BackColor = Color.White;
            ShowInTaskbar = false;

            LvCanvas c = new LvCanvas();
            c.Dock = DockStyle.Fill;
            c.BackColor = Color.White;
            c.Painter = delegate(Graphics g)
            {
                Lv.PaintWhite(g, 552, 316);
                using (SolidBrush b = new SolidBrush(Lv.CyanLight)) g.FillRectangle(b, 0, 113, 552, 84);
                using (SolidBrush b = new SolidBrush(Lv.Violet)) g.FillRectangle(b, 0, 197, 552, 20);
                using (SolidBrush b = new SolidBrush(Lv.BlueLight)) g.FillRectangle(b, 0, 217, 552, 99);
            };
            Controls.Add(c);
            c.Controls.Add(Lv.PicBox("banner", 78, 2, 410, 102));
        }
    }

    // ======================== 协议版本选择 ========================
    public class VersionSelectForm : LvDialog
    {
        public string SelectedVersion = "";
        private static readonly string[] Vers = new string[] {
            "控制器 -1A (090)", "控制器 -1B (098)", "控制器 -1B (128)",
            "APSC 20A", "APSC 20A_C", "APSC 2A", "429 - 88"
        };

        public VersionSelectForm() : base("电子控制器协议版本选择", 560, 685)
        {
            Label title = Lv.Text("APSC版本状态选择", 100, 170, 360, 34, true);
            title.TextAlign = ContentAlignment.MiddleCenter;
            title.Font = new Font("微软雅黑", 15f, FontStyle.Bold);
            Add(title);

            int[] tops = new int[] { 227, 284, 341, 401, 461, 521, 584 };
            Button def = null;
            for (int i = 0; i < Vers.Length; i++)
            {
                Button b = new Button();
                b.Text = Vers[i];
                b.SetBounds(115, tops[i], 251, 44);
                b.Font = new Font("微软雅黑", 10.5f, FontStyle.Bold);
                b.FlatStyle = FlatStyle.Flat;
                b.FlatAppearance.BorderColor = Color.FromArgb(200, 200, 200);
                b.FlatAppearance.BorderSize = 1;
                b.BackColor = Color.White;
                b.ForeColor = Color.Black;
                b.Tag = Vers[i];
                b.Click += delegate(object s, EventArgs e)
                {
                    SelectedVersion = (string)((Button)s).Tag;
                    DialogResult = DialogResult.OK;
                    Close();
                };
                if (Vers[i] == "APSC 20A_C") def = b;
                Add(b);
            }
            if (def != null) AcceptButton = def;
        }

        protected override void PaintBg(Graphics g)
        {
            Lv.PaintChrome(g, PanelW, PanelH, 73, 25);
        }
    }

    // ============================ 登录 ============================
    public class LoginForm : Form
    {
        private TextBox tbUser;
        private TextBox tbPass;
        public UserInfo Result = null;

        public LoginForm()
        {
            Text = "成都联创思博科技有限公司 - 产品测控软件";
            ClientSize = new Size(829, 378);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false;
            Font = Lv.CFont(16);
            BackColor = Color.White;

            LvCanvas c = new LvCanvas();
            c.Dock = DockStyle.Fill;
            c.BackColor = Color.White;
            c.Painter = delegate(Graphics g) { Lv.PaintWhite(g, 829, 378); };
            Controls.Add(c);

            // ---- 左下：错误输出簇 ----
            // 标题条只有 16px，字缩小一号，避免上半截被窗口边缘裁掉
            Label errCap = Lv.Text("错误输出", 2, 1, 120, 15);
            errCap.Font = Lv.CFont(14);
            c.Controls.Add(errCap);
            Panel box = Lv.ErrorCluster(2, 18, 148, 122);
            c.Controls.Add(box);
            box.Controls.Add(Lv.Text("状 态", 4, 0, 62, 20));
            box.Controls.Add(Lv.Text("代 码", 66, 0, 62, 20));
            Panel led = new Panel();
            led.SetBounds(10, 26, 16, 16);
            led.BackColor = Color.White;
            led.BorderStyle = BorderStyle.FixedSingle;
            box.Controls.Add(led);
            Label okMark = new Label();
            okMark.Text = "\u2714";
            okMark.ForeColor = Color.FromArgb(0, 128, 0);
            okMark.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            okMark.SetBounds(11, 25, 16, 18);
            okMark.BackColor = Color.Transparent;
            box.Controls.Add(okMark);
            Panel code = new Panel();
            code.SetBounds(60, 22, 66, 22);
            code.BackColor = Color.White;
            code.BorderStyle = BorderStyle.FixedSingle;
            box.Controls.Add(code);
            Label codeVal = new Label();
            codeVal.Text = "0";
            codeVal.SetBounds(2, 2, 58, 18);
            codeVal.Font = Lv.CFont(15);
            codeVal.BackColor = Color.Transparent;
            code.Controls.Add(codeVal);
            box.Controls.Add(Lv.Text("源", 4, 46, 24, 16));
            Panel src = new Panel();
            src.SetBounds(6, 62, 134, 56);
            src.BackColor = Color.White;
            src.BorderStyle = BorderStyle.FixedSingle;
            box.Controls.Add(src);

            // ---- 标题条 / 公司名称 / 插图 ----
            c.Controls.Add(Lv.PicBox("login_title", 375, 55, 454, 33));
            Label company = new Label();
            company.Text = "成都联创思博科技有限公司";
            company.SetBounds(375, 90, 454, 28);
            company.TextAlign = ContentAlignment.MiddleCenter;
            company.Font = new Font("宋体", 18f, FontStyle.Bold);
            company.ForeColor = Color.FromArgb(0, 60, 140);
            company.BackColor = Color.Transparent;
            c.Controls.Add(company);
            c.Controls.Add(Lv.PicBox("login_pic", 386, 122, 200, 165));

            // ---- 用户名 / 密码 ----
            c.Controls.Add(Lv.Text("用户名：", 606, 122, 74, 22));
            c.Controls.Add(Lv.Text("密　码：", 606, 172, 74, 22));
            tbUser = Input(c, 681, 120, 124, 32);
            tbPass = Input(c, 681, 170, 124, 32);
            tbPass.UseSystemPasswordChar = true;
            tbUser.Text = "admin";
            tbPass.Text = "123456";

            // ---- 登录 / 取消 ----
            Button ok = LvButton("登 录", 621, 241, 73, 28);
            Button cancel = LvButton("取 消", 729, 241, 73, 28);
            ok.Click += delegate(object s, EventArgs e) { DoLogin(); };
            cancel.Click += delegate(object s, EventArgs e)
            {
                DialogResult = DialogResult.Cancel;
                Close();
            };
            c.Controls.Add(ok); c.Controls.Add(cancel);

            // ---- 布尔 / 确定（原面板遗留控件，功能同登录确认）----
            c.Controls.Add(Lv.Text("布尔", 598, 318, 60, 20));
            Button boolOk = LvButton("确 定", 601, 341, 73, 24);
            boolOk.Click += delegate(object s, EventArgs e) { DoLogin(); };
            c.Controls.Add(boolOk);

            AcceptButton = ok;
            CancelButton = cancel;
        }

        private static TextBox Input(Control parent, int x, int y, int w, int h)
        {
            Panel frame = new Panel();
            frame.SetBounds(x, y, w, h);
            frame.BackColor = Color.White;
            frame.BorderStyle = BorderStyle.FixedSingle;
            parent.Controls.Add(frame);
            TextBox t = new TextBox();
            t.SetBounds(3, 6, w - 12, 20);
            t.BorderStyle = BorderStyle.None;
            t.Font = Lv.CFont(16);
            frame.Controls.Add(t);
            return t;
        }

        private static Button LvButton(string text, int x, int y, int w, int h)
        {
            Button b = new Button();
            b.Text = text;
            b.SetBounds(x, y, w, h);
            b.Font = Lv.CFont(16);
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderColor = Color.FromArgb(140, 140, 140);
            b.FlatAppearance.BorderSize = 1;
            b.BackColor = Color.FromArgb(240, 240, 240);
            b.ForeColor = Color.Black;
            return b;
        }

        private void DoLogin()
        {
            UserInfo info;
            string msg;
            if (LoginModule.Check(tbUser.Text.Trim(), tbPass.Text, out info, out msg))
            {
                Result = info;
                App.CurrentUser = info;
                UserStats.Record(info.Name);
                VarBus.Set("SYS.User", info.Name);
                VarBus.Set("SYS.Right", info.Right);
                VarBus.Set("SYS.RunMode", App.RunModeText);
                DialogResult = DialogResult.OK;
                Close();
            }
            else
            {
                MessageBox.Show(this, msg, "登录失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                tbPass.Clear();
                tbPass.Focus();
            }
        }
    }

    // 登录次数 / 最后登录时间（原软件存在用户表字段，此处内存统计）
    internal static class UserStats
    {
        private static readonly Dictionary<string, int> Cnt = new Dictionary<string, int>();
        private static readonly Dictionary<string, string> Last = new Dictionary<string, string>();

        public static void Record(string user)
        {
            if (string.IsNullOrEmpty(user)) return;
            int n = 0;
            Cnt.TryGetValue(user, out n);
            Cnt[user] = n + 1;
            Last[user] = DateTime.Now.ToString("yyyy/MM/dd HH:mm:ss");
        }
        public static int Count(string user)
        {
            int n = 0;
            Cnt.TryGetValue(user, out n);
            return n;
        }
        public static string LastLogin(string user)
        {
            string s = "";
            Last.TryGetValue(user, out s);
            return s == null ? "" : s;
        }
    }

    // 参考图（assets\glovar\panel.png）里的椭圆「确定」按钮：浅灰渐变椭圆 + 绿色箭头
    internal sealed class OvalOkButton : Control
    {
        public OvalOkButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer, true);
            Cursor = Cursors.Hand;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (System.Drawing.Drawing2D.LinearGradientBrush b = new System.Drawing.Drawing2D.LinearGradientBrush(
                       r, Color.FromArgb(248, 248, 248), Color.FromArgb(176, 176, 176), 90f))
                g.FillEllipse(b, r);
            using (Pen p = new Pen(Color.FromArgb(110, 110, 110))) g.DrawEllipse(p, r);
            float w = Width, h = Height;
            PointF[] pts = new PointF[] {
                new PointF(w * 0.30f, h * 0.50f), new PointF(w * 0.52f, h * 0.30f),
                new PointF(w * 0.52f, h * 0.42f), new PointF(w * 0.70f, h * 0.42f),
                new PointF(w * 0.70f, h * 0.58f), new PointF(w * 0.52f, h * 0.58f),
                new PointF(w * 0.52f, h * 0.70f)
            };
            using (SolidBrush sb = new SolidBrush(Color.FromArgb(0, 150, 0)))
                g.FillPolygon(sb, pts, System.Drawing.Drawing2D.FillMode.Winding);
        }
    }

    // ============ 用户管理设置（登录重试策略 / 预警值 / 门限值 / 运行统计） ============
    public sealed class UserSettingForm : LvDialog
    {
        private readonly List<TextBox> boxes = new List<TextBox>();

        public UserSettingForm() : base("用户管理", 751, 477)
        {
            Canvas.BackColor = Color.FromArgb(236, 236, 236);

            Label cap = Lv.Text("用户管理", 3, 3, 72, 19);
            cap.BackColor = Color.White;
            cap.BorderStyle = BorderStyle.FixedSingle;
            cap.Font = new Font("宋体", 9f, FontStyle.Bold);
            cap.TextAlign = ContentAlignment.MiddleCenter;
            Add(cap);

            BoldTitle("登录重试次数：", 60, 50, 175);
            BoldTitle("登录最大重试次数：", 40, 86, 195);
            Box("登录重试次数", 243, 50, 38, 26);
            Box("登录最大重试次数", 243, 86, 38, 26);

            Label hint = Lv.Text("登录重试次数>=登录最大重试次数则退出\r\n登录，否则则可以继续重试登录", 122, 117, 235, 34);
            hint.Font = new Font("宋体", 8f);
            Add(hint);

            Label info = Lv.Text("用户信息", 122, 151, 90, 22, true);
            info.Font = new Font("宋体", 11f, FontStyle.Bold);
            Add(info);

            Panel box = new Panel();
            box.SetBounds(122, 180, 210, 157);
            box.BackColor = Color.FromArgb(219, 219, 219);
            box.BorderStyle = BorderStyle.Fixed3D;
            Add(box);
            string uname = App.CurrentUser == null ? "" : App.CurrentUser.Name;
            string urole = App.CurrentUser == null ? "" : App.CurrentUser.Right;
            Row(box, 10, "用户名：", uname);
            Row(box, 36, "密  码：", uname.Length == 0 ? "" : "******");
            Row(box, 62, "最近一次登录时间：", UserStats.LastLogin(uname));
            Row(box, 88, "登录次数：", UserStats.Count(uname).ToString(), 50);
            Row(box, 114, "用户权限：", urole);

            SmallTitle("预警值（时间）", 386, 100);
            TextBox tbWarnT = Box("预警值时间", 390, 122, 44, 26);
            Ok("确定", 460, 100, "预警值时间", tbWarnT);

            SmallTitle("预警值（次数）", 386, 151);
            TextBox tbWarnC = Box("预警值次数", 390, 173, 44, 26);
            Ok("确定 2", 460, 151, "预警值次数", tbWarnC);

            SmallTitle("门限值（时间）", 386, 241);
            TextBox tbLimT = Box("门限值时间", 390, 263, 44, 26);
            Ok("确定 3", 460, 241, "门限值时间", tbLimT);

            SmallTitle("门限值（次数）", 386, 282);
            TextBox tbLimC = Box("门限值次数", 390, 304, 44, 26);
            Ok("确定 4", 460, 282, "门限值次数", tbLimC);

            SmallTitle("运行（时间）", 386, 322);
            Box("运行时间", 390, 344, 44, 26);
            SmallTitle("运行（次数）", 386, 364);
            Box("运行次数", 390, 386, 44, 26);
        }

        protected override void PaintBg(Graphics g)
        {
            using (SolidBrush b = new SolidBrush(Color.FromArgb(236, 236, 236)))
                g.FillRectangle(b, 0, 0, PanelW, PanelH);
            using (Pen p = new Pen(Color.FromArgb(120, 120, 120)))
                g.DrawRectangle(p, 0, 0, PanelW - 1, PanelH - 1);
        }

        private void BoldTitle(string s, int x, int y, int w)
        {
            Label l = Lv.Text(s, x, y, w, 24, true);
            l.TextAlign = ContentAlignment.MiddleRight;
            l.Font = new Font("宋体", 10f, FontStyle.Bold);
            Add(l);
        }

        private void SmallTitle(string s, int x, int y)
        {
            Label l = Lv.Text(s, x - 6, y, 80, 18);
            l.Font = new Font("宋体", 7.5f);
            Add(l);
        }

        private void Ok(string s, int x, int y, string key, TextBox tb)
        {
            Label l = Lv.Text(s, x, y, 56, 18);
            l.Font = new Font("宋体", 8f);
            Add(l);
            OvalOkButton b = new OvalOkButton();
            b.SetBounds(x, y + 20, 46, 32);
            Add(b);
            string k = key;
            TextBox box = tb;
            if (k != null) b.Click += delegate { Write(k, box); };
        }

        private void Row(Panel box, int y, string cap, string val)
        {
            Row(box, y, cap, val, 104);
        }

        private void Row(Panel box, int y, string cap, string val, int iw)
        {
            Label l = Lv.Text(cap, 0, y, 98, 22);
            l.TextAlign = ContentAlignment.MiddleRight;
            l.Font = new Font("宋体", 7.5f, FontStyle.Bold);
            box.Controls.Add(l);
            TextBox t = MakeBox(100, y, iw, 22, val);
            box.Controls.Add(t);
        }

        private TextBox MakeBox(int x, int y, int w, int h, string text)
        {
            TextBox t = new TextBox();
            t.SetBounds(x, y, w, h);
            t.Text = text;
            t.Font = new Font("宋体", 10f);
            t.TextAlign = HorizontalAlignment.Center;
            t.BorderStyle = BorderStyle.Fixed3D;
            t.BackColor = Color.FromArgb(224, 224, 224);
            return t;
        }

        // 全局变量框：初值取 VarBus（没有就 0），旁边的 确定 按钮点击时写回
        private TextBox Box(string key, int x, int y, int w, int h)
        {
            object v = VarBus.Get(key);
            // 参考图里「登录最大重试次数」默认是 3，其余框默认 0
            string s = v == null ? (key == "登录最大重试次数" ? "3" : "0") : Convert.ToString(v);
            TextBox t = MakeBox(x, y, w, h, s);
            t.Tag = key;
            Add(t);
            boxes.Add(t);
            return t;
        }

        private void Write(string key, TextBox tb)
        {
            double d = 0;
            double.TryParse(tb.Text.Trim(), out d);
            VarBus.Set(key, d, "", "用户管理设置");
        }
    }

    // ========================== 用户管理 ==========================
    public sealed class UserAdminForm : LvDialog
    {
        private readonly DataGridView grid;

        public UserAdminForm() : base("用户管理", 745, 449)
        {
            // 左侧四个图标按钮
            IconBtn("user_add", 2, 2, 104, 70, "增加用户", 2, 75, 104, 18, false, delegate { AddUser(); });
            IconBtn("user_del", 2, 105, 96, 74, "删除用户", 2, 181, 96, 18, false, delegate { DelUser(); });
            IconBtn("user_pwd", 2, 200, 88, 66, "修改密码", 2, 267, 88, 18, true, delegate { ChangePassword(); });
            IconBtn("user_back", 2, 288, 86, 62, "返 回", 2, 352, 86, 18, false, delegate { Close(); });

            grid = Lv.Grid(122, 46, 557, 322, Lv.BodyBlue, 19, true);
            Lv.AddCol(grid, "用户名", 58);
            Lv.AddCol(grid, "密码", 72);
            Lv.AddCol(grid, "权限", 84);
            Lv.AddCol(grid, "登陆次数", 76);
            Lv.AddCol(grid, "最后登录时间", 258);
            Add(grid);
            Fill();
        }

        private void IconBtn(string asset, int ix, int iy, int iw, int ih, string label,
                          int lx, int ly, int lw, int lh, bool red, MethodInvoker onClick)
        {
            PictureBox p = Lv.PicBox(asset, ix, iy, iw, ih);
            p.Cursor = Cursors.Hand;
            p.Click += delegate { onClick(); };
            Add(p);
            Label l = red ? Lv.Red(label, lx, ly, lw, lh) : Lv.Text(label, lx, ly, lw, lh);
            l.TextAlign = ContentAlignment.MiddleCenter;
            l.Font = new Font("宋体", 12f);
            Add(l);
        }

        private void Fill()
        {
            DataTable t = new DataTable("用户");
            t.Columns.Add("用户名"); t.Columns.Add("密码"); t.Columns.Add("权限");
            t.Columns.Add("登陆次数"); t.Columns.Add("最后登录时间");
            DataTable src = App.Table("01_用户管理");
            if (src != null)
            {
                for (int i = 0; i < src.Rows.Count; i++)
                {
                    DataRow r = src.Rows[i];
                    string name = Col(r, "用户名");
                    if (name.Length == 0) continue;
                    DataRow d = t.NewRow();
                    d[0] = name;
                    d[1] = "******";
                    d[2] = Col(r, "用户权限", "权限");
                    int dbCnt = ToInt(Col(r, "登陆次数", "登录次数"));
                    if (dbCnt > UserStats.Count(name)) d[3] = dbCnt.ToString();
                    else d[3] = UserStats.Count(name).ToString();
                    string last = Col(r, "最后登录时间", "最后一次登录时间");
                    if (last.Length == 0) last = UserStats.LastLogin(name);
                    d[4] = last;
                    t.Rows.Add(d);
                }
            }
            grid.DataSource = t;
        }

        private static int ToInt(string s)
        {
            int v;
            return int.TryParse(s, out v) ? v : 0;
        }

        private static string Col(DataRow r, params string[] names)
        {
            for (int i = 0; i < names.Length; i++)
            {
                if (r.Table.Columns.Contains(names[i]))
                {
                    object v = r[names[i]];
                    return v == DBNull.Value ? "" : Convert.ToString(v).Trim();
                }
            }
            return "";
        }

        private void AddUser()
        {
            DataTable t = App.Table("01_用户管理");
            if (t == null) { MessageBox.Show(this, "用户表未载入", "用户管理"); return; }
            string name = Prompt.Show(this, "增加用户", "用户名：", "");
            if (string.IsNullOrEmpty(name)) return;
            string pwd = Prompt.Show(this, "增加用户", "密码：", "");
            string right = Prompt.Show(this, "增加用户", "权限（管理员/测试员）：", "测试员");
            DataRow r = t.NewRow();
            SetIfExists(r, "用户名", name);
            SetIfExists(r, "用户密码", pwd);
            SetIfExists(r, "密码", pwd);
            SetIfExists(r, "用户权限", right);
            SetIfExists(r, "权限", right);
            SetIfExists(r, "创建时间", DateTime.Now.ToString("yyyy/MM/dd HH:mm:ss"));
            t.Rows.Add(r);
            App.Log("新增用户 " + name + "（内存）");
            Fill();
        }

        private void DelUser()
        {
            if (grid.CurrentRow == null || grid.DataSource == null) return;
            DataTable t = App.Table("01_用户管理");
            if (t == null) return;
            string name = Convert.ToString(grid.CurrentRow.Cells[0].Value);
            if (name.Length == 0) return;
            if (MessageBox.Show(this, "确认删除用户 " + name + " ？", "用户管理",
                MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK) return;
            for (int i = t.Rows.Count - 1; i >= 0; i--)
            {
                if (Convert.ToString(t.Rows[i]["用户名"]).Trim() == name) { t.Rows.RemoveAt(i); break; }
            }
            App.Log("删除用户 " + name);
            Fill();
        }

        private void ChangePassword()
        {
            if (grid.CurrentRow == null || grid.DataSource == null) return;
            string name = Convert.ToString(grid.CurrentRow.Cells[0].Value);
            DataTable t = App.Table("01_用户管理");
            if (t == null || name.Length == 0) return;
            string pwd = Prompt.Show(this, "修改密码", "用户 " + name + " 新密码：", "");
            if (string.IsNullOrEmpty(pwd)) return;
            for (int i = 0; i < t.Rows.Count; i++)
            {
                if (Convert.ToString(t.Rows[i]["用户名"]).Trim() != name) continue;
                SetIfExists(t.Rows[i], "用户密码", pwd);
                SetIfExists(t.Rows[i], "密码", pwd);
                break;
            }
            App.Log("修改密码 " + name);
            MessageBox.Show(this, "密码已修改（内存）", "用户管理");
        }

        private static void SetIfExists(DataRow r, string col, string val)
        {
            if (r.Table.Columns.Contains(col)) r[col] = val;
        }
    }

    // ========================== 板卡自检 ==========================
    public sealed class BoardSelfTestForm : LvDialog
    {
        private readonly DataGridView grid;
        private readonly List<string[]> modules = new List<string[]>();

        public BoardSelfTestForm() : base("板卡自检", 560, 588)
        {
            grid = Lv.Grid(25, 45, 514, 446, Color.White, 19, false);
            Lv.AddCol(grid, "序号", 51);
            Lv.AddCol(grid, "模块名称", 210);
            Lv.AddCol(grid, "卡号/串口号", 126);
            Lv.AddCol(grid, "自检结果", 121);
            grid.CellFormatting += delegate(object s, DataGridViewCellFormattingEventArgs e)
            {
                if (e.ColumnIndex != 3 || e.Value == null) return;
                string v = Convert.ToString(e.Value);
                if (v == "PASS") e.CellStyle.BackColor = Lv.PassGreen;
                else if (v == "FAIL") e.CellStyle.BackColor = Lv.FailRed;
                else e.CellStyle.BackColor = Lv.WaitYellow;
                e.CellStyle.ForeColor = Color.Black;
            };
            Add(grid);

            Button ok = LvButton("确 定", 334, 539, 73, 27);
            Button exit = LvButton("退 出", 444, 539, 73, 27);
            ok.Click += delegate(object s, EventArgs e) { RunTest(); };
            exit.Click += delegate(object s, EventArgs e) { Close(); };
            Add(ok); Add(exit);

            BuildModules();
            RunTest();
        }

        protected override void PaintBg(Graphics g)
        {
            Lv.PaintChrome(g, PanelW, PanelH, 47, 0);
        }

        private static Button LvButton(string text, int x, int y, int w, int h)
        {
            Button b = new Button();
            b.Text = text;
            b.SetBounds(x, y, w, h);
            b.Font = new Font("宋体", 12f);
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderColor = Color.FromArgb(140, 140, 140);
            b.BackColor = Color.FromArgb(240, 240, 240);
            return b;
        }

        // 模块清单：程控电源 + PXI 各板卡（与原面板 4 行一致）
        private void BuildModules()
        {
            modules.Clear();
            string com = App.IniGet("串口", "电源");
            if (com.Length == 0) com = "COM11";
            modules.Add(new string[] { "程控电源", com });

            string[] kinds = new string[] { "AI", "DI", "AO", "DO" };
            List<string> seen = new List<string>();
            for (int k = 0; k < kinds.Length; k++)
            {
                List<SignalDef> list = IoConfig.Of(kinds[k]);
                for (int i = 0; i < list.Count; i++)
                {
                    string b = list[i].Board;
                    if (b.Length == 0 || b == "N/C" || seen.Contains(b)) continue;
                    seen.Add(b);
                    modules.Add(new string[] { BoardName(b), b });
                }
            }
        }

        private static string BoardName(string board)
        {
            if (board == "Dev1") return "PXIe-4302";
            if (board == "Dev4") return "PXI-6515";
            if (board == "Dev5") return "PXI-6515_2";
            return board;
        }

        private void RunTest()
        {
            DataTable t = new DataTable("自检");
            t.Columns.Add("序号"); t.Columns.Add("模块名称");
            t.Columns.Add("卡号/串口号"); t.Columns.Add("自检结果");
            List<string> results = new List<string>();
            for (int i = 0; i < modules.Count; i++)
            {
                DataRow r = t.NewRow();
                r[0] = (i + 1).ToString();
                r[1] = modules[i][0];
                r[2] = modules[i][1];
                string res = Check(i, modules[i][1]);
                r[3] = res;
                results.Add(res);
                t.Rows.Add(r);
            }
            grid.DataSource = t;
            App.Log("板卡自检完成：" + results.Count + " 项");
        }

        private static string Check(int index, string port)
        {
            if (index == 0) return Devices.Power.Link.Simulated ? "FAIL" : "PASS";
            string[] kinds = new string[] { "AI", "DI", "AO", "DO" };
            for (int k = 0; k < kinds.Length; k++)
            {
                List<SignalDef> list = IoConfig.Of(kinds[k]);
                for (int i = 0; i < list.Count; i++)
                {
                    if (list[i].Board != port) continue;
                    if (VarBus.Get(list[i].Name) != null) return "PASS";
                }
            }
            return "FAIL";
        }
    }

    // ============================ 关于 ============================
    public sealed class AboutForm : LvDialog
    {
        public AboutForm() : base("关于", 552, 457)
        {
            Add(Lv.PicBox("banner", 78, 2, 410, 102));

            // 原面板右下：错误输出簇
            Add(Lv.Text("错误输出", 272, 330, 120, 18));
            Panel box = Lv.ErrorCluster(272, 348, 158, 106);
            Add(box);
            box.Controls.Add(Lv.Text("状 态", 4, 0, 62, 20));
            box.Controls.Add(Lv.Text("代 码", 66, 0, 62, 20));
            Panel led = new Panel();
            led.SetBounds(8, 24, 16, 16);
            led.BackColor = Color.White;
            led.BorderStyle = BorderStyle.FixedSingle;
            box.Controls.Add(led);
            Label okMark = new Label();
            okMark.Text = "\u2714";
            okMark.ForeColor = Color.FromArgb(0, 128, 0);
            okMark.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            okMark.SetBounds(7, 20, 18, 18);
            okMark.BackColor = Color.Transparent;
            box.Controls.Add(okMark);
            Panel code = new Panel();
            code.SetBounds(78, 22, 60, 22);
            code.BackColor = Color.White;
            code.BorderStyle = BorderStyle.FixedSingle;
            box.Controls.Add(code);
            Label codeVal = new Label();
            codeVal.Text = "0";
            codeVal.SetBounds(2, 2, 54, 18);
            codeVal.Font = Lv.CFont(15);
            codeVal.BackColor = Color.Transparent;
            code.Controls.Add(codeVal);
            box.Controls.Add(Lv.Text("源", 4, 46, 24, 16));
            Panel src = new Panel();
            src.SetBounds(6, 62, 144, 38);
            src.BackColor = Color.White;
            src.BorderStyle = BorderStyle.FixedSingle;
            box.Controls.Add(src);

            Button ok = new Button();
            ok.Text = "确 定";
            ok.SetBounds(20, 414, 73, 27);
            ok.Font = new Font("宋体", 12f);
            ok.FlatStyle = FlatStyle.Flat;
            ok.FlatAppearance.BorderColor = Color.FromArgb(140, 140, 140);
            ok.BackColor = Color.FromArgb(240, 240, 240);
            ok.Click += delegate(object s, EventArgs e) { Close(); };
            Add(ok);
        }

        protected override void PaintBg(Graphics g)
        {
            Lv.PaintWhite(g, PanelW, PanelH);
            using (SolidBrush b = new SolidBrush(Lv.CyanLight)) g.FillRectangle(b, 2, 113, PanelW - 4, 84);
            using (SolidBrush b = new SolidBrush(Lv.Violet)) g.FillRectangle(b, 2, 197, PanelW - 4, 20);
            using (SolidBrush b = new SolidBrush(Lv.BlueLight)) g.FillRectangle(b, 2, 217, PanelW - 4, 94);
            using (SolidBrush b = new SolidBrush(Lv.Gray)) g.FillRectangle(b, 2, 311, PanelW - 4, PanelH - 313);
        }
    }
}
