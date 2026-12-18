using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Text;
using System.Windows.Forms;

namespace ProductCtrl
{
    // ============================================================
    // 2019 / 2034 新协议：飞机侧（EICU/测控侧模拟飞机）429 下发
    // ------------------------------------------------------------
    // 原工程依据（以原工程为准）：
    //   429_88_Main.vi 的前面板分「飞机发送给APU的数据 / 飞机状态与APUC故障字 /
    //   飞机操作命令字1APUCMD / 年月日 / 时分秒 / 其他参数(SSM/SSD/校验位)」，
    //   由 429 DataSender.vi 逐标号组字 → 429 GenNumber.vi 补标号/SDI/SSM/奇校验 →
    //   Trans429_88 发到 AEC429 发送通道；429 DataHander.vi 解析收到的 APU 回传字。
    //   数据来源三类：
    //     ① 人工填写：429 主界面「发送参数」页的 cluster 数值框 / 位开关；
    //     ② 系统时间自动：DateToBoolArray.vi（Seconds To Date/Time 拆位）→ 日期/时间字；
    //     ③ 其他系统采集自动转发：429 DataSender.vi 标号 49（环控引气流量）在启用分支
    //        直接读共享变量 `引气流量`（\\192.168.0.200\共享变量\引气流量）。
    // 新协议信号表方向口径（TestData.mdb）：
    //   RX = ECU 接收飞机（源 飞机/EICU，目标 APU ECU）→ 本软件按飞机侧下发；
    //   TX = ECU 发送飞机（源 APU ECU，目标 飞机）→ 本软件接收并解析。
    // ============================================================

    public sealed class ArincEncoded
    {
        public uint Word;
        public double Value;
        public string Source = "";
        public int Sdi = 1;
        public int Ssm = 3;
    }

    // ------------------------------------------------------------
    // 飞机侧 429 下发数据仓：人工设定值 / 位开关 / 采集转发绑定 / 默认值
    // ------------------------------------------------------------
    public static class Aircraft429
    {
        public const string SrcManual = "人工填写";
        public const string SrcTime = "系统时间自动";
        public const string SrcForward = "采集转发";

        private static readonly Dictionary<string, double> manual = new Dictionary<string, double>();
        private static readonly Dictionary<string, Dictionary<int, bool>> manualBits =
            new Dictionary<string, Dictionary<int, bool>>();
        private static readonly Dictionary<string, string> forwardMap = new Dictionary<string, string>();
        private static readonly Dictionary<string, int> ssmMap = new Dictionary<string, int>();

        public static string Key(ArincSignal s)
        {
            return (s == null ? "" : (s.Protocol ?? "") + "|" + s.LabelOct);
        }

        // 人工设定：数值（模拟量）
        public static void SetValue(ArincSignal s, double value)
        {
            if (s == null) return;
            lock (manual) { manual[Key(s)] = value; }
            VarBus.Set("429_RX_" + s.LabelOct, value, s.Unit, "人工设定");
        }

        public static bool HasManual(ArincSignal s)
        {
            if (s == null) return false;
            lock (manual) { return manual.ContainsKey(Key(s)); }
        }

        // 人工设定：离散位
        public static void SetBit(ArincSignal s, int bit, bool on)
        {
            if (s == null) return;
            string k = Key(s);
            lock (manualBits)
            {
                Dictionary<int, bool> d;
                if (!manualBits.TryGetValue(k, out d)) { d = new Dictionary<int, bool>(); manualBits[k] = d; }
                d[bit] = on;
            }
        }

        public static bool GetBit(ArincSignal s, int bit, bool def)
        {
            if (s == null) return def;
            string k = Key(s);
            lock (manualBits)
            {
                Dictionary<int, bool> d;
                bool v;
                if (manualBits.TryGetValue(k, out d) && d.TryGetValue(bit, out v)) return v;
            }
            return def;
        }

        // 采集转发绑定：把某标号绑定到 VarBus/共享变量名（空=取消自定义绑定，按默认规则）
        public static void SetForward(string proto, int label, string varName)
        {
            string k = (proto ?? "") + "|" + Convert.ToString(label, 8).PadLeft(3, '0');
            lock (forwardMap)
            {
                if (string.IsNullOrEmpty(varName)) forwardMap.Remove(k);
                else forwardMap[k] = varName.Trim();
            }
        }

        // 可选 SSM 覆盖（原界面「其他参数」SSM 下拉的等价物），默认 3=正常
        public static void SetSsm(ArincSignal s, int ssm)
        {
            if (s == null) return;
            lock (ssmMap) { ssmMap[Key(s)] = ssm & 3; }
        }

