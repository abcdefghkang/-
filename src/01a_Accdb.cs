using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using System.Globalization;
using System.IO;

namespace ProductCtrl
{
    // ============================================================
    // 原工程资源配置库（产品测控数据库.accdb）读取层
    //   原 LabVIEW 工程并非只读 TestData.mdb：以下功能直接查 accdb
    //     · 登录/用户管理          → [01_用户管理]（01_Init.LoadUsers 已读）
    //     · 串口设备参数            → [01 串口配置]（程控电源/左ATS/右ATS/RIU…）
    //     · 产品参数监控            → [01 传感器配置表]、[01 串口配置]
    //     · 系统校准(APSC)          → 读/写 [01 软件配置表]、[04 软件信息查询总表] 的 校准K/校准B
    //     · 板卡自检                → [02 板卡资源定义] where 启用='Y'
    //     · 主参数/曲线/All Signal  → [01 控件数值配置表]/[01 控件曲线配置表]/[01 通道维护界面查询]
    //   C# 端此前只读了用户表，其余靠 CSV/TestData 兜底；本类补齐：
    //     · 串口参数按 accdb 的 [01 串口配置] 动态取（改库重启即生效，INI 显式项仍优先）
    //     · 校准 K/B 启动时从 accdb 载入（原 CSV 汇总全是 1/0，未应用真实校准值）
    //     · 系统校准保存时同步写回 accdb 的 [01 软件配置表] 与 [04 软件信息查询总表]
    //     · 板卡/传感器/控件配置表载入内存并输出计数，供界面与日志核对
    // ============================================================

    public sealed class AccSerial
    {
        public int Index;
        public string Name = "";
        public string Com = "";
        public int Baud = 115200;
        public int DataBits = 8;
        public int Parity = 2;
        public int StopBits = 1;
        public int GenAddr = 6;
    }

    public sealed class AccBoardInfo
    {
        public int Index;
        public string Name = "";
        public string SubType = "";
        public string Slot = "";
        public string CardNo = "";
        public string Position = "";
        public string Type = "";
        public string Resources = "";
        public bool Enabled;
    }

    public sealed class AccSensorInfo
    {
        public int Index;
        public string Name = "";
        public string SensorId = "";
        public string Valid = "";
        public string Note = "";
    }

    public sealed class AccCalibEntry
    {
        public string SignalId = "";
        public string SignalName = "";
        public double K = 1;
        public double B = 0;
        public bool HasK;
        public string Table = "";
    }

    public static class AccdbConfig
    {
        public static string Path = "";
        public static bool Loaded = false;
        public static string LastError = "";
        public static int CalibApplied = -1;

        public static readonly List<AccSerial> SerialList = new List<AccSerial>();
        private static readonly Dictionary<string, AccSerial> SerialsByName =
            new Dictionary<string, AccSerial>(StringComparer.OrdinalIgnoreCase);
        public static readonly List<AccBoardInfo> Boards = new List<AccBoardInfo>();
        public static readonly List<AccSensorInfo> Sensors = new List<AccSensorInfo>();
        private static readonly Dictionary<string, AccCalibEntry> CalibById =
            new Dictionary<string, AccCalibEntry>(StringComparer.OrdinalIgnoreCase);
        public static readonly List<string[]> CtrlCurves = new List<string[]>();
        public static readonly List<string[]> CtrlValues = new List<string[]>();

