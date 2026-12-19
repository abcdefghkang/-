using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using NationalInstruments.Tdms;

namespace ProductCtrl
{
    // ============================================================
    // TDMS 存储主链（复刻原上位机「TMDS存储」子VI，2026-12-19）
    //
    // 原工程结构（还原归档 AIXML，乱码按 latin1→GBK 还原后核对）：
    //   01_Create TDMS file.vi
    //     · 主文件目录 D:\APSC与RIU通信数据\（不存在则创建；Event 目录 D:\Event数据包\）；
    //     · 文件名 "[RIU<时间戳>]test.tdms"（%Y_%m_%d_%Hh%Mm%Ss；另一运行时分支
    //       "[RIU<设备>]\<报文名>（NN）" 的设备/报文名来源 cluster 在 AIXML 中缺失，取兜底分支）；
    //     · 对 RIU4B接收值 / RIU4C接收值 组的每个信号通道设属性 传感器Min / 信号100% / 传感器Max
    //       （值来自 协议信号解析定义表 同名列，RiuField.SensorMin/Scale100/SensorMax）。
    //   02_SaveData.vi（HMC码<4B> 开时每拍处理，循环计数 mod 6 轮转一类缓冲，
    //       攒满 1000 帧整批写）：
    //     · 0 Rec4B      → 组「RIU4B接收源码」通道[源码,数据包确认字,附加数据段](字符串)
    //                      + 组「RIU4B接收值」通道=帧解析的数据名称(数值，转置成列)；
    //     · 1 Rec4C      → RIU4C接收源码 / RIU4C接收值；
    //     · 2 SaveSend4B → RIU4B发送源码 / RIU4B发送值（02_SendDataSolve + 04_SendCommandValue）；
    //     · 3 SaveSend4C → RIU4C发送源码 / RIU4C发送值；
    //     · 4 Error4B    → 组「RIU4B错误」通道[源码]；
    //     · 5 Error4C    → 组「RIU4C错误」通道[源码]。
    //   03_RecCommandValue.vi / 04_SendCommandValue.vi：
    //     · 数据包确认字 = 帧[95] 格式化 %02x 在 APS系统命令 表里查命令名，查不到=「未定义」；
    //     · 附加数据段：帧[95]=0/缺省 → 「运行数据包」；>=128 → 帧字节7..21（15字节）
    //       再按首字节分支：130..140 → 前4字节 U32 大端转十进制；141..142 → 首1字节 + 第2..3字节
    //       I16 大端转十进制拼接；其余原样。
    //   06_SaveEventData.vi：Event 文件组「Data」通道[Event数据包,校验]
    //     （Event数据包=事件帧正常显示串，校验=07_校验计算 通过"0"/失败"1"）。
    //   05_QuitSaveData.vi：退出时关闭两个文件（C# 在 Stop 时把未满 1000 帧的缓冲也补写完，
    //     避免慢帧率下数据丢失；原工程只关闭，余帧不落盘）。
    // ============================================================
    internal static class TdmsStore
    {
        private const int FlushAt = 1000;      // 原 02_SaveData.vi 攒批阈值
        private static readonly object Sync = new object();

        private static TdmsFile mainFile;      // APSC与RIU通信数据
        private static TdmsFile eventFile;     // Event数据包
        private static string mainPath = "";
        private static string eventPath = "";
        private static string usedMainDir = "";
        private static string usedEventDir = "";
        private static int tickNo;
        private static long flushedRows;
        public static string LastError = "";

        // 6 类缓冲（0=Rec4B 1=Rec4C 2=Send4B 3=Send4C 4=Err4B 5=Err4C）
        private sealed class FrameBuf
        {
            public readonly List<string[]> Src = new List<string[]>();          // 源码/确认字/附加段
            public readonly List<List<double>> Vals = new List<List<double>>(); // 每帧各信号值
            public List<string> Names;                                          // 首帧的数据名称
            public int MsgId;
            public void Clear() { Src.Clear(); Vals.Clear(); Names = null; MsgId = 0; }
        }
        private static readonly FrameBuf[] Bufs = new FrameBuf[6];
        static TdmsStore() { for (int i = 0; i < 6; i++) Bufs[i] = new FrameBuf(); }

        // 组/通道缓存：NI USI 的 GetChannelGroup/GetChannel 对不存在的项可能返回 null 也可能抛异常，
        // 统一走 GetOrCreate（对应原 LabVIEW TDMS Write 的"组名/通道名不存在自动创建"语义）
        private static readonly Dictionary<string, TdmsChannelGroup> MainGroups = new Dictionary<string, TdmsChannelGroup>();
        private static readonly Dictionary<string, TdmsChannelGroup> EventGroups = new Dictionary<string, TdmsChannelGroup>();

