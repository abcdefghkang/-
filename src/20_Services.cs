using System;
using System.Drawing;
using System.Windows.Forms;

namespace ProductCtrl
{
    // ============================================================
    // 通用输入框（增加用户 / 修改密码等）
    // 界面主体见 21_Dialogs.cs：用户管理 / 板卡自检 / 关于
    // ============================================================
    internal static class Prompt
    {
        // 统一输入框：字体/控件按主界面风格放大，长提示自动换行、宽度自适应。
        public static string Show(IWin32Window owner, string title, string label, string def)
        {
            using (PromptForm f = new PromptForm(title, label, def))
            {
                if (f.ShowDialog(owner) == DialogResult.OK) return f.Value.Trim();
                return null;
            }
        }
    }

    // 可复用的统一输入对话框（也用于界面核对截图）
    public sealed class PromptForm : Form
    {
        private readonly TextBox box;
        public string Value { get { return box == null ? "" : box.Text; } }

        public PromptForm(string title, string label, string def)
        {
            Font font = new Font("Microsoft YaHei", 15f, GraphicsUnit.Pixel);
            int w = Math.Max(460, Math.Min(720, label.Length * 22 + 80));
            Text = title;
            ClientSize = new Size(w, 216);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MinimizeBox = false; MaximizeBox = false;
            Font = font;
            BackColor = Color.FromArgb(245, 248, 251);

            Label l = new Label();
            l.Text = label; l.SetBounds(20, 22, w - 40, 60);
            l.Font = font; l.ForeColor = Color.FromArgb(30, 50, 75);
            Controls.Add(l);

            box = new TextBox();
            box.Text = def; box.SetBounds(20, 92, w - 40, 42);
            box.Font = new Font("Microsoft YaHei", 17f, GraphicsUnit.Pixel);
            box.BorderStyle = BorderStyle.FixedSingle;
            Controls.Add(box);

            Button ok = new Button();
            ok.Text = "确定"; ok.SetBounds(w - 196, 150, 84, 40);
            ok.Font = font; ok.DialogResult = DialogResult.OK;
            Controls.Add(ok);

            Button cancel = new Button();
            cancel.Text = "取消"; cancel.SetBounds(w - 104, 150, 84, 40);
            cancel.Font = font; cancel.DialogResult = DialogResult.Cancel;
            Controls.Add(cancel);

            AcceptButton = ok; CancelButton = cancel;
        }
    }
}
