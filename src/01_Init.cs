using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using System.IO;
using System.Text;

namespace ProductCtrl
{
    // 系统初始化：一次性把 INI + 数据库 + CSV 全部读入全局，之后模块只读内存
    public static class InitModule
    {
        public static string[] DbTables = new string[] {
            "01_用户管理", "APS系统运行命令表", "EVENT数据包",
            "HMC码0数据包定义", "HMC码1数据包定义", "串口通道配置表",
            "串口消息描述表", "协议版本加载",
            "循环故障码", "粘贴错误"
        };
        // 注：协议信号解析定义表已按版本拆为 6 张分表（协议信号解析定义表_<版本键>），
        // 由 RiuProtocol 从可编辑分表读取，不再加载合并表，避免"两个2019/2034"重复来源。

        public static bool Run(out string message)
        {
            App.InitLog = "";
            App.Ini.Clear();
            App.Tables.Clear();
            App.Signals.Clear();

            App.ExeDir = AppDomain.CurrentDomain.BaseDirectory;
            string root = PathUtil.FindCfgRoot(App.ExeDir);
            if (root.Length == 0)
            {
                message = "找不到配置根目录（含 TestData.mdb）。";
                App.Log(message);
                return false;
            }
            App.CfgRoot = root;
            App.MdbPath = Path.Combine(root, "TestData.mdb");

            // 429 协议库：优先工程源码根目录下「协议库\TestData.mdb」——这是给用户直接用 Access
            // 修改的唯一主副本（含 429协议信号表/429信号位定义表），改完重启软件即生效。
            // 顺序：工程根\协议库 → exe旁\协议库（发布版）→ exe目录\TestData.mdb → 配置根主库 → CSV 兜底。
            string protoDb = "";
            string[] protoCand = new string[] {
                Path.Combine(App.ExeDir, "协议库", "TestData.mdb"),          // 发布版：exe 旁（三版共用唯一库）
                Path.Combine(App.ExeDir, "..", "协议库", "TestData.mdb"),     // 工程根（bin 的上一级）
                Path.Combine(App.ExeDir, "TestData.mdb"),
                App.MdbPath
            };
            foreach (string c in protoCand)
            {
                try { string f = Path.GetFullPath(c); if (File.Exists(f)) { protoDb = f; break; } }
                catch { }
            }
            if (protoDb.Length == 0) protoDb = App.MdbPath;
            App.ProtocolMdbPath = protoDb;
            App.Log("配置根目录: " + root + "；429协议库(可直接用Access修改): " + App.ProtocolMdbPath);

            bool allOk = true;

            // 1) INI：优先工程内「原有配置\System Config.ini」（从原工程复制的可编辑主副本）。
            //    原工程这份 INI 没有 C# 初始化必需的 [系统信息/信号配置文件路径/数据存储路径] 段，
            //    故先用旧配置根那份打底，再用新 INI 覆盖同名键，既用上新配置又不丢参数。
            string iniPath = FindIni(root);
            App.IniPath = iniPath;
            string legacyIni = Path.Combine(root, "System Config.ini");
            if (legacyIni != iniPath && File.Exists(legacyIni)) ReadIni(legacyIni);
            if (iniPath.Length > 0 && File.Exists(iniPath))
            {
                if (ReadIni(iniPath)) App.Log("INI 读取完成: " + Path.GetFileName(iniPath) + (File.Exists(legacyIni) ? "（已合并旧配置缺省项）" : ""));
                else { App.Log("INI 读取失败: " + iniPath); allOk = false; }
            }
            else
            {
                App.Log("警告: 未找到 System Config.ini");
                allOk = false;
            }

            // 2) 数据库：11 张表一次全读进内存
            try
            {
                string conn = "Provider=Microsoft.ACE.OLEDB.12.0;Data Source=" + App.MdbPath + ";Persist Security Info=False;";
                using (OleDbConnection c = new OleDbConnection(conn))
                {
                    c.Open();
                    foreach (string t in DbTables)
                    {
                        try
                        {
                            using (OleDbDataAdapter da = new OleDbDataAdapter("SELECT * FROM [" + t + "]", c))
                            {
                                DataTable dt = new DataTable(t);
                                da.Fill(dt);
                                App.Tables[t] = dt;
                                App.Log("数据库表 " + t + ": " + dt.Rows.Count + " 行 / " + dt.Columns.Count + " 列");
                                VarBus.Set("DB." + t + ".Rows", dt.Rows.Count);
                            }
                        }
                        catch (Exception ex)
                        {
                            App.Log("数据库表读取失败 " + t + ": " + ex.Message);
                            allOk = false;
                        }
                    }
                    c.Close();
                }
            }
            catch (Exception ex)
            {
                App.Log("数据库连接失败: " + ex.Message);
                allOk = false;
            }

            // 3) 用户表：优先取资源配置新库（产品测控数据库.accdb），旧协议库作兜底
            LoadUsers(root, ref allOk);

            // 3.1) 资源配置库整体载入（原工程：串口配置/校准K,B/板卡资源/传感器/控件配置）
            try
            {
                App.AccdbPath = FindAccdb(root);
                AccdbConfig.Load();
            }
            catch (Exception ex) { App.Log("ACC 配置库加载异常: " + ex.Message); }

            // 4) CSV：AI/DI/AO/DO 信号配置
            string[] kinds = new string[] { "AI", "DI", "AO", "DO" };
            foreach (string k in kinds)
            {
                string file = k + " Config.csv";
                string iniKey = k + "信号配置文件路径";
                string p = PathUtil.FindCsv(App.IniGet("信号配置文件路径", iniKey), file, root);
                if (p.Length == 0 || !File.Exists(p))
                {
                    App.Log("警告: 未找到 " + file);
                    allOk = false;
                    continue;
                }
                List<SignalDef> list = ReadSignalCsv(p);
                App.Signals[k] = list;
                App.Log("信号配置 " + k + ": " + list.Count + " 点 (" + Path.GetFileName(p) + ")");
                VarBus.Set("CSV." + k + ".Count", list.Count);
            }

            // 4) 关键系统参数写入全局，供各模块直接引用
            VarBus.Set("SYS.TargetName", App.IniGet("系统信息", "目标机名称"));
            VarBus.Set("SYS.TargetIP", App.IniGet("系统信息", "目标机IP"));
            VarBus.Set("SYS.Port", App.IniGet("系统信息", "目标机端口"));
            VarBus.Set("SYS.SystemTag", App.IniGet("系统信息", "System Tag"));
            VarBus.Set("SYS.DataDir", App.IniGet("数据存储路径", "数据存储路径"));

            App.Initialized = allOk;
            VarBus.Set("SYS.Initialized", allOk);
            message = allOk ? "初始化完成" : "初始化完成（部分项失败，见日志）";
            App.Log(message);
            return allOk;
        }