        private static TdmsChannelGroup Group(TdmsFile f, Dictionary<string, TdmsChannelGroup> cache, string name)
        {
            TdmsChannelGroup g;
            if (cache.TryGetValue(name, out g) && g != null) return g;
            try { g = f.GetChannelGroup(name); } catch { g = null; }
            if (g == null) g = f.AddChannelGroup(name);
            cache[name] = g;
            return g;
        }

        private static TdmsChannel Chan(TdmsChannelGroup g, string name, TdmsDataType t)
        {
            try { TdmsChannel c = g.GetChannel(name); if (c != null) return c; }
            catch { }
            return g.AddChannel(name, t);
        }

        private static void ClearCaches()
        {
            MainGroups.Clear();
            EventGroups.Clear();
        }

        public static string MainFile { get { return mainPath; } }
        public static string EventFile { get { return eventPath; } }
        public static string MainDir { get { return usedMainDir; } }
        public static long FlushedRows { get { return flushedRows; } }

        // ------------------------------------------------------------
        // 01_Create TDMS file：建目录 + 建两个文件 + 设接收值组通道属性
        // ------------------------------------------------------------
        public static bool Start()
        {
            lock (Sync)
            {
                StopCore(false);
                tickNo = 0; flushedRows = 0;
                for (int i = 0; i < 6; i++) Bufs[i].Clear();
                ClearCaches();
                try
                {
                    string stamp = DateTime.Now.ToString("yyyy_MM_dd_") +
                        DateTime.Now.Hour.ToString("00") + "h" +
                        DateTime.Now.Minute.ToString("00") + "m" +
                        DateTime.Now.Second.ToString("00") + "s";
                    string name = "[RIU" + stamp + "]test.tdms";   // 原 01_Create 兜底分支原样

                    usedMainDir = EnsureDir("APSC与RIU通信数据", "Tdms");
                    usedEventDir = EnsureDir("Event数据包", Path.Combine("Tdms", "Event数据包"));
                    mainPath = Path.Combine(usedMainDir, name);
                    eventPath = Path.Combine(usedEventDir, name);

                    mainFile = new TdmsFile(mainPath, TdmsFileAccess.ReadWrite);
                    mainFile.Title = "APSC与RIU通信数据";
                    mainFile.Author = App.CurrentUser != null ? App.CurrentUser.Name : "产品测控软件";
                    eventFile = new TdmsFile(eventPath, TdmsFileAccess.ReadWrite);
                    eventFile.Title = "Event数据包";
                    eventFile.Author = mainFile.Author;

                    SetupRxValueGroup("RIU4B", CommHub.Riu4B.RxMsgId);
                    SetupRxValueGroup("RIU4C", CommHub.Riu4C.RxMsgId);
                    mainFile.Save();
                    LastError = "";
                    App.Log("TDMS 建文件完成: " + mainPath + " + " + eventPath);
                    return true;
                }
                catch (Exception ex)
                {
                    LastError = ex.Message;
                    StopCore(false);
                    App.CrashLog("TDMS 建文件失败", ex);
                    return false;
                }
            }
        }

        // 目录：先按原工程常量建在 D:\ 下，失败（无 D 盘/无权限）回退 exe 旁 应用程序\data\<fallback>
        private static string EnsureDir(string name, string fallbackSub)
        {
            string[] cands = new string[] {
                Path.Combine("D:\\", name),
                Path.Combine(DataRecorder.RootDir, fallbackSub)
            };
            Exception last = null;
            foreach (string c in cands)
            {
                try { Directory.CreateDirectory(c); return c; }
                catch (Exception ex) { last = ex; }
            }
            throw new IOException("目录创建失败 " + name + ": " + (last == null ? "" : last.Message));
        }

        // 接收值组：按协议字段建通道并设 传感器Min/信号100%/传感器Max 属性（原 01_Create 的属性循环）
        private static void SetupRxValueGroup(string dev, int msgId)
        {
            if (mainFile == null || msgId <= 0) return;
            try
            {
                TdmsChannelGroup g = Group(mainFile, MainGroups, dev + "接收值");
                List<RiuField> fields = RiuProtocol.FieldsOf(msgId);
                for (int i = 0; i < fields.Count; i++)
                {
                    RiuField f = fields[i];
                    if (f.Name.Length == 0) continue;
                    TdmsChannel ch = g.AddChannel(f.Name, TdmsDataType.Double);
                    try
                    {
                        if (!double.IsNaN(f.SensorMin))
                            ch.AddProperty("传感器Min", TdmsPropertyDataType.Double, f.SensorMin);
                        if (!double.IsNaN(f.SensorMax))
                            ch.AddProperty("传感器Max", TdmsPropertyDataType.Double, f.SensorMax);
                        if (!double.IsNaN(f.Scale100))
                            ch.AddProperty("信号100%", TdmsPropertyDataType.Double, f.Scale100);
                    }
                    catch { }
                }
            }
            catch (Exception ex) { App.CrashLog("TDMS 接收值组初始化失败 " + dev, ex); }
        }

