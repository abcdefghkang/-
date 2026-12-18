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

        // 顶栏横幅：蓝底 + 白色标识 + 产品名/公司名（不再使用带厂商字样的图片）
        public static Panel Banner(int x, int y, int w, int h)
        {
            Panel p = new Panel();
            p.SetBounds(x, y, w, h);
            p.BackColor = Color.FromArgb(41, 171, 226);
            p.Paint += delegate(object s, PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                Rectangle r = ((Control)s).ClientRectangle;
                using (System.Drawing.Drawing2D.LinearGradientBrush b =
                    new System.Drawing.Drawing2D.LinearGradientBrush(
                        Rectangle.Inflate(r, 0, 0), Color.FromArgb(58, 183, 235), Color.FromArgb(20, 118, 178),
                        System.Drawing.Drawing2D.LinearGradientMode.Vertical))
                    g.FillRectangle(b, r);
                // 左侧圆形标识：白圈 + 三道渐变白条
                int d = Math.Min(h - 22, 64);
                int cx = 28, cy = (h - d) / 2;
                using (Pen pen = new Pen(Color.White, 3f)) g.DrawEllipse(pen, cx, cy, d, d);
                using (SolidBrush wb = new SolidBrush(Color.White))
                {
                    g.FillRectangle(wb, cx + 14, cy + 16, d - 28, 5);
                    g.FillRectangle(wb, cx + 18, cy + 28, d - 36, 5);
                    g.FillRectangle(wb, cx + 24, cy + 40, d - 48, 5);
                }
                int tx = cx + d + 16;
                using (Font f1 = new Font("微软雅黑", 24f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (Font f2 = new Font("微软雅黑", 16f, FontStyle.Regular, GraphicsUnit.Pixel))
                using (SolidBrush tb = new SolidBrush(Color.White))
                {
                    g.DrawString("产品测控软件", f1, tb, tx, h / 2 - 34);
                    g.DrawString("成都联创思博科技有限公司", f2, tb, tx, h / 2 + 4);
                }
            };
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

    // ============================================================
    // 系统弹窗统一布局辅助（微软雅黑 + TableLayoutPanel 自适应，
    // 替代原 LabVIEW 绝对坐标像素还原：不改业务，只保证不截断/不重叠）
    // ============================================================
    internal static class Dlg
    {
        public static void Init(Form f, string title, int w, int h)
        {
            f.Text = title;
            f.ClientSize = new Size(w, h);
            f.StartPosition = FormStartPosition.CenterParent;
            f.FormBorderStyle = FormBorderStyle.FixedDialog;
            f.MaximizeBox = false;
            f.MinimizeBox = false;
            f.ShowInTaskbar = false;
            f.AutoScaleMode = AutoScaleMode.None;
            f.BackColor = Ui.Face;
            f.Font = Ui.FS;
            f.ForeColor = Ui.Text;
            f.Padding = new Padding(0);
        }

        // 三段式根布局：标题条 / 自适应主体 / 底部按钮条（高度为 0 则不显示底条）
        public static TableLayoutPanel Root(Form f, string head, int headH, int footH)
        {
            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.ColumnCount = 1;
            root.ColumnStyles.Clear();
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            root.RowCount = 3;
            root.RowStyles.Clear();
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, headH));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, footH));
            root.Controls.Add(Head(head), 0, 0);
            f.Controls.Add(root);
            return root;
        }

        public static Panel Head(string title)
        {
            Panel p = new Panel();
            p.Dock = DockStyle.Fill;
            p.BackColor = Ui.Head;
            System.Windows.Forms.Label l = new System.Windows.Forms.Label();
            l.Dock = DockStyle.Fill;
            l.Text = title;
            l.Font = Ui.FB;
            l.ForeColor = Ui.Nav;
            l.TextAlign = ContentAlignment.MiddleLeft;
            l.Padding = new Padding(12, 0, 0, 0);
            p.Controls.Add(l);
            p.Paint += delegate(object s, PaintEventArgs e)
            {
                e.Graphics.DrawLine(Pens.Gray, 0, p.Height - 1, p.Width, p.Height - 1);
            };
            return p;
        }

        public static GroupBox Group(string title)
        {
            GroupBox g = new GroupBox();
            g.Text = title;
            g.Dock = DockStyle.Fill;
            g.Font = Ui.FS;
            g.ForeColor = Ui.Nav;
            g.BackColor = Ui.Face;
            g.Padding = new Padding(10, 8, 10, 8);
            return g;
        }

        public static System.Windows.Forms.Label Cap(string text, bool bold)
        {
            System.Windows.Forms.Label l = new System.Windows.Forms.Label();
            l.Text = text;
            l.Font = bold ? Ui.FB : Ui.FS;
            l.ForeColor = bold ? Ui.Nav : Ui.Text;
            l.AutoSize = false;
            l.Dock = DockStyle.Fill;
            l.TextAlign = ContentAlignment.MiddleLeft;
            l.UseCompatibleTextRendering = false;
            return l;
        }

        public static System.Windows.Forms.Label Value(string text)
        {
            System.Windows.Forms.Label l = Cap(text, false);
            l.BackColor = Color.FromArgb(246, 246, 246);
            l.BorderStyle = BorderStyle.FixedSingle;
            l.Padding = new Padding(6, 0, 0, 0);
            return l;
        }

        public static System.Windows.Forms.TextBox Edit(string text)
        {
            System.Windows.Forms.TextBox t = new System.Windows.Forms.TextBox();
            t.Text = text;
            t.Font = Ui.FS;
            t.BorderStyle = BorderStyle.FixedSingle;
            t.BackColor = Color.White;
            t.ForeColor = Ui.Text;
            t.Margin = new Padding(0, 4, 4, 4);
            return t;
        }

        public static System.Windows.Forms.Button Btn(string text, int w)
        {
            System.Windows.Forms.Button b = new System.Windows.Forms.Button();
            b.Text = text;
            b.Width = w;
            b.Height = 30;
            b.Font = Ui.FS;
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderColor = Ui.Sh;
            b.BackColor = Color.FromArgb(238, 238, 238);
            b.ForeColor = Ui.Text;
            b.Cursor = Cursors.Hand;
            b.Margin = new Padding(4, 4, 4, 4);
            return b;
        }

        public static TableLayoutPanel Table(int rows, int cols, int rowH)
        {
            TableLayoutPanel t = new TableLayoutPanel();
            t.Dock = DockStyle.Fill;
            t.ColumnCount = cols;
            t.RowCount = rows;
            // 设置行列数时会自动生成默认样式，必须先清空，否则尺寸按双倍行列计算导致裁切
            t.ColumnStyles.Clear();
            t.RowStyles.Clear();
            for (int i = 0; i < cols; i++) t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / cols));
            for (int i = 0; i < rows; i++) t.RowStyles.Add(new RowStyle(SizeType.Absolute, rowH));
            return t;
        }

        public static DataGridView Grid()
        {
            DataGridView g = new DataGridView();
            g.Dock = DockStyle.Fill;
            g.ReadOnly = true;
            g.AllowUserToAddRows = false;
            g.AllowUserToDeleteRows = false;
            g.RowHeadersVisible = false;
            g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            g.BackgroundColor = Color.White;
            g.GridColor = Ui.Line;
            g.BorderStyle = BorderStyle.FixedSingle;
            g.Font = new Font("Microsoft YaHei", 14f, GraphicsUnit.Pixel);
            g.RowTemplate.Height = 28;
            g.ColumnHeadersHeight = 30;
            g.EnableHeadersVisualStyles = false;
            g.ColumnHeadersDefaultCellStyle.BackColor = Ui.Head;
            g.ColumnHeadersDefaultCellStyle.ForeColor = Ui.Nav;
            g.ColumnHeadersDefaultCellStyle.Font = new Font("Microsoft YaHei", 14f, FontStyle.Bold, GraphicsUnit.Pixel);
            g.DefaultCellStyle.BackColor = Color.White;
            g.DefaultCellStyle.ForeColor = Ui.Text;
            g.DefaultCellStyle.SelectionBackColor = Color.FromArgb(210, 230, 250);
            g.DefaultCellStyle.SelectionForeColor = Ui.Text;
            g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            g.MultiSelect = false;
            return g;
        }

        // 固定高度的单行容器：按列宽比例排布标签/输入框/按钮，行间互不牵连
        public static TableLayoutPanel Row(int c1, int c2, int c3, int h)
        {
            TableLayoutPanel t = new TableLayoutPanel();
            t.Dock = DockStyle.Top;
            t.Height = h;
            t.Margin = new Padding(0, 2, 0, 2);
            t.ColumnCount = c3 > 0 ? 3 : 2;
            t.RowCount = 1;
            t.ColumnStyles.Clear();
            t.RowStyles.Clear();
            float sum = c1 + c2 + (c3 > 0 ? c3 : 0);
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f * c1 / sum));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f * c2 / sum));
            if (c3 > 0) t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f * c3 / sum));
            t.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            return t;
        }

        // Dock.Top 按 z-order 逆序停靠：倒序添加，视觉顺序与传入顺序一致
        public static void Stack(Control parent, params Control[] rows)
        {
            for (int i = rows.Length - 1; i >= 0; i--) parent.Controls.Add(rows[i]);
        }

        public static void AddCol(DataGridView g, string name, int weight)
        {
            int i = g.Columns.Add(name, name);
            g.Columns[i].DataPropertyName = name;
            g.Columns[i].FillWeight = weight;
            g.Columns[i].SortMode = DataGridViewColumnSortMode.NotSortable;
        }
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
                using (SolidBrush b = new SolidBrush(Color.FromArgb(240, 246, 250)))
                    g.FillRectangle(b, 0, 113, 552, 203);
            };
            Controls.Add(c);
            c.Controls.Add(Lv.Banner(78, 2, 410, 102));

            // 下方半屏原来完全空白，补上启动进度与版本/版权信息
            Label load = Lv.Text("正在初始化系统…", 0, 132, 552, 26);
            load.TextAlign = ContentAlignment.MiddleCenter;
            load.Font = new Font("微软雅黑", 15f, FontStyle.Regular, GraphicsUnit.Pixel);
            load.ForeColor = Color.FromArgb(30, 80, 120);
            c.Controls.Add(load);

            Label step = Lv.Text("读取系统配置 / 数据库表 / 协议定义与板卡通道", 0, 160, 552, 20);
            step.TextAlign = ContentAlignment.MiddleCenter;
            step.Font = new Font("微软雅黑", 13f, FontStyle.Regular, GraphicsUnit.Pixel);
            step.ForeColor = Color.FromArgb(110, 130, 145);
            c.Controls.Add(step);

            Label ver = Lv.Text("版本 V1.0  ·  2026", 0, 252, 552, 20);
            ver.TextAlign = ContentAlignment.MiddleCenter;
            ver.Font = new Font("微软雅黑", 13f, FontStyle.Regular, GraphicsUnit.Pixel);
            ver.ForeColor = Color.FromArgb(90, 120, 145);
            c.Controls.Add(ver);

            Label foot = Lv.Text("© 2026 成都联创思博科技有限公司", 0, 280, 552, 20);
            foot.TextAlign = ContentAlignment.MiddleCenter;
            foot.Font = new Font("微软雅黑", 12f, FontStyle.Regular, GraphicsUnit.Pixel);
            foot.ForeColor = Color.FromArgb(150, 150, 150);
            c.Controls.Add(foot);
        }
    }

    // ======================== 协议版本选择 ========================
    public class VersionSelectForm : Form
    {
        // 卡片名称 / 写入键 / 收发报文规则 全部来自可编辑数据库「协议版本规则表」
        // （工程根 协议库\TestData.mdb），由 VersionRules 统一加载；表不可用时有内置兜底。
        // 用户在 Access 里改表名或规则，重启软件后卡片与通讯规则同步生效。
        public string SelectedVersion = "";   // 要写入数据库的版本值（如 1B/128/20A）；新协议为版本键（2019/2034）
        public string SelectedText = "";      // 卡片显示文字
        public bool SelectedNew = false;      // true=选中的是新协议版本（2019 / 2034）

        public VersionSelectForm()
        {
            // 老协议 7 个 + 新协议 2 个同框列出：老协议写「协议版本加载」表，
            // 新协议切到对应的 2019/2034 新界面（429 信号按新协议展示）
            Dlg.Init(this, "电子控制器协议版本选择", 780, 600);
            // 登录后立即弹出，此时无可用父窗体，CenterParent 会落到屏幕左上角(0,0)，
            // 故用 CenterScreen 保证每次都在屏幕中央。
            this.StartPosition = FormStartPosition.CenterScreen;
            List<VersionRule> cards = VersionRules.Cards();
            // 老软件完整版不兼容 2019/2034：新协议已拆为独立 exe，选择框只列老工程 7 个控制器版本
            List<NewProtocolVersion> news = new List<NewProtocolVersion>();
            if (App.NewProtoEnabled)
            {
                NewProtocolVersions.Ensure();
                news = NewProtocolVersions.Items;
            }
            int oldCount = cards.Count;
            int newCount = news.Count;
            // 当前生效协议（高亮对应卡片；由协议库「协议版本状态」表 + 协议版本加载表决定）
            bool curIsNew = ProtocolState.IsNew;
            string curOldKey = "";
            string curOldName = "";
            if (!curIsNew)
            {
                try
                {
                    curOldKey = CommHub.ProtocolVersion;
                    if (string.IsNullOrEmpty(curOldKey)) curOldKey = CommHub.ReadProtocolVersion();
                    VersionRule cvr = VersionRules.ByKey(curOldKey);
                    curOldName = ProtocolState.OldName.Length > 0 ? ProtocolState.OldName
                               : (cvr != null ? cvr.Name : "");
                }
                catch { }
            }
            string curName = "";
            try { curName = ProtocolState.CurrentDisplayName(); } catch { }
            TableLayoutPanel root = Dlg.Root(this, "电子控制器协议版本选择 · 点击卡片即真切换协议", 34, 0);

            Panel body = new Panel();
            body.Dock = DockStyle.Fill;
            body.Padding = new Padding(12, 6, 12, 12);
            root.Controls.Add(body, 0, 1);

            string hintText = newCount > 0
                ? "老协议 " + oldCount + " 个 + 新协议 " + newCount + " 个，点击即真切换（当前：" + curName + "）"
                : "共 " + oldCount + " 个协议版本，点击即切换（当前：" + curName + "）";
            System.Windows.Forms.Label hint = Dlg.Cap(hintText, false);
            hint.TextAlign = ContentAlignment.MiddleCenter;
            hint.ForeColor = Ui.Sub;
            hint.Dock = DockStyle.Top;
            hint.Height = 28;

            const int cols = 3;
            int rowsOld = (oldCount + cols - 1) / cols;
            if (rowsOld < 1) rowsOld = 1;
            int rowsNew = (newCount + cols - 1) / cols;

            TableLayoutPanel grid = new TableLayoutPanel();
            grid.Dock = DockStyle.Fill;
            grid.ColumnCount = cols;
            grid.RowCount = 1 + rowsOld + (newCount > 0 ? 1 + rowsNew : 0);
            grid.ColumnStyles.Clear();
            grid.RowStyles.Clear();
            for (int i = 0; i < cols; i++)
                grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / cols));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 30f));           // 老协议标题
            for (int i = 0; i < rowsOld; i++)
                grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            if (newCount > 0)
            {
                grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 30f));       // 新协议标题
                for (int i = 0; i < rowsNew; i++)
                    grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            }
            // 先加 Fill 再加 Top：提示条固定在上方，卡片网格占满其余空间
            body.Controls.Add(grid);
            body.Controls.Add(hint);

            System.Windows.Forms.Label hOld = SectionCap("老协议版本 · 控制器报文规则（" + oldCount + " 个）");
            grid.Controls.Add(hOld, 0, 0);
            grid.SetColumnSpan(hOld, cols);

            Button def = null;
            for (int i = 0; i < oldCount; i++)
            {
                VersionRule rule = cards[i];
                Button b = Card(rule.Name);
                b.Tag = rule;
                b.Click += delegate(object s, EventArgs e)
                {
                    VersionRule r = (VersionRule)((Button)s).Tag;
                    SelectedNew = false;
                    SelectedText = r.Name;
                    SelectedVersion = r.Key;
                    DialogResult = DialogResult.OK;
                    Close();
                };
                grid.Controls.Add(b, i % cols, 1 + i / cols);
                if (!curIsNew && (curOldName.Length > 0 ? rule.Name == curOldName : rule.Key == curOldKey))
                    MarkCurrent(b);
                if (rule.Key == "20A_C") def = b;
            }
            if (newCount > 0)
            {
                int hr = 1 + rowsOld;
                System.Windows.Forms.Label hNew = SectionCap("新协议版本 · 429 信号版本（" + newCount + " 个）");
                grid.Controls.Add(hNew, 0, hr);
                grid.SetColumnSpan(hNew, cols);
                for (int j = 0; j < newCount; j++)
                {
                    NewProtocolVersion nv = news[j];
                    Button b = Card(nv.Name);
                    b.Tag = nv;
                    b.Click += delegate(object s, EventArgs e)
                    {
                        NewProtocolVersion n = (NewProtocolVersion)((Button)s).Tag;
                        SelectedNew = true;
                        SelectedText = n.Name;
                        SelectedVersion = n.Key;
                        DialogResult = DialogResult.OK;
                        Close();
                    };
                    grid.Controls.Add(b, j % cols, hr + 1 + j / cols);
                    if (curIsNew && nv.Key == ProtocolState.NewKey) MarkCurrent(b);
                }
            }
            // 取消按钮已去掉：卡片数量 = 协议版本数量（老 7 + 新 2），与原工程一致
            if (def != null) AcceptButton = def;
        }

        private static System.Windows.Forms.Label SectionCap(string text)
        {
            System.Windows.Forms.Label l = new System.Windows.Forms.Label();
            l.Text = text;
            l.Font = new Font("Microsoft YaHei", 15f, FontStyle.Bold, GraphicsUnit.Pixel);
            l.ForeColor = Ui.Nav;
            l.BackColor = Color.Transparent;
            l.TextAlign = ContentAlignment.MiddleLeft;
            l.Dock = DockStyle.Fill;
            l.Margin = new Padding(6, 4, 6, 2);
            return l;
        }

        private Button Card(string text)
        {
            Button b = new Button();
            b.Text = text;
            b.Dock = DockStyle.Fill;
            b.Margin = new Padding(6);
            b.Font = new Font("Microsoft YaHei", 15f, GraphicsUnit.Pixel);
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderColor = Ui.Sh2;
            b.FlatAppearance.BorderSize = 1;
            b.BackColor = Color.White;
            b.ForeColor = Ui.Text;
            b.Cursor = Cursors.Hand;
            b.MouseEnter += delegate { b.BackColor = Color.FromArgb(228, 240, 252); };
            b.MouseLeave += delegate { if (b.AccessibleDescription != "cur") b.BackColor = Color.White; };
            return b;
        }

        // 当前生效协议的卡片：浅蓝底 + 深蓝粗边框 + 粗体（不改文字长度，避免长名折行）
        private static void MarkCurrent(Button b)
        {
            b.AccessibleDescription = "cur";
            b.BackColor = Color.FromArgb(228, 240, 252);
            b.FlatAppearance.BorderColor = Ui.Nav;
            b.FlatAppearance.BorderSize = 2;
            b.Font = new Font("Microsoft YaHei", 15f, FontStyle.Bold, GraphicsUnit.Pixel);
        }
    }

    // ============================ 登录 ============================
    public class LoginForm : Form
    {
        private ComboBox cbUser;
        private TextBox tbPass;
        private CheckBox ckRemember;
        private RadioButton rbRealtime, rbSimulate;
        public UserInfo Result = null;

        public LoginForm()
        {
            Text = "成都联创思博科技有限公司 - 产品测控软件";
            ClientSize = new Size(660, 420);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false;
            Font = Lv.CFont(16);
            BackColor = Color.White;

            LvCanvas c = new LvCanvas();
            c.Dock = DockStyle.Fill;
            c.BackColor = Color.White;
            c.Painter = delegate(Graphics g) { Lv.PaintWhite(g, 660, 420); };
            Controls.Add(c);

            // ---- 顶部横幅：产品名 + 公司名 ----
            c.Controls.Add(Lv.Banner(0, 0, 660, 96));

            // ---- 用户名（可从用户表下拉选，也可直接输入）----
            c.Controls.Add(Cap("用户名：", 150));
            cbUser = new ComboBox();
            cbUser.DropDownStyle = ComboBoxStyle.DropDown;
            cbUser.Font = Lv.CFont(16);
            cbUser.SetBounds(244, 148, 270, 30);
            DataTable ut = App.Table("01_用户管理");
            if (ut != null)
                foreach (DataRow r in ut.Rows)
                {
                    string n = Convert.ToString(r["用户名"]).Trim();
                    if (n.Length > 0 && !cbUser.Items.Contains(n)) cbUser.Items.Add(n);
                }
            c.Controls.Add(cbUser);

            // ---- 密码 ----
            c.Controls.Add(Cap("密　码：", 206));
            tbPass = Input(c, 244, 204, 270, 34);
            tbPass.UseSystemPasswordChar = true;

            // ---- 记住密码（默认勾选，与原工程一致）----
            ckRemember = new CheckBox();
            ckRemember.Text = "记住密码";
            ckRemember.Font = Lv.CFont(15);
            ckRemember.SetBounds(244, 252, 130, 24);
            ckRemember.BackColor = Color.Transparent;
            ckRemember.Checked = true;
            c.Controls.Add(ckRemember);

            // ---- 通讯模式：默认实时采集，可选数据模拟（仅登录时选择，登录后菜单仍可切换）----
            Label capMode = new Label();
            capMode.Text = "通讯模式：";
            capMode.SetBounds(392, 255, 84, 22);
            capMode.Font = Lv.CFont(14);
            capMode.BackColor = Color.Transparent;
            capMode.TextAlign = ContentAlignment.MiddleRight;
            c.Controls.Add(capMode);

            rbRealtime = new RadioButton();
            rbRealtime.Text = "实时采集";
            rbRealtime.SetBounds(482, 252, 84, 26);
            rbRealtime.Font = Lv.CFont(14);
            rbRealtime.BackColor = Color.Transparent;
            rbRealtime.AutoSize = false;
            rbRealtime.Checked = !App.SimulateMode;
            c.Controls.Add(rbRealtime);

            rbSimulate = new RadioButton();
            rbSimulate.Text = "数据模拟";
            rbSimulate.SetBounds(566, 252, 84, 26);
            rbSimulate.Font = Lv.CFont(14);
            rbSimulate.BackColor = Color.Transparent;
            rbSimulate.AutoSize = false;
            rbSimulate.Checked = App.SimulateMode;
            c.Controls.Add(rbSimulate);

            // ---- 登录 / 取消 ----
            Button ok = LvButton("登 录", 200, 300, 124, 38);
            Button cancel = LvButton("取 消", 336, 300, 124, 38);
            ok.Click += delegate(object s, EventArgs e) { DoLogin(); };
            cancel.Click += delegate(object s, EventArgs e)
            {
                DialogResult = DialogResult.Cancel;
                Close();
            };
            c.Controls.Add(ok); c.Controls.Add(cancel);

            Label foot = new Label();
            foot.Text = "© 2026 成都联创思博科技有限公司";
            foot.SetBounds(0, 384, 660, 22);
            foot.TextAlign = ContentAlignment.MiddleCenter;
            foot.Font = Lv.CFont(13);
            foot.ForeColor = Color.FromArgb(140, 140, 140);
            foot.BackColor = Color.Transparent;
            c.Controls.Add(foot);

            // ---- 上次记住的用户名 / 密码 ----
            string u, p;
            bool remember;
            LoginStore.Load(out u, out p, out remember);
            cbUser.Text = u.Length > 0 ? u : "admin";
            tbPass.Text = remember && p.Length > 0 ? p : "123456";
            ckRemember.Checked = remember || u.Length == 0;

            AcceptButton = ok;
            CancelButton = cancel;
        }

        // 右侧对齐的输入框说明文字（右边缘统一在 x=238，与输入框起点 244 对齐）
        private static Label Cap(string text, int y)
        {
            return Cap(text, y, 92);
        }

        private static Label Cap(string text, int y, int w)
        {
            Label l = new Label();
            l.Text = text;
            l.SetBounds(238 - w, y, w, 30);
            l.TextAlign = ContentAlignment.MiddleRight;
            l.Font = Lv.CFont(17);
            l.BackColor = Color.Transparent;
            return l;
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
            if (LoginModule.Check(cbUser.Text.Trim(), tbPass.Text, out info, out msg))
            {
                Result = info;
                App.CurrentUser = info;
                UserStats.Record(info.Name);
                // 通讯模式以登录选择为准（默认实时）；此后可在系统菜单手动切换
                App.SimulateMode = rbSimulate != null && rbSimulate.Checked;
                VarBus.Set("SYS.User", info.Name);
                VarBus.Set("SYS.Right", info.Right);
                VarBus.Set("SYS.RunMode", App.RunModeText);
                if (ckRemember.Checked) LoginStore.Save(info.Name, tbPass.Text);
                else LoginStore.Clear();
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
    public sealed class UserSettingForm : Form
    {
        private readonly List<System.Windows.Forms.TextBox> loginBoxes = new List<System.Windows.Forms.TextBox>();

        public UserSettingForm()
        {
            Dlg.Init(this, "用户管理", 800, 480);
            TableLayoutPanel root = Dlg.Root(this, "用户管理 · 登录策略 / 预警门限 / 运行统计", 34, 48);

            Panel body = new Panel();
            body.Dock = DockStyle.Fill;
            body.Padding = new Padding(10, 8, 10, 4);
            root.Controls.Add(body, 0, 1);

            TableLayoutPanel cols = new TableLayoutPanel();
            cols.Dock = DockStyle.Fill;
            cols.ColumnCount = 2;
            cols.ColumnStyles.Clear();
            cols.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 44F));
            cols.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 56F));
            cols.RowCount = 1;
            cols.RowStyles.Clear();
            cols.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            body.Controls.Add(cols);

            // 左列上：登录重试策略
            TableLayoutPanel left = new TableLayoutPanel();
            left.Dock = DockStyle.Fill;
            left.ColumnCount = 1;
            left.ColumnStyles.Clear();
            left.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            left.RowCount = 2;
            left.RowStyles.Clear();
            left.RowStyles.Add(new RowStyle(SizeType.Absolute, 148F));
            left.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            cols.Controls.Add(left, 0, 0);

            GroupBox loginBox = Dlg.Group("登录重试策略");
            Dlg.Stack(loginBox,
                SettingRow("登录重试次数：", "登录重试次数", "0"),
                SettingRow("登录最大重试次数：", "登录最大重试次数", "3"),
                HintRow());
            left.Controls.Add(loginBox, 0, 0);

            // 左列下：当前用户信息（只读，完整显示最近登录时间）
            GroupBox userBox = Dlg.Group("当前用户信息");
            string uname = App.CurrentUser == null ? "" : App.CurrentUser.Name;
            string urole = App.CurrentUser == null ? "" : App.CurrentUser.Right;
            Dlg.Stack(userBox,
                InfoRow("用户名：", uname),
                InfoRow("密    码：", uname.Length == 0 ? "" : "******"),
                InfoRow("最近登录时间：", UserStats.LastLogin(uname)),
                InfoRow("登录次数：", UserStats.Count(uname).ToString()),
                InfoRow("用户权限：", urole));
            left.Controls.Add(userBox, 0, 1);

            // 右列：预警 / 门限 / 运行统计
            GroupBox thBox = Dlg.Group("预警 / 门限 / 运行统计");
            Dlg.Stack(thBox,
                ThreshRow("预警值（时间）", "预警值时间"),
                ThreshRow("预警值（次数）", "预警值次数"),
                ThreshRow("门限值（时间）", "门限值时间"),
                ThreshRow("门限值（次数）", "门限值次数"),
                ThreshRow("运行（时间）", "运行时间"),
                ThreshRow("运行（次数）", "运行次数"));
            cols.Controls.Add(thBox, 1, 0);

            Panel foot = new Panel();
            foot.Dock = DockStyle.Fill;
            System.Windows.Forms.Button close = Dlg.Btn("关 闭", 100);
            close.Dock = DockStyle.Right;
            close.Margin = new Padding(0, 6, 6, 6);
            close.Click += delegate
            {
                // 登录策略两项在关闭时统一写回 VarBus，避免输入后没有保存动作
                for (int i = 0; i < loginBoxes.Count; i++)
                    if (loginBoxes[i].Tag != null) Write((string)loginBoxes[i].Tag, loginBoxes[i]);
                Close();
            };
            foot.Controls.Add(close);
            root.Controls.Add(foot, 0, 2);
            CancelButton = close;
        }

        private static System.Windows.Forms.Label HintRow()
        {
            System.Windows.Forms.Label l = Dlg.Cap("提示：重试次数 ≥ 最大重试次数时自动退出登录", false);
            l.Dock = DockStyle.Top;
            l.Height = 24;
            l.Font = new Font("Microsoft YaHei", 12f, GraphicsUnit.Pixel);
            l.ForeColor = Ui.Sub;
            return l;
        }

        private Control SettingRow(string cap, string key, string def)
        {
            TableLayoutPanel t = Dlg.Row(68, 32, 0, 34);
            t.Controls.Add(Dlg.Cap(cap, true), 0, 0);
            object v = VarBus.Get(key);
            System.Windows.Forms.TextBox tb = Dlg.Edit(v == null ? def : Convert.ToString(v));
            tb.Tag = key;
            t.Controls.Add(tb, 1, 0);
            loginBoxes.Add(tb);
            return t;
        }

        private static Control InfoRow(string cap, string val)
        {
            TableLayoutPanel t = Dlg.Row(40, 60, 0, 34);
            t.Controls.Add(Dlg.Cap(cap, false), 0, 0);
            t.Controls.Add(Dlg.Value(val), 1, 0);
            return t;
        }

        // 一行阈值设置：名称 + 数值框 + 应用按钮；运行统计只读
        private Control ThreshRow(string cap, string key)
        {
            TableLayoutPanel t = Dlg.Row(46, 26, 28, 36);
            t.Controls.Add(Dlg.Cap(cap, false), 0, 0);
            object v = VarBus.Get(key);
            System.Windows.Forms.TextBox tb = Dlg.Edit(v == null ? "0" : Convert.ToString(v));
            tb.Tag = key;
            t.Controls.Add(tb, 1, 0);

            if (key == "运行时间" || key == "运行次数")
            {
                System.Windows.Forms.Label stat = Dlg.Cap("统计值", false);
                stat.ForeColor = Ui.Sub;
                stat.Font = new Font("Microsoft YaHei", 12f, GraphicsUnit.Pixel);
                t.Controls.Add(stat, 2, 0);
                return t;
            }
            System.Windows.Forms.Button apply = Dlg.Btn("应用", 72);
            apply.Height = 26;
            apply.Click += delegate { Write(key, tb); };
            t.Controls.Add(apply, 2, 0);
            return t;
        }

        private static void Write(string key, System.Windows.Forms.TextBox tb)
        {
            double d = 0;
            double.TryParse(tb.Text.Trim(), out d);
            VarBus.Set(key, d, "", "用户管理设置");
        }
    }

    // ========================== 用户管理 ==========================
    public sealed class UserAdminForm : Form
    {
        private readonly DataGridView grid;

        public UserAdminForm()
        {
            Dlg.Init(this, "用户管理", 820, 480);
            TableLayoutPanel root = Dlg.Root(this, "用户管理 · 01_用户管理表", 34, 36);

            Panel body = new Panel();
            body.Dock = DockStyle.Fill;
            body.Padding = new Padding(10, 8, 10, 4);
            root.Controls.Add(body, 0, 1);

            grid = Dlg.Grid();
            Dlg.AddCol(grid, "用户名", 20);
            Dlg.AddCol(grid, "密码", 14);
            Dlg.AddCol(grid, "权限", 16);
            Dlg.AddCol(grid, "登录次数", 14);
            Dlg.AddCol(grid, "最后登录时间", 36);
            body.Controls.Add(grid);

            FlowLayoutPanel bar = new FlowLayoutPanel();
            bar.Dock = DockStyle.Top;
            bar.Height = 42;
            bar.Margin = new Padding(0, 0, 0, 4);
            System.Windows.Forms.Button add = Dlg.Btn("增加用户", 108);
            add.Click += delegate { AddUser(); };
            System.Windows.Forms.Button del = Dlg.Btn("删除用户", 108);
            del.Click += delegate { DelUser(); };
            System.Windows.Forms.Button pwd = Dlg.Btn("修改密码", 108);
            pwd.Click += delegate { ChangePassword(); };
            System.Windows.Forms.Button back = Dlg.Btn("关 闭", 96);
            back.Click += delegate { Close(); };
            bar.Controls.Add(add);
            bar.Controls.Add(del);
            bar.Controls.Add(pwd);
            bar.Controls.Add(back);
            body.Controls.Add(bar);   // 先加 Fill 再加 Top：按钮条固定在表格上方

            Panel foot = new Panel();
            foot.Dock = DockStyle.Fill;
            System.Windows.Forms.Label tip = Dlg.Cap("提示：用户表修改保存在内存，不会写回 TestData.mdb", false);
            tip.Dock = DockStyle.Left;
            tip.AutoSize = true;
            tip.ForeColor = Ui.Sub;
            tip.Font = new Font("Microsoft YaHei", 12f, GraphicsUnit.Pixel);
            foot.Controls.Add(tip);
            root.Controls.Add(foot, 0, 2);
            CancelButton = back;

            Fill();
        }

        private void Fill()
        {
            DataTable t = new DataTable("用户");
            t.Columns.Add("用户名"); t.Columns.Add("密码"); t.Columns.Add("权限");
            t.Columns.Add("登录次数"); t.Columns.Add("最后登录时间");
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
    public sealed class BoardSelfTestForm : Form
    {
        private readonly DataGridView grid;
        private readonly List<string[]> modules = new List<string[]>();

        public BoardSelfTestForm()
        {
            Dlg.Init(this, "板卡自检", 660, 380);
            // 登录后、主界面出现前弹出，此时无可用父窗体；CenterParent 会落到屏幕左上角(0,0)，
            // 与版本选择对话框同理，用 CenterScreen 保证每次都在屏幕中央。
            this.StartPosition = FormStartPosition.CenterScreen;
            TableLayoutPanel root = Dlg.Root(this, "板卡自检 · 程控电源与 PXI 板卡", 34, 48);

            Panel body = new Panel();
            body.Dock = DockStyle.Fill;
            body.Padding = new Padding(10, 8, 10, 4);
            root.Controls.Add(body, 0, 1);

            grid = Dlg.Grid();
            Dlg.AddCol(grid, "序号", 10);
            Dlg.AddCol(grid, "模块名称", 38);
            Dlg.AddCol(grid, "卡号/串口号", 26);
            Dlg.AddCol(grid, "自检结果", 26);
            grid.CellFormatting += delegate(object s, DataGridViewCellFormattingEventArgs e)
            {
                if (e.ColumnIndex != 3 || e.Value == null) return;
                string v = Convert.ToString(e.Value);
                if (v == "PASS")
                {
                    e.CellStyle.BackColor = Color.FromArgb(226, 244, 228);
                    e.CellStyle.ForeColor = Color.FromArgb(0, 128, 0);
                }
                else if (v == "FAIL")
                {
                    e.CellStyle.BackColor = Color.FromArgb(252, 228, 228);
                    e.CellStyle.ForeColor = Color.FromArgb(190, 30, 30);
                }
                else
                {
                    e.CellStyle.BackColor = Color.FromArgb(255, 248, 210);
                    e.CellStyle.ForeColor = Color.FromArgb(160, 110, 0);
                }
            };
            body.Controls.Add(grid);

            Panel foot = new Panel();
            foot.Dock = DockStyle.Fill;
            System.Windows.Forms.Button ok = Dlg.Btn("重新自检", 110);
            ok.Dock = DockStyle.Right;
            ok.Margin = new Padding(0, 6, 6, 6);
            ok.Click += delegate(object s, EventArgs e) { RunTest(); };
            System.Windows.Forms.Button exit = Dlg.Btn("关 闭", 100);
            exit.Dock = DockStyle.Right;
            exit.Margin = new Padding(0, 6, 6, 6);
            exit.Click += delegate(object s, EventArgs e) { Close(); };
            foot.Controls.Add(ok);
            foot.Controls.Add(exit);
            root.Controls.Add(foot, 0, 2);
            CancelButton = exit;

            BuildModules();
            RunTest();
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
            grid.ClearSelection();   // 自检结果只读，默认不选中行，免得第一行序号被选中色盖住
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
    public sealed class AboutForm : Form
    {
        public AboutForm()
        {
            Dlg.Init(this, "关于", 560, 340);
            this.StartPosition = FormStartPosition.CenterScreen;
            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.ColumnCount = 1;
            root.ColumnStyles.Clear();
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            // 与原工程「关于」一致：不加底部按钮条，去掉右下角「确定」，点右上角 X 关闭。
            root.RowCount = 2;
            root.RowStyles.Clear();
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 96F));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            Controls.Add(root);

            root.Controls.Add(Lv.Banner(0, 0, 560, 96), 0, 0);

            Panel body = new Panel();
            body.Dock = DockStyle.Fill;
            body.BackColor = Color.White;
            TableLayoutPanel info = new TableLayoutPanel();
            info.Dock = DockStyle.Fill;
            info.ColumnCount = 1;
            info.ColumnStyles.Clear();
            info.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            info.RowCount = 4;
            info.RowStyles.Clear();
            for (int i = 0; i < 4; i++) info.RowStyles.Add(new RowStyle(SizeType.Percent, 25F));
            info.Controls.Add(AboutLine("产品测控软件", Ui.Text, new Font("Microsoft YaHei", 22f, FontStyle.Bold)), 0, 0);
            info.Controls.Add(AboutLine("版本 1.0.0", Ui.Sub, Ui.FS), 0, 1);
            info.Controls.Add(AboutLine("APSC / RIU 系列产品测控系统", Ui.Sub, Ui.FS), 0, 2);
            info.Controls.Add(AboutLine("成都联创思博科技有限公司", Ui.Nav, Ui.FB), 0, 3);
            body.Controls.Add(info);
            root.Controls.Add(body, 0, 1);
            // 右下角「确定」按钮已去掉（与原工程一致），Esc 关闭窗口。
            CancelButton = null;
        }

        private static System.Windows.Forms.Label AboutLine(string text, Color fg, Font font)
        {
            System.Windows.Forms.Label l = new System.Windows.Forms.Label();
            l.Text = text;
            l.Dock = DockStyle.Fill;
            l.TextAlign = ContentAlignment.MiddleCenter;
            l.Font = font;
            l.ForeColor = fg;
            l.BackColor = Color.Transparent;
            return l;
        }
    }
}