        // 用户表来源：优先产品测控数据库.accdb（资源配置新库），旧 TestData.mdb 作兜底
        private static void LoadUsers(string root, ref bool allOk)
        {
            string accdb = FindAccdb(root);
            if (accdb.Length > 0)
            {
                try
                {
                    using (OleDbConnection c = new OleDbConnection(
                        "Provider=Microsoft.ACE.OLEDB.12.0;Data Source=" + accdb + ";Persist Security Info=False;"))
                    {
                        c.Open();
                        using (OleDbDataAdapter da = new OleDbDataAdapter("SELECT * FROM [01_用户管理]", c))
                        {
                            DataTable dt = new DataTable("01_用户管理");
                            da.Fill(dt);
                            if (dt.Rows.Count > 0)
                            {
                                App.Tables["01_用户管理"] = dt;   // 覆盖旧库读到的用户表
                                App.UserTableSource = "产品测控数据库.accdb";
                                App.Log("用户表来源: 产品测控数据库.accdb（" + dt.Rows.Count + " 人）");
                                VarBus.Set("DB.01_用户管理.Rows", dt.Rows.Count);
                                return;
                            }
                        }
                        c.Close();
                    }
                }
                catch (Exception ex)
                {
                    App.Log("读取新库用户表失败，回退旧库: " + ex.Message);
                }
            }
            // 旧库用户表已在第 2 步读入；若没有则标记失败
            if (App.Table("01_用户管理") == null)
            {
                App.Log("警告: 未能加载任何用户表");
                allOk = false;
            }
            else
            {
                App.UserTableSource = "TestData.mdb";
                App.Log("用户表来源: TestData.mdb（" + App.Table("01_用户管理").Rows.Count + " 人）");
            }
        }

        // 从 exe 目录向上找 产品测控数据库.accdb
        // 优先读工程内「原有配置\产品测控数据库.accdb」（从原工程复制的可编辑主副本）；
        // 避免放到 exe\资源配置 下劫持 FindCfgRoot（配置根靠 TestData.mdb 判定）。
        private static string FindAccdb(string root)
        {
            string env = Environment.GetEnvironmentVariable("APSC_ACCDB");
            string[] cand = new string[] {
                string.IsNullOrEmpty(env) ? "" : env,
                Path.Combine(App.ExeDir, "原有配置", "产品测控数据库.accdb"),      // 发布版：exe 旁共享配置
                Path.Combine(App.ExeDir, "..", "原有配置", "产品测控数据库.accdb"),
                Path.Combine(root, "产品测控数据库.accdb"),
                Path.Combine(root, "..", "..", "硬件驱动和协议", "产品测控数据库.accdb"),
                // 2026-12-18 路径迁移：原工程在 <项目总根>\原有工程\临时台产品侧\新建文件夹\产品测控软件 - 副本
                Path.Combine(App.ExeDir, "..", "..", "..", "原有工程", "临时台产品侧", "新建文件夹", "产品测控软件 - 副本", "产品测控数据库.accdb")
            };
            foreach (string c in cand)
            {
                if (string.IsNullOrEmpty(c)) continue;
                try { string f = Path.GetFullPath(c); if (File.Exists(f)) return f; }
                catch { }
            }
            try
            {
                DirectoryInfo d = new DirectoryInfo(App.ExeDir);
                for (int i = 0; i < 8 && d != null; i++)
                {
                    string p = Path.Combine(d.FullName, "产品测控数据库.accdb");
                    if (File.Exists(p)) return p;
                    p = Path.Combine(d.FullName, "硬件驱动和协议", "产品测控数据库.accdb");
                    if (File.Exists(p)) return p;
                    d = d.Parent;
                }
            }
            catch { }
            return "";
        }

