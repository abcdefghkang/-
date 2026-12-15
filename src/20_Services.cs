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
        public static string Show(IWin32Window owner, string title, string label, string def)
        {
            using (Form f = new Form())
            {
                f.Text = title;
                f.Size = new Size(360, 170);
                f.StartPosition = FormStartPosition.CenterParent;
                f.FormBorderStyle = FormBorderStyle.FixedDialog;
                f.MinimizeBox = false;
                f.MaximizeBox = false;
                f.Font = Lv.CFont(16);

                Label l = new Label();
                l.Text = label;
                l.SetBounds(14, 18, 320, 20);
                f.Controls.Add(l);

                TextBox t = new TextBox();
                t.Text = def;
                t.SetBounds(14, 42, 320, 24);
                f.Controls.Add(t);

                string result = null;
                Button ok = new Button();
                ok.Text = "确定";
                ok.SetBounds(160, 84, 76, 26);
                ok.DialogResult = DialogResult.OK;
                f.Controls.Add(ok);

                Button cancel = new Button();
                cancel.Text = "取消";
                cancel.SetBounds(250, 84, 76, 26);
                cancel.DialogResult = DialogResult.Cancel;
                f.Controls.Add(cancel);

                f.AcceptButton = ok;
                f.CancelButton = cancel;
                if (f.ShowDialog(owner) == DialogResult.OK) result = t.Text.Trim();
                return result;
            }
        }
    }
}