        public static int SsmOf(ArincSignal s)
        {
            if (s == null) return 3;
            lock (ssmMap)
            {
                int v;
                if (ssmMap.TryGetValue(Key(s), out v)) return v;
            }
            return 3;
        }

        // 采集转发变量名。原工程 429 DataSender 标号 49（环控引气流量）直接读共享变量「引气流量」；
        // 新协议把飞机侧量改为 EICU 源（2034 的 074/075/076 等）：若其他系统/共享变量通道
        // 把同名采集量写入 VarBus（或共享变量通道的「引气流量」），这里自动取采集值转发；
        // 采集量不存在时退回人工填写值（不改变原有手工下发方式）。
        public static string ForwardVarName(ArincSignal s)
        {
            if (s == null) return "";
            string k = Key(s);
            lock (forwardMap)
            {
                string v;
                if (forwardMap.TryGetValue(k, out v)) return v ?? "";
            }
            string nm = (s.Name ?? "").Trim();
            if (nm.Length == 0) return "";
            if (nm.IndexOf("引气流量", StringComparison.Ordinal) >= 0) return "引气流量";
            if (nm == "真空速") return "真空速";
            if (nm == "指示空速") return "指示空速";
            if (nm.IndexOf("270V", StringComparison.Ordinal) >= 0) return "270V发电机输出电流";
            if (nm == "飞机马赫数" || nm == "马赫数") return "马赫数";
            if (nm.IndexOf("大气总温", StringComparison.Ordinal) >= 0 || nm == "总温") return "大气总温";
            if (nm.IndexOf("大气总压", StringComparison.Ordinal) >= 0) return "大气总压";
            return "";
        }

        private static bool HasVar(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            try { return VarBus.Get(name) != null; } catch { return false; }
        }

        public static string SourceKindOf(ArincSignal s)
        {
            if (s == null) return SrcManual;
            if (ArincCodec.IsTimeSignal(s) || ArincCodec.IsDateSignal(s)) return SrcTime;
            string fv = ForwardVarName(s);
            if (fv.Length > 0 && HasVar(fv)) return SrcForward;
            return SrcManual;
        }

        public static string SourceLabelOf(ArincSignal s)
        {
            if (s == null) return "";
            if (ArincCodec.IsTimeSignal(s) || ArincCodec.IsDateSignal(s))
                return SrcTime + "（系统时钟拆位，同原 DateToBoolArray.vi）";
            string fv = ForwardVarName(s);
            if (fv.Length > 0 && HasVar(fv))
                return SrcForward + " ← " + fv + "（其他系统采集）";
            if (HasManual(s)) return SrcManual + "（已设定）";
            return SrcManual + "（默认值）";
        }

        // 当前飞机侧工程值：采集转发 > 人工设定 > 内置默认
        public static double GetValue(ArincSignal s)
        {
            if (s == null) return 0;
            string fv = ForwardVarName(s);
            if (fv.Length > 0)
            {
                double fvVal;
                if (VarBus.TryGetDouble(fv, out fvVal)) return fvVal;
            }
            string k = Key(s);
            lock (manual)
            {
                double v;
                if (manual.TryGetValue(k, out v)) return v;
            }
            return DefaultValue(s);
        }

        public static double DefaultValue(ArincSignal s)
        {
            if (s == null) return 0;
            string nm = (s.Name ?? "");
            if (nm.IndexOf("马赫", StringComparison.Ordinal) >= 0) return 0.0;
            if (nm.IndexOf("总温", StringComparison.Ordinal) >= 0) return 15.0;       // ISA 海平面标准大气 15℃
            if (nm.IndexOf("总压", StringComparison.Ordinal) >= 0) return 29.92;      // ISA 海平面 29.92 inHg
            if (nm.IndexOf("空速", StringComparison.Ordinal) >= 0) return 0.0;
            if (nm.IndexOf("电流", StringComparison.Ordinal) >= 0) return 0.0;
            if (nm.IndexOf("高度", StringComparison.Ordinal) >= 0) return 0.0;
            double lo, hi;
            if (ArincCodec.ParseRange(s.Range, out lo, out hi)) return (lo + hi) / 2.0;
            return 0.0;
        }

        public static string FormatNum(double v)
        {
            if (double.IsNaN(v) || double.IsInfinity(v)) return "0";
            if (Math.Abs(v) < 1e-12) return "0";
            return v.ToString("0.######", CultureInfo.InvariantCulture);
        }

        // 清空人工设定（测试/重载用）
        public static void ResetManual()
        {
            lock (manual) { manual.Clear(); }
            lock (manualBits) { manualBits.Clear(); }
        }
    }

