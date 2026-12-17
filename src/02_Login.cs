using System;
using System.Data;
using System.Windows.Forms;
using System.Drawing;

namespace ProductCtrl
{
    // 登录记忆：用户名 / 密码 / 权限写在 exe 同目录 login.ini，密码 Base64 混淆（非明文）
    public static class LoginStore
    {
        private static string FilePath
        {
            get { return System.IO.Path.Combine(App.ExeDir, "login.ini"); }
        }

        public static void Load(out string user, out string pass, out string right, out bool remember)
        {
            user = ""; pass = ""; right = ""; remember = false;
            try
            {
                if (!System.IO.File.Exists(FilePath)) return;
                string[] lines = System.IO.File.ReadAllLines(FilePath, System.Text.Encoding.UTF8);
                foreach (string line in lines)
                {
                    int i = line.IndexOf('=');
                    if (i <= 0) continue;
                    string k = line.Substring(0, i).Trim();
                    string v = line.Substring(i + 1).Trim();
                    if (k == "User") user = v;
                    else if (k == "Right") right = v;
                    else if (k == "Remember") remember = (v == "1");
                    else if (k == "Pass")
                    {
                        try { pass = System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(v)); }
                        catch { pass = ""; }
                    }
                }
            }
            catch { }
        }

        public static void Save(string user, string pass, string right)
        {
            try
            {
                System.Text.StringBuilder sb = new System.Text.StringBuilder();
                sb.AppendLine("; 登录记忆：删除本文件即恢复默认");
                sb.AppendLine("Remember=1");
                sb.AppendLine("User=" + user);
                sb.AppendLine("Pass=" + Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(pass == null ? "" : pass)));
                sb.AppendLine("Right=" + right);
                System.IO.File.WriteAllText(FilePath, sb.ToString(), System.Text.Encoding.UTF8);
            }
            catch (Exception ex) { App.Log("警告: 保存登录记忆失败 - " + ex.Message); }
        }

        public static void Clear()
        {
            try
            {
                if (System.IO.File.Exists(FilePath)) System.IO.File.Delete(FilePath);
            }
            catch { }
        }
    }

    // 登录模块：只从全局缓存的用户表校验，不访问数据库
    public static class LoginModule
    {
        public static bool Check(string user, string pass, out UserInfo info, out string message)
        {
            info = null;
            DataTable t = App.Table("01_用户管理");
            if (t == null)
            {
                message = "用户表未加载，请先执行初始化。";
                return false;
            }
            for (int i = 0; i < t.Rows.Count; i++)
            {
                DataRow r = t.Rows[i];
                string n = Get(r, "用户名");
                string p = Get(r, "用户密码");
                if (n == user)
                {
                    if (p != pass)
                    {
                        message = "密码错误（用户 " + n + "，来源 " +
                            (App.UserTableSource == "" ? "用户表" : App.UserTableSource) + "）。";
                        return false;
                    }
                    info = new UserInfo();
                    info.Id = GetInt(r, "ID");
                    info.Name = n;
                    info.Password = p;
                    info.Right = Get(r, "用户权限");
                    info.Created = Get(r, "创建时间");
                    if (info.Created.Length == 0) info.Created = Get(r, "最后一次登录时间");
                    message = "登录成功：" + info.Right;
                    return true;
                }
            }
            message = "用户不存在。";
            return false;
        }

        private static string Get(DataRow r, string col)
        {
            if (!r.Table.Columns.Contains(col)) return "";
            object v = r[col];
            return v == DBNull.Value ? "" : v.ToString().Trim();
        }

        private static int GetInt(DataRow r, string col)
        {
            string s = Get(r, col);
            int v;
            if (int.TryParse(s, out v)) return v;
            return 0;
        }
    }
}