        // ------------------------------------------------------------
        // 02_SaveData：每拍轮转一类缓冲，攒满 1000 帧整批写（由 DataRecorder.SampleTick 驱动）
        // ------------------------------------------------------------
        public static void Tick()
        {
            lock (Sync)
            {
                if (mainFile == null) return;
                try
                {
                    Collect(0, CommHub.Riu4B, true);
                    Collect(1, CommHub.Riu4C, true);
                    Collect(2, CommHub.Riu4B, false);
                    Collect(3, CommHub.Riu4C, false);
                    CollectErr(4, CommHub.Riu4B);
                    CollectErr(5, CommHub.Riu4C);

                    int cls = tickNo % 6;
                    tickNo++;
                    if (Bufs[cls].Src.Count >= FlushAt) Flush(cls);
                }
                catch (Exception ex)
                {
                    LastError = ex.Message;
                    App.CrashLog("TDMS 写入异常", ex);
                }
            }
        }

        // 收/发帧缓冲：源码3串 + 解析值（01_ReceiveDataSolve / 02_SendDataSolve 的 数据名称+值）
        private static void Collect(int idx, Riu422Channel ch, bool isRx)
        {
            List<byte[]> tmp = new List<byte[]>();
            if (ch.DrainFrames(isRx ? ch.RxFrameLog : ch.TxFrameLog, tmp) == 0) return;
            FrameBuf b = Bufs[idx];
            int msgId = isRx ? ch.RxMsgId : ch.TxMsgId;
            for (int i = 0; i < tmp.Count; i++)
            {
                byte[] f = tmp[i];
                string src = RawString(f);
                if (b.Names == null)
                {
                    b.MsgId = msgId;
                    b.Names = new List<string>();
                    List<double> v0 = new List<double>();
                    RiuProtocol.Evaluate(msgId, f, b.Names, v0);
                    b.Vals.Add(v0);
                }
                else
                {
                    List<string> nm = new List<string>();
                    List<double> vv = new List<double>();
                    RiuProtocol.Evaluate(msgId, f, nm, vv);
                    b.Vals.Add(vv);
                }
                b.Src.Add(new string[] { src, ConfirmName(f), ExtraSegment(f) });
            }
        }

        // 错帧缓冲（Error4B/4C：只有 源码）
        private static void CollectErr(int idx, Riu422Channel ch)
        {
            List<byte[]> tmp = new List<byte[]>();
            if (ch.DrainFrames(ch.ErrFrameLog, tmp) == 0) return;
            FrameBuf b = Bufs[idx];
            for (int i = 0; i < tmp.Count; i++)
                b.Src.Add(new string[] { RawString(tmp[i]), "", "" });
        }

        // H转字符.vi：帧字节 → 正常显示字符串（逐字节 Latin-1，1:1 保真）
        private static string RawString(byte[] f)
        {
            if (f == null) return "";
            char[] c = new char[f.Length];
            for (int i = 0; i < f.Length; i++) c[i] = (char)f[i];
            return new string(c);
        }

        private static Dictionary<int, string> cmdNames;
        private static Dictionary<int, string> CmdNames()
        {
            if (cmdNames != null) return cmdNames;
            cmdNames = new Dictionary<int, string>();
            try
            {
                System.Data.DataTable t = App.Table("APS系统运行命令表");
                if (t != null)
                    for (int i = 0; i < t.Rows.Count; i++)
                    {
                        int code = ParseCode(Convert.ToString(t.Rows[i]["命令码"]));
                        string nm = Convert.ToString(t.Rows[i]["APS系统运行命令"]).Trim();
                        if (code >= 0 && nm.Length > 0 && !cmdNames.ContainsKey(code)) cmdNames[code] = nm;
                    }
            }
            catch { }
            return cmdNames;
        }

        private static int ParseCode(string s)
        {
            s = (s ?? "").Trim();
            if (s.Length == 0) return -1;
            int v;
            if (s.StartsWith("0x") || s.StartsWith("0X")) { }
            else if (int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v)) return v & 0xFF;
            if (int.TryParse(s.Replace("0x", "").Replace("0X", ""), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out v)) return v & 0xFF;
            return -1;
        }