    // ------------------------------------------------------------
    // 按协议位定义表的编解码（位号 1..32，对应 uint 的 bit (n-1)）
    //   bit1-8 标号（按位反序） / bit9-10 SDI / bit11-29 数据域 /
    //   bit30-31 SSM（00故障 01无效 10测试 11正常） / bit32 奇校验位
    //   BNR：数据位于 bit(LSB)..bit28，数值=幅值×LSB，符号位 bit29（0正 1负，符号-幅值）
    //   时间/日期：按位定义表逐位域拆成二进制/十进个位+十位（同原 DateToBoolArray 拆位思路）
    // ------------------------------------------------------------
    public static class ArincCodec
    {
        public const int LabelTime2019 = 104;   // 八进制 150：格林威治时间（2019）
        public const int LabelTime2034 = 85;    // 八进制 125：时间（2034）
        public const int LabelDate = 176;       // 八进制 260：日期（2019/2034）
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static bool IsTimeSignal(ArincSignal s)
        {
            if (s == null) return false;
            if (s.Label == LabelTime2019 || s.Label == LabelTime2034) return true;
            return false;
        }

        public static bool IsDateSignal(ArincSignal s)
        {
            if (s == null) return false;
            return s.Label == LabelDate;
        }

        // 模拟量（BNR）：带分辨率且不是时间/日期字
        public static bool IsAnalogSignal(ArincSignal s)
        {
            if (s == null) return false;
            if (IsTimeSignal(s) || IsDateSignal(s)) return false;
            return s.Lsb > 0;
        }

        // 位说明是否是可开关/可统计的数据位（排除标号/SDI/SSM/校验/符号/固定常量/空）
        public static bool IsDiscreteBitName(string raw)
        {
            string d = (raw ?? "").Trim();
            if (d.Length == 0) return false;
            if (d == "0" || d == "1") return false;
            if (d == "Spare" || d == "备用" || d == "SDI" || d == "SSM" || d == "Parity")
                return false;
            if (d == "奇校验位" || d == "奇偶校验位" || d == "符号位" || d == "标号") return false;
            if (d.StartsWith("数据位", StringComparison.Ordinal)) return false;
            if (d.StartsWith("符号位", StringComparison.Ordinal)) return false;
            if (d.StartsWith("显示颜色", StringComparison.Ordinal)) return false;
            if (d.StartsWith("数字", StringComparison.Ordinal)) return false;
            if (d.IndexOf("位为LSB", StringComparison.Ordinal) >= 0) return false;
            if (d.IndexOf("位为MSB", StringComparison.Ordinal) >= 0) return false;
            return true;
        }

        // 解析 BNR 数据 LSB 位：优先从位定义说明「N位为LSB」取，其次取 bit11 起第一个数据位
        public static int FindDataLsbBit(ArincSignal s)
        {
            if (s == null) return 11;
            for (int bit = 11; bit <= 28; bit++)
            {
                string d = (s.Bits[bit] ?? "").Trim();
                if (d.Length == 0) continue;
                int k = d.IndexOf("位为LSB", StringComparison.Ordinal);
                if (k <= 0) continue;
                int b = k;
                while (b > 0 && d[b - 1] >= '0' && d[b - 1] <= '9') b--;
                if (b >= k) continue;
                int val;
                if (int.TryParse(d.Substring(b, k - b), out val) && val >= 11 && val <= 28) return val;
            }
            for (int bit = 11; bit <= 28; bit++)
            {
                string d = (s.Bits[bit] ?? "").Trim();
                if (IsDiscreteBitName(d)) return bit;
            }
            return 11;
        }

        public static bool ParseRange(string r, out double lo, out double hi)
        {
            lo = 0; hi = 0;
            if (string.IsNullOrEmpty(r)) return false;
            string t = r.Replace('~', '～').Replace('至', '～');
            int i = t.IndexOf('～');
            if (i <= 0) return false;
            return double.TryParse(t.Substring(0, i).Trim(), NumberStyles.Any, Inv, out lo) &&
                   double.TryParse(t.Substring(i + 1).Trim(), NumberStyles.Any, Inv, out hi) && hi > lo;
        }

        // ---- 32 位字基础拼装 ----
        private static uint Shell(int octalLabel, int sdi, int ssm)
        {
            uint w = Arinc429.LabelToBits(octalLabel);
            w |= ((uint)(sdi & 3)) << 8;
            w |= ((uint)(ssm & 3)) << 29;
            return w;
        }

        private static void SetBits(ref uint w, int fromBit, int toBit, uint value)
        {
            int width = toBit - fromBit + 1;
            if (width <= 0 || width >= 32) return;
            uint mask = ((1u << width) - 1u) << (fromBit - 1);
            w &= ~mask;
            w |= (value << (fromBit - 1)) & mask;
        }

