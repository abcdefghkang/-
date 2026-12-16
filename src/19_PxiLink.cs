using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace ProductCtrl
{
    // ============================================================
    // PXI 下位机 TCP 采集通道（原工程 System Config.ini：PXI 192.168.0.201:6001）
    // 消息包结构（自定义，可按下位机实际协议改 MsgHead）：
    //   [0]=0xAA [1]=0x55 [2]=消息类型 [3..4]=数据长度(小端) [5..]=数据 [末]=校验和(累加低8位)
    // 消息类型：1=查询 2=应答 3=DAQ数据 4=日志
    // 本模块只做上位机侧，不改下位机。
    // ============================================================
    public static class PxiLink
    {
        public const byte Head0 = 0xAA;
        public const byte Head1 = 0x55;
        public const byte TypeQuery = 1;
        public const byte TypeAnswer = 2;
        public const byte TypeDaq = 3;
        public const byte TypeLog = 4;

        // ---- 命令层：三张枚举表取自原工程 typedef ----
        // 01.TCP Msg.SysTag.ctl   : 0 Product / 1 DevCtrl / 2 TestManage
        // 01.TCP Msg.CmdType.ctl  : 0 Register … 10 CleanDisk
        // 01.TCP Msg.Status.ctl   : 0 NULL … 4 AO Correct Finish（原文把 Start 拼成 Statrt）
        public enum SysTag { Product = 0, DevCtrl = 1, TestManage = 2 }
        public enum CmdType
        {
            Register = 0, QueryDiskCapacity = 1, QueryBoardHealth = 2, CtrlOut = 3, AcqCycle = 4,
            StartLog = 5, StopLog = 6, AddTag = 7, AICheck = 8, AOCheck = 9, CleanDisk = 10
        }
        public enum MsgStatus
        {
            Null = 0, AICorrectStatrt = 1, AICorrectFinish = 2, AOCorrectStatrt = 3, AOCorrectFinish = 4
        }

        // 命令下发：帧内 [2]=CmdType，载荷 = SysTag / CmdType / Status 各一字节。
        // 注：原工程 03.PackMsg[TCP].vi 还会把 Analog(Dbl[]) / Disperse(TF[]) / SysMath(Dbl[])
        //     一起 Flatten 进帧，并补 CheckNum1/CheckNum2 两个累加和字节；本机无 PXI，
        //     无法核对枚举宽度与对齐方式，故这里只保证命令类型/系统标识/状态码的取值正确，
        //     字节级布局待实机联调时按 PackMsg 逐字段复核。
        public static bool SendCmd(CmdType cmd, SysTag tag, MsgStatus st, out string msg)
        {
            byte[] p = new byte[] { (byte)tag, (byte)cmd, (byte)st };
            return Send((byte)cmd, p, out msg);
        }

        public static string Host = "192.168.0.201";
        public static int Port = 6001;
        public static bool Simulated = true;
        public static bool Connected = false;
        public static string LastError = "";
        public static long RxFrames = 0;
        public static long TxFrames = 0;

        private static TcpClient client;
        private static NetworkStream stream;
        private static readonly object Sync = new object();
        private static readonly List<string> LogBuffer = new List<string>();

        public static bool Connect(out string msg)
        {
            lock (Sync)
            {
                Close();
                try
                {
                    client = new TcpClient();
                    IAsyncResult ar = client.BeginConnect(Host, Port, null, null);
                    if (!ar.AsyncWaitHandle.WaitOne(1500)) throw new TimeoutException("连接超时");
                    client.EndConnect(ar);
                    stream = client.GetStream();
                    Connected = true;
                    Simulated = false;
                    msg = "已连接 PXI " + Host + ":" + Port;
                }
                catch (Exception ex)
                {
                    LastError = ex.Message;
                    Connected = false;
                    Simulated = true;
                    client = null; stream = null;
                    msg = "PXI 连接失败（转模拟）：" + ex.Message;
                }
                App.Log(msg);
                return Connected;
            }
        }

        public static void Close()
        {
            lock (Sync)
            {
                try { if (stream != null) stream.Close(); } catch { }
                try { if (client != null) client.Close(); } catch { }
                stream = null; client = null; Connected = false; Simulated = true;
            }
        }

        public static byte[] BuildFrame(byte type, byte[] payload)
        {
            int n = payload == null ? 0 : payload.Length;
            byte[] f = new byte[5 + n + 1];
            f[0] = Head0; f[1] = Head1; f[2] = type;
            f[3] = (byte)(n & 0xFF); f[4] = (byte)(n >> 8);
            if (n > 0) Array.Copy(payload, 0, f, 5, n);
            int sum = 0;
            for (int i = 0; i < 5 + n; i++) sum += f[i];
            f[5 + n] = (byte)(sum & 0xFF);
            return f;
        }

        public static bool Send(byte type, byte[] payload, out string msg)
        {
            byte[] f = BuildFrame(type, payload);
            if (Simulated) { TxFrames++; msg = "模拟发送 type=" + type + " 长度=" + f.Length; return true; }
            lock (Sync)
            {
                try
                {
                    stream.Write(f, 0, f.Length);
                    TxFrames++;
                    msg = "发送 " + f.Length + " 字节";
                    return true;
                }
                catch (Exception ex) { LastError = ex.Message; msg = "发送失败：" + ex.Message; return false; }
            }
        }

        // 索取一次全量采集（172 路 IO）
        public static bool RequestSample()
        {
            string m;
            return Send(TypeQuery, new byte[] { 1 }, out m);
        }

        // 轮询：真实模式读缓冲解析；模拟模式生成 172 路数据
        public static int Poll(int tick)
        {
            if (Simulated) return SimulateSample(tick);

            int got = 0;
            byte[] buf = new byte[4096];
            int avail;
            try { avail = stream == null ? 0 : stream.DataAvailable ? 1 : 0; }
            catch { avail = 0; }
            if (avail == 0) return 0;
            try
            {
                int n = stream.Read(buf, 0, buf.Length);
                got = Parse(buf, n);
            }
            catch (Exception ex) { LastError = ex.Message; }
            return got;
        }

        // 解析一条或多条消息包
        public static int Parse(byte[] buf, int len)
        {
            int count = 0, i = 0;
            while (i + 6 <= len)
            {
                if (buf[i] != Head0 || buf[i + 1] != Head1) { i++; continue; }
                byte type = buf[i + 2];
                int n = buf[i + 3] | (buf[i + 4] << 8);
                if (i + 5 + n + 1 > len) break;
                int sum = 0;
                for (int k = 0; k < 5 + n; k++) sum += buf[i + k];
                byte expect = (byte)(sum & 0xFF);
                if (expect != buf[i + 5 + n]) { i++; continue; }
                Handle(type, buf, i + 5, n);
                count++;
                RxFrames++;
                i += 5 + n + 1;
            }
            return count;
        }

        private static void Handle(byte type, byte[] buf, int off, int n)
        {
            if (type == TypeLog)
            {
                string s = Encoding.UTF8.GetString(buf, off, n);
                lock (LogBuffer) { LogBuffer.Add(s); if (LogBuffer.Count > 200) LogBuffer.RemoveAt(0); }
                VarBus.Set("PXI.日志", s);
                return;
            }
            if (type == TypeDaq || type == TypeAnswer)
            {
                // 采集数据：按 IO 配置顺序，每路 2 字节（小端 U16）
                List<SignalDef> ai = IoConfig.Ai;
                int k = 0;
                for (int i = 0; i < ai.Count && off + 2 <= off + n; i++)
                {
                    if (off + k + 2 > off + n) break;
                    ushort raw = (ushort)(buf[off + k] | (buf[off + k + 1] << 8));
                    // DAQ 值是 0..65535 计数，换算到 AI 电压量程
                    double volt = ai[i].AiMin + (ai[i].AiMax - ai[i].AiMin) * raw / 65535.0;
                    IoConfig.Publish(ai[i], volt);
                    k += 2;
                }
                VarBus.Set("PXI.采集路数", (double)(k / 2));
            }
        }

        // 模拟 172 路采集：AI 44 路按量程正弦，DI 96 / DO 32 按节拍翻转
        private static int SimulateSample(int tick)
        {
            int n = 0;
            n += IoConfig.Simulate(tick);
            VarBus.Set("PXI.采集路数", (double)IoConfig.Total);
            VarBus.Set("PXI.帧计数", (double)tick);
            return n;
        }

        public static string StatusText()
        {
            if (Simulated) return "PXI 模拟（未连接）";
            return string.Format("PXI {0}:{1} 收{2}帧 发{3}帧", Host, Port, RxFrames, TxFrames);
        }

        public static string[] TakeLog()
        {
            lock (LogBuffer)
            {
                string[] a = LogBuffer.ToArray();
                LogBuffer.Clear();
                return a;
            }
        }
    }
}