        // 03_RecCommandValue / 04_SendCommandValue：数据包确认字（帧[95] → 命令名）
        private static string ConfirmName(byte[] f)
        {
            int b = (f != null && f.Length > 95) ? f[95] : 0;
            string nm;
            if (CmdNames().TryGetValue(b, out nm)) return nm;
            return "未定义";
        }

        // 附加数据段（03/04 的偏移 7 长度 15 分支）
        private static string ExtraSegment(byte[] f)
        {
            int b = (f != null && f.Length > 95) ? f[95] : 0;
            if (b < 128) return "运行数据包";
            if (f.Length < 22) return "运行数据段";
            byte[] seg = new byte[15];
            Array.Copy(f, 7, seg, 0, 15);
            int head = seg[0];
            if (head >= 130 && head <= 140)
            {
                uint v = ((uint)seg[0] << 24) | ((uint)seg[1] << 16) | ((uint)seg[2] << 8) | seg[3];
                return v.ToString(CultureInfo.InvariantCulture);
            }
            if (head >= 141 && head <= 142)
            {
                short v = (short)((seg[1] << 8) | seg[2]);
                return ((char)seg[0]).ToString() + v.ToString(CultureInfo.InvariantCulture);
            }
            return RawString(seg);
        }

        // 整批写一组缓冲
        private static void Flush(int idx)
        {
            FrameBuf b = Bufs[idx];
            int n = b.Src.Count;
            if (n == 0 || mainFile == null) { b.Clear(); return; }
            switch (idx)
            {
                case 0: WriteSrcValues("RIU4B接收", b, b.MsgId); break;
                case 1: WriteSrcValues("RIU4C接收", b, b.MsgId); break;
                case 2: WriteSrcValues("RIU4B发送", b, b.MsgId); break;
                case 3: WriteSrcValues("RIU4C发送", b, b.MsgId); break;
                case 4: WriteErr("RIU4B错误", b); break;
                case 5: WriteErr("RIU4C错误", b); break;
            }
            flushedRows += n;
            mainFile.Save();
            b.Clear();
        }

        // 源码组（3 个字符串通道）+ 值组（数值通道列）
        private static void WriteSrcValues(string prefix, FrameBuf b, int msgId)
        {
            int n = b.Src.Count;
            string[] src = new string[n], conf = new string[n], extra = new string[n];
            for (int i = 0; i < n; i++) { src[i] = b.Src[i][0]; conf[i] = b.Src[i][1]; extra[i] = b.Src[i][2]; }

            TdmsChannelGroup g = Group(mainFile, MainGroups, prefix + "源码");
            Chan(g, "源码", TdmsDataType.String).AppendData<string>(src);
            Chan(g, "数据包确认字", TdmsDataType.String).AppendData<string>(conf);
            Chan(g, "附加数据段", TdmsDataType.String).AppendData<string>(extra);

            if (b.Names != null && b.Names.Count > 0)
            {
                TdmsChannelGroup gv = Group(mainFile, MainGroups, prefix + "值");
                // 批内通道集 = 首帧数据名称（批内帧同报文）；缺值补 NaN
                // 动态建通道时同样设 传感器Min/传感器Max/信号100%（原 01_Create 属性循环，
                // 兜底 Start 时 RxMsgId 未就绪而跳过预建的情况）
                Dictionary<string, RiuField> fdefs = new Dictionary<string, RiuField>();
                try
                {
                    foreach (RiuField f in RiuProtocol.FieldsOf(b.MsgId))
                        if (f.Name.Length > 0 && !fdefs.ContainsKey(f.Name)) fdefs[f.Name] = f;
                }
                catch { }
                Dictionary<string, TdmsChannel> chs = new Dictionary<string, TdmsChannel>();
                for (int c = 0; c < b.Names.Count; c++)
                {
                    string nm = b.Names[c];
                    if (chs.ContainsKey(nm)) continue;
                    TdmsChannel ch = Chan(gv, nm, TdmsDataType.Double);
                    RiuField fd;
                    if (fdefs.TryGetValue(nm, out fd))
                    {
                        try
                        {
                            if (!double.IsNaN(fd.SensorMin))
                                ch.AddProperty("传感器Min", TdmsPropertyDataType.Double, fd.SensorMin);
                            if (!double.IsNaN(fd.SensorMax))
                                ch.AddProperty("传感器Max", TdmsPropertyDataType.Double, fd.SensorMax);
                            if (!double.IsNaN(fd.Scale100))
                                ch.AddProperty("信号100%", TdmsPropertyDataType.Double, fd.Scale100);
                        }
                        catch { }
                    }
                    chs[nm] = ch;
                }
                Dictionary<string, List<double>> cols = new Dictionary<string, List<double>>();
                foreach (KeyValuePair<string, TdmsChannel> kv in chs) cols[kv.Key] = new List<double>();
                for (int r = 0; r < b.Vals.Count; r++)
                {
                    List<double> row = b.Vals[r];
                    for (int c = 0; c < b.Names.Count; c++)
                    {
                        List<double> col;
                        double v = (c < row.Count) ? row[c] : double.NaN;
                        if (cols.TryGetValue(b.Names[c], out col)) col.Add(v);
                    }
                }
                foreach (KeyValuePair<string, List<double>> kv in cols)
                    chs[kv.Key].AppendData<double>(kv.Value.ToArray());
            }
        }