        private static uint GetBits(uint w, int fromBit, int toBit)
        {
            int width = toBit - fromBit + 1;
            if (width <= 0 || width >= 32) return 0;
            uint mask = (1u << width) - 1u;
            return (w >> (fromBit - 1)) & mask;
        }

        // 奇校验：bit1..bit31 中 1 的个数为偶则 bit32=1（总数为奇）
        private static void SetParity(ref uint w)
        {
            w &= 0x7FFFFFFFu;
            uint t = w;
            int ones = 0;
            while (t != 0) { ones += (int)(t & 1u); t >>= 1; }
            if ((ones & 1) == 0) w |= 0x80000000u;
        }

        // ---- 编码 ----
        public static ArincEncoded Encode(ArincSignal s, DateTime now)
        {
            return Encode(s, now, 1, Aircraft429.SsmOf(s));
        }

        public static ArincEncoded Encode(ArincSignal s, DateTime now, int sdi, int ssm)
        {
            ArincEncoded e = new ArincEncoded();
            e.Sdi = sdi & 3; e.Ssm = ssm & 3;
            if (s == null) { e.Word = 0; return e; }
            if (IsTimeSignal(s))
            {
                e.Word = (s.Label == LabelTime2019) ? EncodeTimeGmt2019(now, e.Sdi, e.Ssm)
                                                    : EncodeTime2034(now, e.Sdi, e.Ssm);
                e.Value = now.Hour * 10000.0 + now.Minute * 100.0 + now.Second;
                e.Source = Aircraft429.SrcTime;
                return e;
            }
            if (IsDateSignal(s))
            {
                e.Word = EncodeDate(now, e.Sdi, e.Ssm);
                e.Value = now.Year * 10000.0 + now.Month * 100.0 + now.Day;
                e.Source = Aircraft429.SrcTime;
                return e;
            }
            if (IsAnalogSignal(s))
            {
                double v = Aircraft429.GetValue(s);
                e.Word = EncodeAnalogWord(s, v, e.Sdi, e.Ssm);
                double lsb = s.Lsb > 0 ? s.Lsb : 1;
                double q = Math.Round(Math.Abs(v) / lsb, MidpointRounding.AwayFromZero) * lsb;
                e.Value = v < 0 ? -q : q;
                e.Source = Aircraft429.SourceKindOf(s);
                return e;
            }
            // 离散量 / 配置字
            uint w = Shell(s.Label, e.Sdi, e.Ssm);
            for (int bit = 11; bit <= 29; bit++)
            {
                if (!IsDiscreteBitName(s.Bits[bit])) continue;
                if (Aircraft429.GetBit(s, bit, false)) w |= 1u << (bit - 1);
            }
            SetParity(ref w);
            e.Word = w;
            e.Value = 0;
            e.Source = Aircraft429.SrcManual;
            return e;
        }

        public static uint EncodeAnalogWord(ArincSignal s, double value, int sdi, int ssm)
        {
            int lsbBit = FindDataLsbBit(s);
            int width = 28 - lsbBit + 1;
            uint maxMag = width >= 32 ? 0xFFFFFFFFu : ((1u << width) - 1u);
            double lsb = s.Lsb > 0 ? s.Lsb : 1;
            double raw = Math.Abs(value) / lsb;
            if (double.IsNaN(raw) || double.IsInfinity(raw) || raw < 0) raw = 0;
            raw = Math.Round(raw, MidpointRounding.AwayFromZero);
            if (raw > maxMag) raw = maxMag;
            uint mag = (uint)raw;
            uint w = Shell(s.Label, sdi, ssm);
            w |= (mag & maxMag) << (lsbBit - 1);
            if (value < 0 && mag != 0) w |= 1u << 28;   // bit29 符号位
            SetParity(ref w);
            return w;
        }

        private static uint EncodeTimeGmt2019(DateTime now, int sdi, int ssm)
        {
            uint w = Shell(LabelTime2019, sdi, ssm);
            SetBits(ref w, 12, 17, (uint)(now.Second & 0x3F));
            SetBits(ref w, 18, 23, (uint)(now.Minute & 0x3F));
            SetBits(ref w, 24, 28, (uint)(now.Hour & 0x1F));
            SetParity(ref w);
            return w;
        }

        private static uint EncodeTime2034(DateTime now, int sdi, int ssm)
        {
            uint w = Shell(LabelTime2034, sdi, ssm);
            SetBits(ref w, 11, 16, (uint)(now.Second & 0x3F));      // 秒
            SetBits(ref w, 17, 20, (uint)(now.Minute % 10));        // 分钟-个位
            SetBits(ref w, 21, 23, (uint)(now.Minute / 10));        // 分钟-十位
            SetBits(ref w, 24, 27, (uint)(now.Hour % 10));          // 小时-个位
            SetBits(ref w, 28, 29, (uint)(now.Hour / 10));          // 小时-十位
            SetParity(ref w);
            return w;
        }

