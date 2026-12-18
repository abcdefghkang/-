using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace ProductCtrl
{
    // ============================================================
    // 全局变量监视（替代原工程「全局变量」VI 的查看功能）
    //   列出 VarBus 全部变量的 名称 / 值 / 类型 / 单位 / 来源 / 更新时刻 / 版本
    //   500ms 轮询，靠 VarBus.TotalVersion 变化检测，无变化不重建表格
    // ============================================================
    public sealed class VarMonitorForm : Form
    {
        private readonly DataGridView grid;
        private readonly TextBox filter;
        private readonly Label stat;
        private readonly CheckBox pause;
        private readonly Timer timer;
        private long lastVersion = -1;
        private static VarMonitorForm instance;

        public static void ShowWindow(IWin32Window owner)
        {
            if (instance == null || instance.IsDisposed)
            {
                instance = new VarMonitorForm();
                instance.Show(owner);
            }
            else
            {
                instance.Activate();
            }
        }

        public VarMonitorForm()
        {
            Text = "全局变量监视";
            ClientSize = new Size(1100, 640);
            StartPosition = FormStartPosition.CenterParent;
            Font = new Font("Microsoft YaHei", 13f, GraphicsUnit.Pixel);
            BackColor = Ui.Face;

            Panel bar = new Panel();
            bar.Dock = DockStyle.Top;
            bar.Height = 38;
            bar.BackColor = Ui.Head;

            bar.Controls.Add(LabelAt("过滤：", 8, 7, 60));
            filter = new TextBox();
            filter.SetBounds(68, 6, 196, 26);
            filter.TextChanged += delegate { RefreshGrid(true); };
            bar.Controls.Add(filter);

            pause = new CheckBox();
            pause.Text = "暂停刷新";
            pause.SetBounds(274, 7, 84, 24);
            pause.CheckedChanged += delegate { if (!pause.Checked) RefreshGrid(true); };
            bar.Controls.Add(pause);

            Button now = new Button();
            now.Text = "立即刷新";
            now.SetBounds(366, 5, 80, 28);
            now.Click += delegate { RefreshGrid(true); };
            bar.Controls.Add(now);

            stat = LabelAt("", 456, 7, 616);
            bar.Controls.Add(stat);

            grid = new DataGridView();
            grid.Dock = DockStyle.Fill;
            grid.BackgroundColor = Color.White;
            grid.BorderStyle = BorderStyle.None;
            grid.ReadOnly = true;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.AllowUserToResizeRows = false;
            grid.RowHeadersVisible = false;
            grid.MultiSelect = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.AutoGenerateColumns = false;
            grid.EnableHeadersVisualStyles = false;
            grid.ColumnHeadersHeight = 28;
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            grid.RowTemplate.Height = 24;
            grid.GridColor = Ui.Line;
            grid.ColumnHeadersDefaultCellStyle.BackColor = Ui.Head;
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Ui.Nav;
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Microsoft YaHei", 13f, FontStyle.Bold, GraphicsUnit.Pixel);
            grid.DefaultCellStyle.Font = new Font("Microsoft YaHei", 13f, GraphicsUnit.Pixel);
            grid.DefaultCellStyle.ForeColor = Ui.Text;
            grid.DefaultCellStyle.BackColor = Color.White;
            grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(210, 230, 250);
            grid.DefaultCellStyle.SelectionForeColor = Ui.Text;
            Col("变量名", 250);
            Col("值", 190);
            Col("类型", 60);
            Col("单位", 64);
            Col("来源", 96);
            Col("更新时刻", 150);
            Col("版本", 60);
            Controls.Add(grid);

            Panel bottom = new Panel();
            bottom.Dock = DockStyle.Bottom;
            bottom.Height = 28;
            bottom.BackColor = Ui.Head;
            Controls.Add(bottom);
            Label tip = LabelAt("提示：双击行可复制「变量名 = 值」到剪贴板", 8, 5, 500);
            bottom.Controls.Add(tip);

            // 停靠顺序：后添加者先布局，保证顶部工具条不被 Fill 的表格盖住
            Controls.Add(bar);

            grid.CellDoubleClick += delegate(object s, DataGridViewCellEventArgs e)
            {
                if (e.RowIndex < 0) return;
                DataGridViewRow r = grid.Rows[e.RowIndex];
                string text = Convert.ToString(r.Cells[0].Value) + " = " + Convert.ToString(r.Cells[1].Value);
                try { Clipboard.SetText(text); } catch { }
            };

            timer = new Timer();
            timer.Interval = 500;
            timer.Tick += delegate { RefreshGrid(false); };
            timer.Start();
            RefreshGrid(true);
        }

        private static Label LabelAt(string text, int x, int y, int w)
        {
            Label l = new Label();
            l.Text = text;
            l.SetBounds(x, y, w, 24);
            l.TextAlign = ContentAlignment.MiddleLeft;
            l.BackColor = Color.Transparent;
            return l;
        }

        private void Col(string name, int w)
        {
            int i = grid.Columns.Add(name, name);
            grid.Columns[i].Width = w;
            grid.Columns[i].SortMode = DataGridViewColumnSortMode.NotSortable;
            grid.Columns[i].Resizable = DataGridViewTriState.False;
        }

        private void RefreshGrid(bool force)
        {
            long ver = VarBus.TotalVersion;
            if (!force && ver == lastVersion) return;
            lastVersion = ver;

            List<VarInfo> list = VarBus.Snapshot();
            string key = filter.Text.Trim();
            int first = -1;
            try { if (grid.Rows.Count > 0) first = grid.FirstDisplayedScrollingRowIndex; } catch { first = -1; }

            grid.SuspendLayout();
            grid.Rows.Clear();
            int shown = 0;
            for (int i = 0; i < list.Count; i++)
            {
                VarInfo it = list[i];
                if (key.Length > 0 && it.Name.IndexOf(key, StringComparison.OrdinalIgnoreCase) < 0) continue;
                int r = grid.Rows.Add(it.Name, Format(it.Value), it.Kind, it.Unit, it.Source,
                    it.Time.ToString("HH:mm:ss.fff"), it.Version.ToString());
                DataGridViewRow row = grid.Rows[r];
                if (it.Value is bool)
                {
                    row.DefaultCellStyle.BackColor = ((bool)it.Value)
                        ? Color.FromArgb(214, 240, 214) : Color.FromArgb(236, 236, 236);
                }
                shown++;
            }
            grid.ResumeLayout();
            if (first >= 0 && grid.Rows.Count > first)
            {
                try { grid.FirstDisplayedScrollingRowIndex = first; } catch { }
            }
            stat.Text = "变量 " + list.Count + " 个 / 显示 " + shown + " 行 / 刷新 " +
                DateTime.Now.ToString("HH:mm:ss");
        }

        private static string Format(object v)
        {
            if (v == null) return "";
            if (v is double) return ((double)v).ToString("0.###");
            if (v is bool) return ((bool)v) ? "TRUE" : "FALSE";
            return Convert.ToString(v);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            timer.Stop();
            instance = null;
            base.OnFormClosed(e);
        }
    }
}