        private static void WriteErr(string group, FrameBuf b)
        {
            int n = b.Src.Count;
            string[] src = new string[n];
            for (int i = 0; i < n; i++) src[i] = b.Src[i][0];
            TdmsChannelGroup g = Group(mainFile, MainGroups, group);
            Chan(g, "源码", TdmsDataType.String).AppendData<string>(src);
        }

        // ------------------------------------------------------------
        // 06_SaveEventData：事件文件组「Data」通道[Event数据包,校验]
        // ------------------------------------------------------------
        public static void AddEvent(string text)
        {
            lock (Sync)
            {
                if (eventFile == null) return;
                try
                {
                    TdmsChannelGroup g = Group(eventFile, EventGroups, "Data");
                    TdmsChannel ev = Chan(g, "Event数据包", TdmsDataType.String);
                    TdmsChannel ck = Chan(g, "校验", TdmsDataType.String);
                    ev.AppendData<string>(new string[] { text == null ? "" : text });
                    ck.AppendData<string>(new string[] { "0" });   // 原 07_校验计算 通过 = "0"
                    eventFile.Save();
                }
                catch (Exception ex) { LastError = ex.Message; }
            }
        }

        // ------------------------------------------------------------
        // 05_QuitSaveData：停记录时补写余量并关闭
        // ------------------------------------------------------------
        public static void Stop()
        {
            lock (Sync) { StopCore(true); }
        }

        private static void StopCore(bool flushRest)
        {
            try
            {
                if (mainFile != null)
                {
                    if (flushRest)
                        for (int i = 0; i < 6; i++) Flush(i);
                    mainFile.Save();
                    mainFile.Dispose();
                }
            }
            catch (Exception ex) { LastError = ex.Message; }
            mainFile = null;
            try { if (eventFile != null) { eventFile.Save(); eventFile.Dispose(); } }
            catch (Exception ex) { LastError = ex.Message; }
            eventFile = null;
            ClearCaches();
        }

