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
        // 原 03.PackMsg[TCP].vi 常量 Head(uint64)=12273975366033730448 = 0xAA55EB90AA55EB90（大端写出）
        public const ulong HeadValue = 0xAA55EB90AA55EB90UL;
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

        // 按原 03.PackMsg[TCP].vi 组帧（已逐字节核对，见 BuildOriginalFrame 注释）：
        //   Head(U64 大端) + Size(U32 大端) + SysTag + CmdType + Data(string 长度+字节) + Parity1 + Parity2
        public static bool SendCmd(CmdType cmd, SysTag tag, MsgStatus st, out string msg)
        {
            return SendOriginal((byte)tag, (byte)cmd, new byte[] { (byte)st }, out msg);
        }

        // 原 03.PackMsg[TCP].vi：
        //   Size = 展平簇(不含 Size/校验)长度 - 8 = 12 + Data 字节数；
        //   Parity1 = 除最后两字节外的逐字节异或；Parity2 = 上述字节累加和的补码（负和）。
        public static byte[] BuildOriginalFrame(byte sysTag, byte cmdType, byte[] data)
        {
            int d = data == null ? 0 : data.Length;
            int n = 20 + d;
            byte[] f = new byte[n];
            ulong head = HeadValue;
            for (int i = 0; i < 8; i++) f[i] = (byte)(head >> (56 - 8 * i));
            uint size = (uint)(12 + d);
            for (int i = 0; i < 4; i++) f[8 + i] = (byte)(size >> (24 - 8 * i));
            f[12] = sysTag;
            f[13] = cmdType;
            uint dl = (uint)d;
            for (int i = 0; i < 4; i++) f[14 + i] = (byte)(dl >> (24 - 8 * i));
            if (d > 0) Array.Copy(data, 0, f, 18, d);
            int xor = 0, sum = 0;
            for (int i = 0; i < n - 2; i++) { xor ^= f[i]; sum += f[i]; }
            f[n - 2] = (byte)xor;
            f[n - 1] = (byte)(-sum);
            return f;
        }

        // 校验原帧：Head/Size/Data 长度/Parity1/Parity2 一致
        public static bool VerifyOriginalFrame(byte[] f)
        {
            if (f == null || f.Length < 20) return false;
            ulong head = 0;
            for (int i = 0; i < 8; i++) head = (head << 8) | f[i];
            if (head != HeadValue) return false;
            uint size = 0;
            for (int i = 0; i < 4; i++) size = (size << 8) | f[8 + i];
            if (size != f.Length - 8) return false;
            uint dl = 0;
            for (int i = 0; i < 4; i++) dl = (dl << 8) | f[14 + i];
            if (18 + dl + 2 != f.Length) return false;
            int xor = 0, sum = 0;
            for (int i = 0; i < f.Length - 2; i++) { xor ^= f[i]; sum += f[i]; }
            return f[f.Length - 2] == (byte)xor && f[f.Length - 1] == (byte)(-sum);
        }

        public static bool SendOriginal(byte sysTag, byte cmdType, byte[] data, out string msg)
        {
            byte[] f = BuildOriginalFrame(sysTag, cmdType, data);
            if (Simulated) { TxFrames++; msg = "模拟发送 SysTag=" + sysTag + " CmdType=" + cmdType + " 帧长=" + f.Length; return true; }
            lock (Sync)
            {
                try
                {
                    stream.Write(f, 0, f.Length);
                    TxFrames++;
                    msg = "发送原协议帧 " + f.Length + " 字节";
                    return true;
                }
                catch (Exception ex) { LastError = ex.Message; msg = "发送失败：" + ex.Message; return false; }
            }
        }

        public static string SelfCheck()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("PXI TCP 组包自检（原 03.PackMsg[TCP].vi）：");
            bool all = true;
            byte[][] cases = {
                BuildOriginalFrame((byte)SysTag.DevCtrl, (byte)CmdType.Register, new byte[] { 0 }),
                BuildOriginalFrame((byte)SysTag.TestManage, (byte)CmdType.AcqCycle, new byte[0]),
                BuildOriginalFrame((byte)SysTag.DevCtrl, (byte)CmdType.AICheck, new byte[] { 1, 2, 3 })
            };
            for (int i = 0; i < cases.Length; i++)
            {
                bool ok = VerifyOriginalFrame(cases[i]);
                if (!ok) all = false;
                sb.AppendLine("  [" + (ok ? "OK" : "FAIL") + "] 帧长=" + cases[i].Length +
                    " 头=" + BitConverter.ToString(cases[i], 0, 8) + " 校验=" +
                    cases[i][cases[i].Length - 2].ToString("X2") + cases[i][cases[i].Length - 1].ToString("X2"));
            }
            sb.AppendLine("PXI TCP 组包合计 " + (all ? "通过" : "未通过"));
            return sb.ToString();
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

        // 索取一次全量采集（172 路 IO）：原 TCP Q&A.vi 用 SysTag=DevCtrl / CmdType=Register
        public static bool RequestSample()
        {
            string m;
            return SendOriginal((byte)SysTag.DevCtrl, (byte)CmdType.Register, new byte[0], out m);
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
                // 原协议帧：8 字节 Head + 4 字节 Size + SysTag/CmdType + Data(string) + 2 校验
                if (i + 20 <= len && buf[i] == 0xAA && buf[i + 1] == 0x55 &&
                    buf[i + 2] == 0xEB && buf[i + 3] == 0x90 && buf[i + 4] == 0xAA &&
                    buf[i + 5] == 0x55 && buf[i + 6] == 0xEB && buf[i + 7] == 0x90)
                {
                    int size = (buf[i + 8] << 24) | (buf[i + 9] << 16) | (buf[i + 10] << 8) | buf[i + 11];
                    if (size < 12 || i + 8 + size > len) break;
                    byte[] one = new byte[8 + size];
                    Array.Copy(buf, i, one, 0, one.Length);
                    if (VerifyOriginalFrame(one))
                    {
                        int dl = (buf[i + 14] << 24) | (buf[i + 15] << 16) | (buf[i + 16] << 8) | buf[i + 17];
                        byte cmd = buf[i + 13];
                        byte frameType = cmd == (byte)CmdType.AcqCycle || cmd == (byte)CmdType.Register
                            ? TypeDaq : TypeAnswer;
                        Handle(frameType, buf, i + 18, Math.Min(dl, len - i - 18));
                        count++; RxFrames++;
                        i += one.Length;
                        continue;
                    }
                }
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
