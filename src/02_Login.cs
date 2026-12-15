using System;
using System.Data;
using System.Windows.Forms;
using System.Drawing;

namespace ProductCtrl
{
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