        private static uint EncodeDate(DateTime now, int sdi, int ssm)
        {
            uint w = Shell(LabelDate, sdi, ssm);
            int yy = now.Year % 100;
            SetBits(ref w, 11, 14, (uint)(yy % 10));                // 年-个位
            SetBits(ref w, 15, 18, (uint)(yy / 10));                // 年-十位
            SetBits(ref w, 19, 22, (uint)(now.Month % 10));         // 月-个位
            SetBits(ref w, 23, 23, (uint)(now.Month / 10));         // 月-十位
            SetBits(ref w, 24, 27, (uint)(now.Day % 10));           // 日-个位
            SetBits(ref w, 28, 29, (uint)(now.Day / 10));           // 日-十位
            SetParity(ref w);
            return w;
        }

        // 仿真用：给回传（TX，APU→飞机）信号造一个合格式的字
        public static uint EncodeSimulated(ArincSignal s, int tick)
        {
            if (s == null) return 0;
            if (IsTimeSignal(s))
                return (s.Label == LabelTime2019) ? EncodeTimeGmt2019(DateTime.Now, 1, 3)
                                                  : EncodeTime2034(DateTime.Now, 1, 3);
            if (IsDateSignal(s)) return EncodeDate(DateTime.Now, 1, 3);
            if (IsAnalogSignal(s))
            {
                double v = SimValue(s, tick);
                return EncodeAnalogWord(s, v, 1, 3);
            }
            uint w = Shell(s.Label, 1, 3);
            for (int bit = 11; bit <= 29; bit++)
            {
                if (!IsDiscreteBitName(s.Bits[bit])) continue;
                if (((tick / 5 + s.Label * 3 + bit * 2) % 7) == 0) w |= 1u << (bit - 1);
            }
            SetParity(ref w);
            return w;
        }

        private static double SimValue(ArincSignal s, int tick)
        {
            double lo, hi;
            if (ParseRange(s.Range, out lo, out hi))
            {
                double mid = (lo + hi) / 2.0;
                double amp = (hi - lo) * 0.35;
                return mid + amp * Math.Sin((tick + s.Label) / 30.0);
            }
            if (s.Lsb > 0) return 50 + 30 * Math.Sin((tick + s.Label) / 30.0);
            return 0;
        }

        // ---- 解码 ----
        public static double DecodeValue(ArincSignal s, uint word)
        {
            if (s == null) return 0;
            if (IsTimeSignal(s))
            {
                int hh, mm, ss;
                if (s.Label == LabelTime2019)
                {
                    ss = (int)GetBits(word, 12, 17);
                    mm = (int)GetBits(word, 18, 23);
                    hh = (int)GetBits(word, 24, 28);
                }
                else
                {
                    ss = (int)GetBits(word, 11, 16);
                    mm = (int)GetBits(word, 17, 20) + 10 * (int)GetBits(word, 21, 23);
                    hh = (int)GetBits(word, 24, 27) + 10 * (int)GetBits(word, 28, 29);
                }
                return hh * 10000.0 + mm * 100.0 + ss;
            }
            if (IsDateSignal(s))
            {
                int yy = (int)GetBits(word, 11, 14) + 10 * (int)GetBits(word, 15, 18);
                int mo = (int)GetBits(word, 19, 22) + 10 * (int)GetBits(word, 23, 23);
                int dd = (int)GetBits(word, 24, 27) + 10 * (int)GetBits(word, 28, 29);
                return (2000 + yy) * 10000.0 + mo * 100.0 + dd;
            }
            if (IsAnalogSignal(s))
            {
                int lsbBit = FindDataLsbBit(s);
                int width = 28 - lsbBit + 1;
                uint mask = width >= 32 ? 0xFFFFFFFFu : ((1u << width) - 1u);
                uint mag = (word >> (lsbBit - 1)) & mask;
                double lsb = s.Lsb > 0 ? s.Lsb : 1;
                double v = mag * lsb;
                if (((word >> 28) & 1u) != 0 && mag != 0) v = -v;
                return v;
            }
            return 0;
        }