        private static string FindIni(string root)
        {
            string[] cand = new string[] {
                Path.Combine(App.ExeDir, "原有配置", "System Config.ini"),        // 发布版：exe 旁共享 ini
                Path.Combine(App.ExeDir, "System Config.ini"),
                Path.Combine(App.ExeDir, "..", "原有配置", "System Config.ini"),
                Path.Combine(root, "System Config.ini"),
                Path.Combine(root, "..", "..", "..", "下位机程序", "资源配置", "System Config.ini"),
                Path.Combine(App.ExeDir, "System Config.ini")
            };
            foreach (string c in cand)
            {
                try
                {
                    string f = Path.GetFullPath(c);
                    if (File.Exists(f)) return f;
                }
                catch { }
            }
            // 递归找
            try
            {
                DirectoryInfo d = new DirectoryInfo(App.ExeDir);
                for (int i = 0; i < 7 && d != null; i++)
                {
                    string p = Path.Combine(d.FullName, "下位机程序", "资源配置", "System Config.ini");
                    if (File.Exists(p)) return p;
                    d = d.Parent;
                }
            }
            catch { }
            return "";
        }

        private static bool ReadIni(string path)
        {
            try
            {
                string section = "";
                string[] lines = File.ReadAllLines(path, Encoding.Default);
                foreach (string raw in lines)
                {
                    string line = raw.Trim();
                    if (line.Length == 0 || line[0] == ';' || line[0] == '#') continue;
                    if (line[0] == '[' && line[line.Length - 1] == ']')
                    {
                        section = line.Substring(1, line.Length - 2).Trim();
                        continue;
                    }
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string key = line.Substring(0, eq).Trim();
                    string val = line.Substring(eq + 1).Trim();
                    if (val.Length >= 2 && val[0] == '"' && val[val.Length - 1] == '"')
                        val = val.Substring(1, val.Length - 2);
                    App.Ini[section + "." + key] = val;
                }
                return true;
            }
            catch (Exception ex)
            {
                App.Log("INI 解析异常: " + ex.Message);
                return false;
            }
        }

        private static List<SignalDef> ReadSignalCsv(string path)
        {
            List<SignalDef> list = new List<SignalDef>();
            try
            {
                string[] lines = File.ReadAllLines(path, Encoding.Default);
                for (int i = 1; i < lines.Length; i++)
                {
                    if (lines[i].Trim().Length == 0) continue;
                    string[] a = CsvUtil.SplitLine(lines[i]);
                    if (a.Length < 20) continue;
                    SignalDef s = new SignalDef();
                    s.Index = CsvUtil.S(a, 0);
                    s.SignalId = CsvUtil.S(a, 1);
                    s.Name = CsvUtil.S(a, 2);
                    s.Unit = CsvUtil.S(a, 3);
                    s.Board = CsvUtil.S(a, 4);
                    s.Channel = CsvUtil.S(a, 5);
                    s.AiMax = CsvUtil.D(a, 6);
                    s.AiMin = CsvUtil.D(a, 7);
                    s.SensorMax = CsvUtil.D(a, 8);
                    s.SensorMin = CsvUtil.D(a, 9);
                    s.CalK = CsvUtil.D(a, 10);
                    s.CalB = CsvUtil.D(a, 11);
                    s.Gk = CsvUtil.D(a, 12);
                    s.Gb = CsvUtil.D(a, 13);
                    s.Kk = CsvUtil.D(a, 14);
                    s.Bb = CsvUtil.D(a, 15);
                    s.FullScale = CsvUtil.D(a, 16);
                    s.ParamName = CsvUtil.S(a, 17);
                    s.Formula = CsvUtil.S(a, 18);
                    s.Visible = CsvUtil.S(a, 19) == "Y";
                    s.Save = a.Length > 20 && CsvUtil.S(a, 20) == "Y";
                    list.Add(s);
                }
            }
            catch (Exception ex)
            {
                App.Log("CSV 解析异常 " + Path.GetFileName(path) + ": " + ex.Message);
            }
            return list;
        }
    }
}