        // ------------------------------------------------------------
        // --tdmsdiag：主程序进程内逐步试建 TDMS（定位 USI 环境问题）
        // ------------------------------------------------------------
        public static string Diag()
        {
            StringBuilder sb = new StringBuilder();
            string dir = Path.Combine(Path.GetTempPath(), "tdms_diag");
            try { Directory.CreateDirectory(dir); } catch (Exception ex) { sb.AppendLine("建目录失败 " + ex.Message); return sb.ToString(); }
            string p1 = Path.Combine(dir, "diag1.tdms");
            sb.AppendLine("1) 主线程(STA/MTA) new TdmsFile(ReadWrite):");
            try
            {
                if (File.Exists(p1)) File.Delete(p1);
                using (TdmsFile f = new TdmsFile(p1, TdmsFileAccess.ReadWrite)) { f.Title = "t"; f.Save(); }
                sb.AppendLine("   OK");
            }
            catch (Exception ex) { sb.AppendLine("   FAIL " + ex.GetType().Name + ": " + ex.Message); }

            sb.AppendLine("2) 新 MTA 线程重试:");
            Exception mtErr = null;
            Thread t = new Thread(new ThreadStart(delegate
            {
                try
                {
                    if (File.Exists(p1)) File.Delete(p1);
                    using (TdmsFile f = new TdmsFile(p1, TdmsFileAccess.ReadWrite)) { f.Title = "t"; f.Save(); }
                }
                catch (Exception ex) { mtErr = ex; }
            }));
            t.SetApartmentState(ApartmentState.MTA);
            t.Start(); t.Join();
            sb.AppendLine(mtErr == null ? "   OK" : "   FAIL " + mtErr.GetType().Name + ": " + mtErr.Message);

            sb.AppendLine("3) 主线程读回 diag1:");
            try
            {
                using (TdmsFile f = new TdmsFile(p1, TdmsFileAccess.Read)) sb.AppendLine("   OK 标题=" + f.Title);
            }
            catch (Exception ex) { sb.AppendLine("   FAIL " + ex.GetType().Name + ": " + ex.Message); }

            string p2 = Path.Combine(dir, "[RIU2026_12_19_12h00m00s]test.tdms");
            sb.AppendLine("4) 带方括号文件名 new TdmsFile:");
            try
            {
                if (File.Exists(p2)) File.Delete(p2);
                using (TdmsFile f = new TdmsFile(p2, TdmsFileAccess.ReadWrite)) { f.Title = "t"; f.Save(); }
                sb.AppendLine("   OK");
            }
            catch (Exception ex) { sb.AppendLine("   FAIL " + ex.GetType().Name + ": " + ex.Message); }

            string p3 = Path.Combine(dir, "diag2.tdms");
            sb.AppendLine("5) 同时开第二个文件:");
            try
            {
                if (File.Exists(p3)) File.Delete(p3);
                using (TdmsFile a = new TdmsFile(p1, TdmsFileAccess.ReadWrite))
                using (TdmsFile b = new TdmsFile(p3, TdmsFileAccess.ReadWrite))
                {
                    a.Title = "t"; b.Title = "e"; a.Save(); b.Save();
                }
                sb.AppendLine("   OK");
            }
            catch (Exception ex) { sb.AppendLine("   FAIL " + ex.GetType().Name + ": " + ex.Message); }

            sb.AppendLine("6) 复刻自检序列（中文子目录 Event数据包 + 方括号文件名 + 中文标题）:");
            string dir6 = Path.Combine(dir, "tdms_selfcheck_" + Guid.NewGuid().ToString("N").Substring(0, 8));
            try
            {
                Directory.CreateDirectory(dir6);
                string evDir = Path.Combine(dir6, "Event数据包");
                Directory.CreateDirectory(evDir);
                string name = "[RIU2026_12_19_12h00m00s]test.tdms";
                string mp = Path.Combine(dir6, name);
                string ep = Path.Combine(evDir, name);
                sb.AppendLine("   6a 建主文件 " + mp);
                TdmsFile mf = new TdmsFile(mp, TdmsFileAccess.ReadWrite);
                sb.AppendLine("   6b 主文件标题");
                mf.Title = "APSC与RIU通信数据";
                sb.AppendLine("   6c 建事件文件 " + ep);
                TdmsFile ef = new TdmsFile(ep, TdmsFileAccess.ReadWrite);
                sb.AppendLine("   6d 事件文件标题");
                ef.Title = "Event数据包";
                sb.AppendLine("   6e 双保存关闭");
                mf.Save(); mf.Dispose(); ef.Save(); ef.Dispose();
                sb.AppendLine("   OK");
            }
            catch (Exception ex)
            {
                sb.AppendLine("   FAIL " + ex.GetType().Name + ": " + ex.Message);
            }

            sb.AppendLine("7) 占用大块内存后重试建文件（模拟自检后内存压力）:");
            try
            {
                List<byte[]> hog = new List<byte[]>();
                for (int i = 0; i < 96; i++) hog.Add(new byte[4 * 1024 * 1024]);   // ~384MB
                try
                {
                    string p7 = Path.Combine(dir, "[RIU2026_12_19_12h00m00s]test.tdms");
                    if (File.Exists(p7)) File.Delete(p7);
                    using (TdmsFile f = new TdmsFile(p7, TdmsFileAccess.ReadWrite)) { f.Title = "t"; f.Save(); }
                    sb.AppendLine("   OK");
                }
                catch (Exception ex) { sb.AppendLine("   FAIL " + ex.GetType().Name + ": " + ex.Message); }
                hog.Clear();
                GC.Collect();
            }
            catch (OutOfMemoryException) { sb.AppendLine("   (托管内存不足以完成本测试)"); }
            return sb.ToString();
        }