        // 界面文本：时间/日期/离散字返回专用显示文本；模拟量返回 null（走 FmtValue 数值格式）
        public static string SpecialText(ArincSignal s, uint word, double value)
        {
            if (s == null) return null;
            if (IsTimeSignal(s))
            {
                if (word == 0) return "--:--:--";
                int n = (int)Math.Round(value);
                return (n / 10000).ToString("00") + ":" + ((n / 100) % 100).ToString("00") + ":" + (n % 100).ToString("00");
            }
            if (IsDateSignal(s))
            {
                if (word == 0) return "--";
                int n = (int)Math.Round(value);
                return (n / 10000).ToString("0000") + "-" + ((n / 100) % 100).ToString("00") + "-" + (n % 100).ToString("00");
            }
            if (!IsAnalogSignal(s))
            {
                if (word == 0) return "--";
                int on = 0;
                for (int bit = 11; bit <= 29; bit++)
                {
                    if (!IsDiscreteBitName(s.Bits[bit])) continue;
                    if (((word >> (bit - 1)) & 1u) != 0) on++;
                }
                return "置位 " + on;
            }
            return null;
        }
    }

    // ============================================================
    // 429 下发参数面板（可嵌入新主界面 / 旧版新界面）
    //   · 每个 RX 信号一行：人工填写（模拟量输入框 / 离散位开关）、
    //     系统时间自动（只读显示）、采集转发（显示绑定变量）；
    //   · 「立即下发」按钮 → CommHub.Arinc429.SendNow → 按位定义组字写 429 发送通道。
    // ============================================================
    public sealed class Aircraft429SendPanel : UserControl
    {
        private sealed class RowInfo
        {
            public ArincSignal Sig;
            public TextBox Tb;
            public Label Val;
            public Label Source;
            public bool Analog;
            public bool Time;
            public bool Date;
        }

        private readonly string protoName;
        private readonly List<RowInfo> rows = new List<RowInfo>();
        private Panel body;
        private Button btnSend;
        private Label labSummary;
        private Timer timer;
        private bool building;
        private string lastStat = "";
        private LayoutEventHandler parentLayout;
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public Aircraft429SendPanel(string protoName)
        {
            this.protoName = protoName ?? "";
            BackColor = Ui.Face;
            Size = new Size(1660, 760);
            MinimumSize = new Size(600, 260);
            Build();
            timer = new Timer();
            timer.Interval = 500;
            timer.Tick += delegate { RefreshLive(); };
            timer.Start();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (Parent != null && parentLayout != null) Parent.Layout -= parentLayout;
                parentLayout = null;
                if (timer != null)
                {
                    try { timer.Stop(); timer.Dispose(); } catch { }
                    timer = null;
                }
            }
            base.Dispose(disposing);
        }

        // 嵌入页签时始终铺满父容器客户区（不受外层 FitStretch 缩放影响）
        private void FitToParent()
        {
            Control p = Parent;
            if (p == null || p.IsDisposed) return;
            Rectangle r = p.ClientRectangle;
            if (r.Width <= 0 || r.Height <= 0) return;
            if (Left != r.X || Top != r.Y || Width != r.Width || Height != r.Height)
                Bounds = r;
        }

        protected override void OnParentChanged(EventArgs e)
        {
            Control old = Parent;
            if (old != null && parentLayout != null) old.Layout -= parentLayout;
            base.OnParentChanged(e);
            Control p = Parent;
            if (p != null)
            {
                if (parentLayout == null) parentLayout = delegate(object o, LayoutEventArgs le) { FitToParent(); };
                p.Layout += parentLayout;
            }
            FitToParent();
        }

        private void Build()
        {
            btnSend = new Button();
            btnSend.FlatStyle = FlatStyle.Flat;
            btnSend.FlatAppearance.BorderColor = Ui.Nav;
            btnSend.BackColor = Ui.Nav;
            btnSend.ForeColor = Color.White;
            btnSend.Font = Ui.FB;
            btnSend.Text = "立即下发（飞机→APU）";
            btnSend.Location = new Point(8, 6);
            btnSend.Size = new Size(214, 34);
            btnSend.Cursor = Cursors.Hand;
            btnSend.Click += delegate { OnSend(); };
            Controls.Add(btnSend);

            labSummary = new Label();
            labSummary.Location = new Point(232, 8);
            labSummary.Size = new Size(Math.Max(220, Width - 240), 30);
            labSummary.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            labSummary.Font = Ui.FS;
            labSummary.ForeColor = Ui.Text;
            labSummary.BackColor = Color.Transparent;
            labSummary.TextAlign = ContentAlignment.MiddleLeft;
            labSummary.AutoEllipsis = true;
            Controls.Add(labSummary);

            body = new Panel();
            body.Location = new Point(0, 46);
            body.Size = new Size(Width, Height - 46);
            body.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            body.AutoScroll = true;
            body.BackColor = Color.White;
            body.BorderStyle = BorderStyle.FixedSingle;
            Controls.Add(body);

            building = true;
            try { BuildRows(); }
            finally { building = false; }
            RefreshLive();
        }