        public static int CalibCount { get { return CalibById.Count; } }
        public static int EnabledBoardCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < Boards.Count; i++) if (Boards[i].Enabled) n++;
                return n;
            }
        }

        private static string ConnStr(string p)
        {
            return "Provider=Microsoft.ACE.OLEDB.12.0;Data Source=" + p + ";Persist Security Info=False;";
        }

        public static void Load()
        {
            SerialList.Clear(); SerialsByName.Clear();
            Boards.Clear(); Sensors.Clear(); CalibById.Clear();
            CtrlCurves.Clear(); CtrlValues.Clear();
            Loaded = false; LastError = ""; CalibApplied = -1;

            Path = App.AccdbPath;
            if (string.IsNullOrEmpty(Path) || !File.Exists(Path))
            {
                LastError = "未找到 产品测控数据库.accdb";
                App.Log("ACC 配置库: " + LastError + "（串口/校准按 CSV 与 TestData 兜底）");
                return;
            }
            try
            {
                using (OleDbConnection c = new OleDbConnection(ConnStr(Path)))
                {
                    c.Open();

                    DataTable t = SafeLoad(c, "SELECT * FROM [01 串口配置]", "01 串口配置");
                    if (t != null) foreach (DataRow r in t.Rows) LoadSerial(r);

                    DataTable tb = SafeLoad(c, "SELECT * FROM [02 板卡资源定义]", "02 板卡资源定义");
                    if (tb != null) foreach (DataRow r in tb.Rows) LoadBoard(r);

                    DataTable ts = SafeLoad(c, "SELECT * FROM [01 传感器配置表]", "01 传感器配置表");
                    if (ts != null) foreach (DataRow r in ts.Rows) LoadSensor(r);

                    // 校准系数：04 软件信息查询总表为实际校准后的值，01 软件配置表补缺
                    DataTable tc4 = SafeLoad(c,
                        "SELECT [软件ID],[信号名称],[校准K],[校准B] FROM [04 软件信息查询总表]", "04 软件信息查询总表");
                    if (tc4 != null) LoadCalib(tc4, "04 软件信息查询总表", false);
                    DataTable tc1 = SafeLoad(c,
                        "SELECT [软件ID],[信号名称],[校准K],[校准B] FROM [01 软件配置表]", "01 软件配置表");
                    if (tc1 != null) LoadCalib(tc1, "01 软件配置表", true);

                    DataTable tv = SafeLoad(c, "SELECT * FROM [01 控件数值配置表]", "01 控件数值配置表");
                    if (tv != null) foreach (DataRow r in tv.Rows) CtrlValues.Add(RowStrings(r));
                    DataTable tk = SafeLoad(c, "SELECT * FROM [01 控件曲线配置表]", "01 控件曲线配置表");
                    if (tk != null) foreach (DataRow r in tk.Rows) CtrlCurves.Add(RowStrings(r));
                }

                Loaded = true;
                App.Log("ACC 配置库: " + Path);
                App.Log("ACC 表加载: 串口 " + SerialList.Count + " · 板卡 " + Boards.Count +
                    "（启用 " + EnabledBoardCount + "）· 传感器 " + Sensors.Count +
                    " · 校准值 " + CalibById.Count + " · 控件数值 " + CtrlValues.Count +
                    " · 控件曲线 " + CtrlCurves.Count);
            }
            catch (Exception ex)
            {
                LastError = ex.Message;
                App.Log("ACC 配置库读取失败（按 CSV/TestData 兜底）: " + ex.Message);
            }
        }

        private static DataTable SafeLoad(OleDbConnection c, string sql, string tag)
        {
            try
            {
                DataTable dt = new DataTable();
                using (OleDbDataAdapter da = new OleDbDataAdapter(sql, c))
                    da.Fill(dt);
                return dt;
            }
            catch (Exception ex)
            {
                App.Log("ACC 表[" + tag + "]读取失败: " + ex.Message);
                return null;
            }
        }

        private static string S(DataRow r, string col)
        {
            if (r == null || r.Table == null || !r.Table.Columns.Contains(col)) return "";
            object v = r[col];
            if (v == null || v == DBNull.Value) return "";
            return Convert.ToString(v).Trim();
        }

        private static int I(DataRow r, string col, int def)
        {
            string s = S(r, col);
            int n;
            return int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out n) ? n : def;
        }

        private static bool TryD(DataRow r, string col, out double v)
        {
            v = 0;
            string s = S(r, col);
            if (s.Length == 0) return false;
            return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v);
        }

        private static string[] RowStrings(DataRow r)
        {
            string[] a = new string[r.Table.Columns.Count];
            for (int i = 0; i < a.Length; i++)
                a[i] = r[i] == DBNull.Value ? "" : Convert.ToString(r[i]).Trim();
            return a;
        }

        private static void LoadSerial(DataRow r)
        {
            AccSerial s = new AccSerial();
            s.Index = I(r, "序号", 0);
            s.Name = S(r, "名称");
            s.Com = S(r, "串口号");
            s.Baud = I(r, "波特率", 115200);
            s.DataBits = I(r, "数据位", 8);
            s.Parity = I(r, "校验位", 2);
            s.StopBits = I(r, "停止位", 1);
            s.GenAddr = I(r, "GEN Addr", 6);
            SerialList.Add(s);
            if (s.Name.Length > 0) SerialsByName[s.Name] = s;
        }

        private static void LoadBoard(DataRow r)
        {
            AccBoardInfo b = new AccBoardInfo();
            b.Index = I(r, "序号", 0);
            b.Name = S(r, "板卡名称");
            b.SubType = S(r, "SubType");
            b.Slot = S(r, "板卡槽位");
            b.CardNo = S(r, "板卡号");
            b.Position = S(r, "位置");
            b.Type = S(r, "板卡类型");
            b.Resources = S(r, "板卡资源数");
            string en = S(r, "启用").ToUpperInvariant();
            b.Enabled = (en == "Y" || en == "是" || en == "1" || en == "TRUE");
            Boards.Add(b);
        }

        private static void LoadSensor(DataRow r)
        {
            AccSensorInfo s = new AccSensorInfo();
            s.Index = I(r, "序号", 0);
            s.Name = S(r, "传感器名称");
            s.SensorId = S(r, "传感器ID");
            s.Valid = S(r, "是否有效");
            s.Note = S(r, "备注");
            Sensors.Add(s);
        }

        // overwriteExisting=false：04 表优先写入；true：仅补 04 没有的软件ID
        private static void LoadCalib(DataTable t, string table, bool onlyMissing)
        {
            foreach (DataRow r in t.Rows)
            {
                string id = S(r, "软件ID");
                if (id.Length == 0) continue;
                double k, b;
                if (!TryD(r, "校准K", out k)) continue;
                TryD(r, "校准B", out b);
                if (onlyMissing && CalibById.ContainsKey(id)) continue;
                AccCalibEntry e = new AccCalibEntry();
                e.SignalId = id;
                e.SignalName = S(r, "信号名称");
                e.K = k;
                e.B = b;
                e.HasK = true;
                e.Table = table;
                CalibById[id] = e;
            }
        }

        // ---------------- 串口参数查询（名称优先，其次同 COM 行，最后硬编码兜底） ----------------
        public static AccSerial FindSerial3(string n1, string n2, string fallbackCom)
        {
            AccSerial s;
            if (!string.IsNullOrEmpty(n1) && SerialsByName.TryGetValue(n1, out s)) return s;
            if (!string.IsNullOrEmpty(n2) && SerialsByName.TryGetValue(n2, out s)) return s;
            if (!string.IsNullOrEmpty(fallbackCom))
            {
                for (int i = 0; i < SerialList.Count; i++)
                {
                    if (string.Equals(SerialList[i].Com, fallbackCom, StringComparison.OrdinalIgnoreCase))
                        return SerialList[i];
                }
            }
            return null;
        }

        public static string Com3(string n1, string n2, string fallbackCom)
        {
            AccSerial s = FindSerial3(n1, n2, fallbackCom);
            return s != null && s.Com.Length > 0 ? s.Com : fallbackCom;
        }

        public static int Baud3(string n1, string n2, string fallbackCom, int fallbackBaud)
        {
            AccSerial s = FindSerial3(n1, n2, fallbackCom);
            return s != null && s.Baud > 0 ? s.Baud : fallbackBaud;
        }

        public static int GenAddr3(string n1, string n2, string fallbackCom, int fallbackAddr)
        {
            AccSerial s = FindSerial3(n1, n2, fallbackCom);
            return s != null && s.GenAddr > 0 ? s.GenAddr : fallbackAddr;
        }

        // ---------------- 校准系数：读取并应用到 IO 信号 ----------------
        public static int ApplyCalibration()
        {
            if (!Loaded) return 0;
            if (CalibApplied >= 0) return CalibApplied;
            int n = 0;
            string sample = "";
            string[] kinds = new string[] { "AI", "DI", "AO", "DO" };
            for (int k = 0; k < kinds.Length; k++)
            {
                List<SignalDef> list = IoConfig.Of(kinds[k]);
                for (int i = 0; i < list.Count; i++)
                {
                    SignalDef s = list[i];
                    if (string.IsNullOrEmpty(s.SignalId)) continue;
                    AccCalibEntry e;
                    if (!CalibById.TryGetValue(s.SignalId, out e) || !e.HasK) continue;
                    s.CalK = e.K == 0 ? 1 : e.K;
                    s.CalB = e.B;
                    n++;
                    if (sample.Length == 0)
                        sample = e.SignalId + " K=" + e.K.ToString("0.######", CultureInfo.InvariantCulture) +
                            " B=" + e.B.ToString("0.######", CultureInfo.InvariantCulture) + "（" + e.Table + "）";
                }
            }
            CalibApplied = n;
            if (n > 0)
                App.Log("ACC 校准系数已应用 " + n + " 条（原 CSV 为 1/0，按 accdb 校准值生效；示例 " + sample + "）");
            return n;
        }

        // ---------------- 校准系数：写回 accdb 的 01/04 两张表 ----------------
        public static bool SaveCalibration(SignalDef s)
        {
            if (!Loaded || s == null || string.IsNullOrEmpty(s.SignalId) || string.IsNullOrEmpty(Path) ||
                !File.Exists(Path)) return false;
            try
            {
                using (OleDbConnection c = new OleDbConnection(ConnStr(Path)))
                {
                    c.Open();
                    int n1 = UpdateCalib(c, "01 软件配置表", s);
                    int n2 = UpdateCalib(c, "04 软件信息查询总表", s);
                    if (n1 + n2 == 0)
                    {
                        LastError = "accdb 两张配置表均未找到 软件ID=" + s.SignalId;
                        App.Log("校准系数写回 accdb: " + LastError);
                        return false;
                    }
                    AccCalibEntry e = new AccCalibEntry();
                    e.SignalId = s.SignalId;
                    e.SignalName = s.Name;
                    e.K = s.CalK;
                    e.B = s.CalB;
                    e.HasK = true;
                    e.Table = "系统校准保存";
                    CalibById[s.SignalId] = e;
                    CalibApplied = -1;
                    App.Log("校准系数已写回 accdb: " + s.SignalId + "（01 软件配置表 " + n1 +
                        " 行 / 04 软件信息查询总表 " + n2 + " 行）");
                    return true;
                }
            }
            catch (Exception ex)
            {
                LastError = ex.Message;
                App.Log("校准系数写回 accdb 失败（TestData/CSV 已保存）: " + ex.Message);
                return false;
            }
        }

        private static int UpdateCalib(OleDbConnection c, string table, SignalDef s)
        {
            try
            {
                using (OleDbCommand u = new OleDbCommand(
                    "UPDATE [" + table + "] SET [校准K]=?, [校准B]=? WHERE [软件ID]=?", c))
                {
                    u.Parameters.AddWithValue("p1", s.CalK);
                    u.Parameters.AddWithValue("p2", s.CalB);
                    u.Parameters.AddWithValue("p3", s.SignalId);
                    return u.ExecuteNonQuery();
                }
            }
            catch (Exception ex)
            {
                App.Log("accdb[" + table + "]更新校准系数失败: " + ex.Message);
                return 0;
            }
        }

        // ---------------- 供界面/自检展示用摘要 ----------------
        public static string Summary()
        {
            if (!Loaded) return "accdb 未加载（" + (LastError.Length > 0 ? LastError : "未找到文件") + "）";
            return "accdb 已加载：串口 " + SerialList.Count + " · 板卡 " + Boards.Count +
                "（启用 " + EnabledBoardCount + "）· 传感器 " + Sensors.Count +
                " · 校准值 " + CalibById.Count + " · 控件曲线 " + CtrlCurves.Count;
        }
    }
}