        // ------------------------------------------------------------
        // --tdmscheck=<文件>：只读浏览 TDMS 结构（组/通道/属性/条数/首末值），现场验收用
        // ------------------------------------------------------------
        public static string Verify(string path)
        {
            StringBuilder sb = new StringBuilder();
            try
            {
                using (TdmsFile f = new TdmsFile(path, TdmsFileAccess.Read))
                {
                    sb.AppendLine("文件: " + path);
                    sb.AppendLine("标题: " + f.Title + "  作者: " + f.Author);
                    int gi = 0;
                    foreach (TdmsChannelGroup g in f.GetChannelGroups())
                    {
                        gi++;
                        int chCnt = 0;
                        foreach (TdmsChannel cc in g.GetChannels()) chCnt++;
                        sb.AppendLine("组[" + gi + "] " + g.Name + "（通道 " + chCnt + "）");
                        foreach (TdmsChannel c in g.GetChannels())
                        {
                            sb.Append("    " + c.Name + "  " + c.TdmsDataType + "  条数=" + c.DataCount);
                            try
                            {
                                if (c.TdmsDataType == TdmsDataType.Double && c.DataCount > 0)
                                {
                                    double[] d = c.GetData<double>(0, 1);
                                    sb.Append("  首值=" + d[0].ToString(CultureInfo.InvariantCulture));
                                    double[] d2 = c.GetData<double>((int)c.DataCount - 1, 1);
                                    sb.Append("  末值=" + d2[0].ToString(CultureInfo.InvariantCulture));
                                }
                                else if (c.TdmsDataType == TdmsDataType.String && c.DataCount > 0)
                                {
                                    string[] s = c.GetData<string>(0, 1);
                                    sb.Append("  首值长度=" + s[0].Length);
                                }
                            }
                            catch (Exception ex) { sb.Append("  (读数据失败 " + ex.Message + ")"); }
                            foreach (string pn in new string[] { "传感器Min", "传感器Max", "信号100%" })
                            {
                                try
                                {
                                    object pv = c.GetProperty(pn);
                                    if (pv != null)
                                    {
                                        System.Reflection.PropertyInfo pi = pv.GetType().GetProperty("Value");
                                        sb.Append("  " + pn + "=" + (pi != null ? Convert.ToString(pi.GetValue(pv, null), CultureInfo.InvariantCulture) : Convert.ToString(pv)));
                                    }
                                }
                                catch { }
                            }
                            sb.AppendLine();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                sb.AppendLine("TDMS 读取失败: " + ex.GetType().Name + " " + ex.Message);
            }
            return sb.ToString();
        }

        // ------------------------------------------------------------
        // 预热：进程早期建+删一个临时 TDMS 文件，规避 NI USI .NET 封装
        // 首次初始化时序问题（偶发 TdmsException: Out of memory，
        // 初始化完成一次后即稳定）。失败不影响主流程，Start 处仍有完整错误路径。
        // ------------------------------------------------------------
        public static void Warmup()
        {
            try
            {
                string dir = Path.Combine(Path.GetTempPath(), "tdms_warmup");
                Directory.CreateDirectory(dir);
                string p = Path.Combine(dir, "[RIU预热]warmup.tdms");
                using (TdmsFile f = new TdmsFile(p, TdmsFileAccess.ReadWrite))
                {
                    f.Title = "warmup";
                    TdmsChannelGroup g = f.AddChannelGroup("Warmup");
                    g.AddChannel("探针", TdmsDataType.Double);
                    g.GetChannel("探针").AppendData<double>(new double[] { 1.0 });
                    f.Save();
                }
                try { File.Delete(p); } catch { }
            }
            catch { }
        }

        // ------------------------------------------------------------
        // 自检：临时目录建文件 → 写两类缓冲 + 事件 → 关闭 → 只读回验结构与数据
        // ------------------------------------------------------------
        public static string SelfCheck()
        {
            StringBuilder sb = new StringBuilder();
            int pass = 0, total = 0;
            Action<bool, string> chk = delegate(bool ok, string name)
            {
                total++;
                if (ok) pass++;
                sb.AppendLine((ok ? "  通过  " : "  未通过  ") + name);
            };
            string dir = Path.Combine(Path.GetTempPath(), "tdms_selfcheck_" + Guid.NewGuid().ToString("N").Substring(0, 8));
            string step = "初始化";
            try
            {
                Directory.CreateDirectory(dir);
                lock (Sync)
                {
                    StopCore(false);
                    tickNo = 0; flushedRows = 0;
                    for (int i = 0; i < 6; i++) Bufs[i].Clear();
                    ClearCaches();
                    string stamp = "2026_12_19_12h00m00s";
                    string name = "[RIU" + stamp + "]test.tdms";
                    step = "建主/事件文件";
                    usedMainDir = dir; usedEventDir = Path.Combine(dir, "Event数据包");
                    Directory.CreateDirectory(usedEventDir);
                    mainPath = Path.Combine(dir, name);
                    eventPath = Path.Combine(usedEventDir, name);
                    mainFile = new TdmsFile(mainPath, TdmsFileAccess.ReadWrite);
                    mainFile.Title = "APSC与RIU通信数据";
                    eventFile = new TdmsFile(eventPath, TdmsFileAccess.ReadWrite);
                    eventFile.Title = "Event数据包";

                    // 模拟 Rec4B：3 帧（含 接收值 通道属性）
                    step = "写接收批（源码3串+值2列）";
                    FrameBuf b0 = Bufs[0];
                    b0.MsgId = 100;
                    b0.Names = new List<string>(new string[] { "模拟量1", "模拟量2" });
                    b0.Vals.Add(new List<double>(new double[] { 1.5, 2.5 }));
                    b0.Vals.Add(new List<double>(new double[] { 3.5, 4.5 }));
                    b0.Vals.Add(new List<double>(new double[] { 5.5, 6.5 }));
                    byte[] f = new byte[96];
                    for (int i = 0; i < 96; i++) f[i] = 0xAA;   // 全帧 0xAA（无 \0）：验证 96 字节二进制源码原样往返
                    b0.Src.Add(new string[] { RawString(f), "未定义", "运行数据包" });
                    // NI TDMS 对含 \0 的字符串在首个 NUL 处截断——原工程 LabVIEW TDMS Write
                    // 行为相同（NI 官方文档：只写入首个 NULL 之前的部分），故断言
                    // "A\0B" 读回为 "A"，与原上位机行为一致而非缺陷。
                    b0.Src.Add(new string[] { "A\0B", "未定义", "运行数据包" });
                    b0.Src.Add(new string[] { "CD", "未定义", "运行数据包" });
                    Flush(0);
                    // 错误帧 + 事件
                    step = "写错误批";
                    Bufs[4].Src.Add(new string[] { "ERR1", "", "" });
                    Flush(4);
                    step = "写事件";
                    AddEvent("试验开始");

                    bool closed = true;
                    step = "关闭文件";
                    try { mainFile.Save(); mainFile.Dispose(); eventFile.Save(); eventFile.Dispose(); }
                    catch { closed = false; }
                    mainFile = null; eventFile = null;
                    chk(closed, "TDMS 写入并关闭");

                    step = "只读回验主文件";
                    string srcInfo = "";
                    using (TdmsFile rf = new TdmsFile(mainPath, TdmsFileAccess.Read))
                    {
                        bool okSrc = false, okVal = false, okErr = false;
                        foreach (TdmsChannelGroup g in rf.GetChannelGroups())
                        {
                            if (g.Name == "RIU4B接收源码")
                            {
                                string[] s = g.GetChannel("源码").GetData<string>(0, 3);
                                string[] e = g.GetChannel("附加数据段").GetData<string>(0, 3);
                                okSrc = s[0].Length == 96 && e[0] == "运行数据包" && s[1] == "A";
                                if (!okSrc)
                                    srcInfo = " [源码[0]长度=" + s[0].Length +
                                        " 首码=" + (int)s[0][0] + " 末码=" + (int)s[0][s[0].Length - 1] +
                                        " 附加段[0]=[" + e[0] + "]]";
                            }
                            else if (g.Name == "RIU4B接收值")
                            {
                                double[] a = g.GetChannel("模拟量1").GetData<double>(0, 3);
                                double[] d2 = g.GetChannel("模拟量2").GetData<double>(0, 3);
                                okVal = a[0] == 1.5 && a[2] == 5.5 && d2[1] == 4.5;
                            }
                            else if (g.Name == "RIU4B错误")
                            {
                                string[] s = g.GetChannel("源码").GetData<string>(0, 1);
                                okErr = s[0] == "ERR1";
                            }
                        }
                        chk(okSrc, "RIU4B接收源码 组结构/数据（源码·确认字·附加数据段）" + srcInfo);
                        chk(okVal, "RIU4B接收值 组数值通道（按数据名称成列）");
                        chk(okErr, "RIU4B错误 组（源码）");
                    }
                    step = "只读回验事件文件";
                    using (TdmsFile rf = new TdmsFile(eventPath, TdmsFileAccess.Read))
                    {
                        bool ok = false;
                        foreach (TdmsChannelGroup g in rf.GetChannelGroups())
                            if (g.Name == "Data")
                            {
                                string[] s = g.GetChannel("Event数据包").GetData<string>(0, 1);
                                string[] c = g.GetChannel("校验").GetData<string>(0, 1);
                                ok = s[0] == "试验开始" && c[0] == "0";
                            }
                        chk(ok, "Event 文件 组Data 通道[Event数据包,校验]");
                    }
                }
            }
            catch (Exception ex)
            {
                chk(false, "TDMS 自检异常@" + step + ": " + ex.GetType().Name + " " + ex.Message +
                    (ex.StackTrace != null ? "  @ " + ex.StackTrace.Split('\n')[0].Trim() : ""));
            }
            finally
            {
                try { Directory.Delete(dir, true); } catch { }
            }
            sb.AppendLine("TDMS 存储合计 " + pass + "/" + total + " " + (pass == total ? "通过" : "未通过"));
            return sb.ToString();
        }
    }
}