        private Label MakeName(ArincSignal s, int y, string extra)
        {
            Label l = new Label();
            string cap = s.LabelOct + " " + (s.Name ?? "");
            string r = (s.Range ?? "").Trim();
            if (r.Length > 0 && r != "/")
            {
                string u = (s.Unit ?? "").Trim();
                if (u == "/" || u == "无" || u == "-") u = "";
                cap += "  [" + r + (u.Length > 0 ? " " + u : "") + "]";
            }
            if (!string.IsNullOrEmpty(extra)) cap += extra;
            l.Text = cap;
            l.Font = Ui.FS;
            l.ForeColor = Ui.Text;
            l.BackColor = Color.White;
            l.Location = new Point(10, y);
            l.Size = new Size(382, 24);
            l.TextAlign = ContentAlignment.MiddleLeft;
            l.AutoEllipsis = true;
            l.UseCompatibleTextRendering = false;
            body.Controls.Add(l);
            return l;
        }

        private Label MakeSource(int x, int y)
        {
            Label l = new Label();
            l.Font = Ui.FS;
            l.ForeColor = Color.FromArgb(66, 88, 116);
            l.BackColor = Color.White;
            l.Location = new Point(x, y);
            l.Size = new Size(640, 24);
            l.TextAlign = ContentAlignment.MiddleLeft;
            l.AutoEllipsis = true;
            l.UseCompatibleTextRendering = false;
            body.Controls.Add(l);
            return l;
        }

        private void BuildRows()
        {
            List<ArincSignal> list = ProtocolRepo.SignalsOf(protoName, "RX");
            int y = 8;
            for (int i = 0; i < list.Count; i++)
            {
                ArincSignal s = list[i];
                RowInfo row = new RowInfo();
                row.Sig = s;
                row.Time = ArincCodec.IsTimeSignal(s);
                row.Date = ArincCodec.IsDateSignal(s);
                row.Analog = ArincCodec.IsAnalogSignal(s);
                rows.Add(row);

                if (row.Time || row.Date)
                {
                    MakeName(s, y, "");
                    Label val = new Label();
                    val.Font = Ui.FV;
                    val.BorderStyle = BorderStyle.Fixed3D;
                    val.BackColor = Color.FromArgb(240, 244, 248);
                    val.ForeColor = Ui.Text;
                    val.TextAlign = ContentAlignment.MiddleCenter;
                    val.Location = new Point(400, y);
                    val.Size = new Size(116, 24);
                    val.Text = "--";
                    body.Controls.Add(val);
                    row.Val = val;
                    row.Source = MakeSource(526, y);
                    y += 32;
                }
                else if (row.Analog)
                {
                    MakeName(s, y, "");
                    TextBox tb = new TextBox();
                    tb.Font = Ui.FV;
                    tb.TextAlign = HorizontalAlignment.Right;
                    tb.BorderStyle = BorderStyle.Fixed3D;
                    tb.Location = new Point(400, y);
                    tb.Size = new Size(116, 24);
                    tb.Text = Aircraft429.FormatNum(Aircraft429.GetValue(s));
                    body.Controls.Add(tb);
                    row.Tb = tb;
                    row.Source = MakeSource(526, y);
                    RowInfo capRow = row;
                    tb.Leave += delegate { CommitAnalog(capRow); };
                    tb.KeyDown += delegate(object o, KeyEventArgs ke)
                    {
                        if (ke.KeyCode == Keys.Enter)
                        {
                            CommitAnalog(capRow);
                            ke.Handled = true;
                            ke.SuppressKeyPress = true;
                        }
                    };
                    y += 46;
                }
                else
                {
                    List<int> bits = new List<int>();
                    for (int bit = 11; bit <= 29; bit++)
                        if (ArincCodec.IsDiscreteBitName(s.Bits[bit])) bits.Add(bit);
                    MakeName(s, y, bits.Count == 0 ? "（固定配置字，随协议下发）" : "");
                    if (bits.Count == 0)
                    {
                        row.Source = MakeSource(400, y);
                        y += 32;
                    }
                    else
                    {
                        row.Source = MakeSource(400, y);
                        int cols = 2, rowH = 26;
                        for (int k = 0; k < bits.Count; k++)
                        {
                            int bit = bits[k];
                            int c = k % cols, r = k / cols;
                            CheckBox cb = new CheckBox();
                            cb.Text = "位" + bit + " " + (s.Bits[bit] ?? "").Trim();
                            cb.Font = Ui.FS;
                            cb.ForeColor = Ui.Text;
                            cb.BackColor = Color.White;
                            cb.UseVisualStyleBackColor = false;
                            cb.AutoEllipsis = true;
                            cb.Location = new Point(400 + c * 236, y + 26 + r * rowH);
                            cb.Size = new Size(230, 22);
                            cb.Checked = Aircraft429.GetBit(s, bit, false);
                            body.Controls.Add(cb);
                            int lb = bit;
                            ArincSignal cs = s;
                            cb.CheckedChanged += delegate(object o, EventArgs ev)
                            {
                                if (building) return;
                                Aircraft429.SetBit(cs, lb, cb.Checked);
                                App.Log("429下发位设定：" + protoName + " " + cs.LabelOct + " " + cs.Name +
                                    " 位" + lb + " = " + (cb.Checked ? "1" : "0"));
                                lastStat = "";
                                RefreshLive();
                            };
                        }
                        int rowsN = (bits.Count + cols - 1) / cols;
                        y += 28 + rowsN * rowH + 8;
                    }
                }
            }
            body.AutoScrollMinSize = new Size(0, y + 10);
        }

        private void CommitAnalog(RowInfo row)
        {
            if (building || row == null || row.Tb == null || row.Sig == null) return;
            if (row.Tb.IsDisposed) return;
            string txt = (row.Tb.Text ?? "").Trim();
            double v;
            if (!double.TryParse(txt, NumberStyles.Any, Inv, out v) || double.IsNaN(v) || double.IsInfinity(v))
            {
                row.Tb.Text = Aircraft429.FormatNum(Aircraft429.GetValue(row.Sig));
                return;
            }
            double lo, hi;
            if (ArincCodec.ParseRange(row.Sig.Range, out lo, out hi))
            {
                if (v < lo) v = lo;
                if (v > hi) v = hi;
            }
            double cur = Aircraft429.GetValue(row.Sig);
            if (Math.Abs(v - cur) > 1e-12)
            {
                Aircraft429.SetValue(row.Sig, v);
                App.Log("429下发设定：" + protoName + " " + row.Sig.LabelOct + " " + row.Sig.Name +
                    " = " + Aircraft429.FormatNum(v) + " " + (row.Sig.Unit ?? ""));
                lastStat = "";
            }
            row.Tb.Text = Aircraft429.FormatNum(v);
            RefreshLive();
        }

        private void OnSend()
        {
            int n; bool sim; string msg;
            bool ok = CommHub.Arinc429.SendNow(out n, out sim, out msg);
            string ts = DateTime.Now.ToString("HH:mm:ss");
            if (ok)
                lastStat = "最近下发 " + ts + " · " + n + " 字" + (sim ? "（模拟/未写板卡）" : "（已写板卡）");
            else
                lastStat = "下发失败 " + ts + "：" + (msg ?? "");
            App.Log("429下发（" + protoName + "）：RX 字 " + n + " 个" +
                (sim ? "（模拟/未写板卡）" : "（已写板卡）") + (ok ? "" : " 失败:" + msg));
            RefreshLive();
        }

        public void RefreshLive()
        {
            if (body == null || body.IsDisposed) return;
            FitToParent();
            DateTime now = DateTime.Now;
            for (int i = 0; i < rows.Count; i++)
            {
                RowInfo r = rows[i];
                if (r.Sig == null) continue;
                if (r.Time && r.Val != null)
                {
                    string t = now.ToString("HH:mm:ss");
                    if (r.Val.Text != t) r.Val.Text = t;
                }
                else if (r.Date && r.Val != null)
                {
                    string t = now.ToString("yyyy-MM-dd");
                    if (r.Val.Text != t) r.Val.Text = t;
                }
                else if (r.Analog && r.Tb != null && !r.Tb.IsDisposed && !r.Tb.Focused)
                {
                    string t = Aircraft429.FormatNum(Aircraft429.GetValue(r.Sig));
                    if (r.Tb.Text != t) r.Tb.Text = t;
                }
                if (r.Source != null && !r.Source.IsDisposed)
                {
                    string sl = "来源：" + Aircraft429.SourceLabelOf(r.Sig);
                    if (r.Source.Text != sl) r.Source.Text = sl;
                }
            }
            if (labSummary != null && !labSummary.IsDisposed)
            {
                string t = SummaryText();
                if (labSummary.Text != t) labSummary.Text = t;
            }
        }

        private string SummaryText()
        {
            int man = 0, tm = 0, fw = 0;
            for (int i = 0; i < rows.Count; i++)
            {
                string k = Aircraft429.SourceKindOf(rows[i].Sig);
                if (k == Aircraft429.SrcTime) tm++;
                else if (k == Aircraft429.SrcForward) fw++;
                else man++;
            }
            string head = "RX " + rows.Count + " 字：人工填写 " + man + " · 系统时间 " + tm + " · 采集转发 " + fw;
            return lastStat.Length > 0 ? head + "｜" + lastStat : head;
        }
    }
}
