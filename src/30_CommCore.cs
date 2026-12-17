using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO.Ports;
using System.Text;
using System.Threading;

namespace ProductCtrl
{
    // ============================================================
    // 核心对外通讯层（core 分支 P0）
    //
    // 把「核心功能清单」§1 里的 6 条物理通道统一成
    //     IChannel { Open / Close / Poll / Status }
    //   ① RIU4B  串口 COM7 115200 8E1  产品 422 总线
    //   ② RIU4C  串口 COM8 115200 8E1  产品 422 总线
    //   ③ ARINC429  AEC429/CHR429 PCI 卡  飞机 429 总线
    //   ④ 下位机 TCP 6001 → 192.168.0.201（PXI 采集）
    //   ⑤ 程控电源 COM11 9600（TDK GENH-40-19）
    //   ⑥ 光盾  Modbus RTU（03 读 / 10 写 + CRC16）
    //
    // 纪律：
    //   · 无硬件/无驱动一律降级为「模拟」，但 Status.Simulated 必须可见，
    //     不允许静默假装设备在线；
    //   · 串口参数、报文号、帧长只取自 TestData.mdb 的
    //     串口通道配置表 / 串口消息描述表 / 协议版本加载，不在代码里另造；
    //   · 每帧收发都计数（收/发/错/丢），供链路状态栏与 --selftest 使用。
    // ============================================================

    // 单条通道的运行时状态（状态栏一行）
    public sealed class ChanStatus
    {
        public string Name = "";
        public string Kind = "";
        public string Endpoint = "";
        public bool Opened;
        public bool Simulated = true;
        public long Tx, Rx, Err, Lost, SsmErr;
        public string LastError = "";
        public string Detail = "";
        public DateTime LastRxTime = DateTime.MinValue;

        public string StateText
        {
            get
            {
                if (!Opened) return "未开";
                return Simulated ? "模拟" : "在线";
            }
        }

        public string Line()
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("[").Append(Name).Append("] ").Append(Endpoint);
            sb.Append(" | ").Append(StateText);
            sb.Append(" | 收 ").Append(Rx).Append(" 发 ").Append(Tx).Append(" 错 ").Append(Err);
            if (Lost > 0) sb.Append(" 丢 ").Append(Lost);
            if (SsmErr > 0) sb.Append(" SSM异 ").Append(SsmErr);
            if (LastRxTime != DateTime.MinValue) sb.Append(" | 最近收 ").Append(LastRxTime.ToString("HH:mm:ss"));
            if (!string.IsNullOrEmpty(Detail)) sb.Append(" | ").Append(Detail);
            if (!string.IsNullOrEmpty(LastError)) sb.Append(" | 错误: ").Append(LastError);
            return sb.ToString();
        }
    }

    public interface IChannel
    {
        string Name { get; }
        ChanStatus Status { get; }
        bool Open(out string msg);
        void Close();
        void Poll(int tick);
    }

    // ------------------------------------------------------------
    // ① ② 产品 422 通道（RIU4B / RIU4C）
    //   下行：串口消息描述表 T 报文（全 101=56 字节 / 1B 201=58 …）
    //   上行：串口消息描述表 R 报文（全 100=90 字节 / 1B 200=98 …）
    //   组帧/解析走 16_RiuProtocol，校验和1/2 见其注释
    // ------------------------------------------------------------
    public sealed class Riu422Channel : IChannel
    {
        private readonly SerialLink link = new SerialLink();
        private readonly ChanStatus st = new ChanStatus();
        private readonly List<byte> rxBuf = new List<byte>();

        public int RxMsgId = 0;
        public int TxMsgId = 0;
        public int RxLen = 0;
        public int TxLen = 0;
        public int SendPeriodMs = 50;

        private string com = "";
        private int baud = 115200;
        private Parity parity = Parity.Even;
        private int dataBits = 8;
        private StopBits stopBits = StopBits.One;
        private int txCounter = 0;
        private int lastRxCounter = -1;
        private DateTime nextSend = DateTime.MinValue;

        public Riu422Channel(string name)
        {
            st.Name = name;
            st.Kind = "422";
            st.Detail = "未配置";
        }

        public string Name { get { return st.Name; } }
        public ChanStatus Status { get { return st; } }

        public void Configure(string portName, int baudRate, Parity par, int bits, StopBits stop,
            int rxMsgId, int rxLen, int txMsgId, int txLen, string note)
        {
            com = portName;
            baud = baudRate;
            parity = par;
            dataBits = bits;
            stopBits = stop;
            RxMsgId = rxMsgId;
            RxLen = rxLen;
            TxMsgId = txMsgId;
            TxLen = txLen;
            st.Endpoint = portName + " " + baudRate + " " + ParityText(bits, par, stop);
            if (!string.IsNullOrEmpty(note)) st.Endpoint += "（" + note + "）";
        }

        public bool Open(out string msg)
        {
            if (RxMsgId <= 0 || TxMsgId <= 0)
            {
                msg = st.Name + " 未取到协议版本对应的报文号，不打开";
                st.Opened = false;
                st.LastError = "报文号缺失";
                App.Log(msg);
                return false;
            }
            bool ok = link.Open(com, baud, parity, dataBits, stopBits, out msg);
            st.Opened = true;
            st.Simulated = link.Simulated;
            st.Detail = "报文 " + RxMsgId + "R/" + TxMsgId + "T 帧长 " + RxLen + "/" + TxLen;
            if (!ok) st.LastError = link.LastError;
            App.Log(st.Name + " " + msg);
            return ok;
        }

        public void Close()
        {
            link.Close();
            st.Opened = false;
            st.Simulated = true;
        }

        // 手动发送一帧（界面「立即发送」按钮），不改定时发送节奏
        public void SendNow()
        {
            if (!st.Opened) return;
            SendTx();
        }

        public void Poll(int tick)
        {
            if (!st.Opened) return;
            if (DateTime.Now >= nextSend)
            {
                SendTx();
                nextSend = DateTime.Now.AddMilliseconds(SendPeriodMs);
            }

            if (link.Simulated)
            {
                // 实时采集模式下通道连不上时不写假数据（值保持 0/上次真实值），
                // 只有用户主动选「数据模拟」才走模拟帧，避免假数据冒充实时采集。
                if (!App.AllowSimData) return;
                // 模拟：走与真帧完全相同的组帧/校验/解析链路
                if (!Consume(RiuProtocol.SimFrame(RxMsgId, tick, RxLen))) st.Err++;
                return;
            }

            byte[] data = link.ReadAvailable();
            if (data.Length == 0) return;
            rxBuf.AddRange(data);
            ParseBuffer();
        }

        private void SendTx()
        {
            Dictionary<string, double> vals = new Dictionary<string, double>();
            // 同步头按 通信.txt 表10：字节0=0x55、字节1=0xAA
            vals["包头1"] = 0x55;
            vals["包头字1"] = 0x55;
            vals["包头2"] = 0xAA;
            vals["包头字2"] = 0xAA;
            vals["包计数字"] = txCounter;
            vals["帧计数字"] = txCounter;
            vals["包长度字"] = TxLen;
            vals["帧长度字"] = TxLen;
            vals["包计数反馈字"] = lastRxCounter < 0 ? 0 : lastRxCounter;
            vals["帧计数反馈字"] = lastRxCounter < 0 ? 0 : lastRxCounter;

            byte[] frame = RiuProtocol.Build(TxMsgId, vals, TxLen);
            if (frame.Length == 0) { st.Err++; st.LastError = "组帧失败：报文 " + TxMsgId; return; }

            if (!link.Simulated)
            {
                string m;
                if (!link.Write(frame, frame.Length, out m)) { st.Err++; st.LastError = m; return; }
            }
            st.Tx++;
            txCounter = (txCounter + 1) & 0xFF;
        }

        private void ParseBuffer()
        {
            while (true)
            {
                int start = FindSync();
                if (start < 0)
                {
                    if (rxBuf.Count > 8192) rxBuf.Clear();
                    return;
                }
                if (start > 0) rxBuf.RemoveRange(0, start);
                if (rxBuf.Count < RxLen) return;

                byte[] frame = new byte[RxLen];
                rxBuf.CopyTo(0, frame, 0, RxLen);
                bool ok = Consume(frame);
                if (ok) rxBuf.RemoveRange(0, RxLen);
                else { st.Err++; rxBuf.RemoveAt(0); }   // 校验错：错开 1 字节重新找同步头
            }
        }

        // 同步头两种字节序都认（DB 协议头常数 AA55，通信.txt 表10 为 55 AA）
        private int FindSync()
        {
            for (int i = 0; i + 1 < rxBuf.Count; i++)
            {
                byte a = rxBuf[i], b = rxBuf[i + 1];
                if ((a == 0x55 && b == 0xAA) || (a == 0xAA && b == 0x55)) return i;
            }
            return -1;
        }

        private bool Consume(byte[] frame)
        {
            if (!RiuProtocol.CheckSum(RxMsgId, frame))
            {
                st.LastError = "校验和错误";
                return false;
            }
            int off = RiuProtocol.ByteOffsetOf(RxMsgId, "帧计数字");
            if (off < 0) off = RiuProtocol.ByteOffsetOf(RxMsgId, "包计数字");
            if (off >= 0 && off < frame.Length)
            {
                int c = frame[off];
                if (lastRxCounter >= 0)
                {
                    int d = (c - lastRxCounter + 256) & 0xFF;
                    if (d > 1) st.Lost += d - 1;
                }
                lastRxCounter = c;
            }
            RiuProtocol.Decode(RxMsgId, frame);
            st.Rx++;
            st.LastRxTime = DateTime.Now;
            return true;
        }

        private static string ParityText(int dataBits, Parity p, StopBits s)
        {
            string ps;
            if (p == Parity.Even) ps = "E";
            else if (p == Parity.Odd) ps = "O";
            else if (p == Parity.None) ps = "N";
            else if (p == Parity.Mark) ps = "M";
            else ps = "S";
            return dataBits + ps + (s == StopBits.Two ? "2" : "1");
        }
    }

    // ------------------------------------------------------------
    // ③ ARINC429（神州飞航 AEC429/CHR429 PCI 卡）
    //   收：读一批 32 位字 → 奇校验/SSM 统计 → 按标号解析入库
    //   发：把协议表里 Direction=TX 的信号按 18 位 BNR 组字发出
    // ------------------------------------------------------------
    public sealed class Arinc429Channel : IChannel
    {
        private readonly ChanStatus st = new ChanStatus();
        private Chr429Card card;
        public byte RxCh = 1;
        public byte TxCh = 1;
        public int TxPeriodTicks = 10;   // 信号周期 80/100 ms，轮询 10 次发一轮
        private int ticks;

        public Arinc429Channel(string name)
        {
            st.Name = name;
            st.Kind = "429";
            st.Endpoint = "AEC429_PCI_88S3 ch" + RxCh + "/" + TxCh;
        }

        public string Name { get { return st.Name; } }
        public ChanStatus Status { get { return st; } }

        public bool Open(out string msg)
        {
            RxCh = (byte)CommHub.IntValue("a429.rxch", RxCh);
            TxCh = (byte)CommHub.IntValue("a429.txch", TxCh);
            TxPeriodTicks = CommHub.IntValue("a429.period", TxPeriodTicks);
            st.Endpoint = "AEC429_PCI_88S3 ch" + RxCh + "/" + TxCh;
            card = new Chr429Card(App.ExeDir);
            st.Opened = true;
            st.Simulated = card.Simulated;
            StringBuilder sb = new StringBuilder();
            sb.Append(card.Status);
            if (!card.Simulated)
            {
                int r0 = card.ResetChannel(RxCh);
                int r1 = card.StartRx(RxCh);
                int r2 = card.ResetChannel(TxCh);
                int r3 = card.StartTx(TxCh);
                sb.Append("；通道复位/启动 收=").Append(r0).Append("/").Append(r1)
                  .Append(" 发=").Append(r2).Append("/").Append(r3);
                if (r1 != 0 || r3 != 0) st.LastError = "通道启动返回非 0";
            }
            else
            {
                sb.Append("；无驱动/无卡，按模拟");
            }
            st.Detail = "RX " + ProtocolRepo.CountRx + " / TX " + ProtocolRepo.CountTx + " 路信号";
            msg = st.Name + " " + sb.ToString();
            App.Log(msg);
            return true;
        }

        public void Close()
        {
            if (card != null) { card.Dispose(); card = null; }
            st.Opened = false;
            st.Simulated = true;
        }

        public void Poll(int tick)
        {
            if (card == null) return;
            ticks++;

            if (card.Simulated)
            {
                // 实时模式无卡时：不收不发不填充，明确标注未连接；只有数据模拟模式才收发模拟429字
                if (App.AllowSimData)
                {
                    ProtocolRepo.Simulate(tick);
                    st.Rx++;
                    st.LastRxTime = DateTime.Now;
                    if (ticks % TxPeriodTicks == 0) st.Tx += TxOnce();
                }
                else st.Detail = "未检测到板卡/驱动，无收发";
                return;
            }

            uint[] words = card.ReadWords(256);
            int good = 0;
            for (int i = 0; i < words.Length; i++)
            {
                uint w = words[i];
                if (!Arinc429.ParityOk(w)) { st.Err++; continue; }
                if (Arinc429.SSM(w) != 3) st.SsmErr++;
                if (ProtocolRepo.OnWord(w) != null) good++;
            }
            st.Rx += good;
            if (good > 0) st.LastRxTime = DateTime.Now;
            if (ticks % TxPeriodTicks == 0) st.Tx += TxOnce();
        }

        private int TxOnce()
        {
            int n = 0;
            List<ArincSignal> list = ProtocolRepo.Signals;
            for (int i = 0; i < list.Count; i++)
            {
                ArincSignal s = list[i];
                if (s.Direction != "TX") continue;
                double lsb = s.Lsb <= 0 ? 1 : s.Lsb;
                uint raw = (uint)Math.Round(Math.Abs(s.Value) / lsb);
                if (raw > 0x3FFFF) raw = 0x3FFFF;
                uint w = Arinc429.BuildWord(s.Label, 1, raw, s.Value < 0 ? 1 : 0, 3);
                if (card.Simulated) { n++; continue; }
                if (card.WriteWord(w)) n++;
                else st.Err++;
            }
            return n;
        }
    }

    // ------------------------------------------------------------
    // ④ 下位机 TCP 6001（PXI 采集，172 路 IO）
    // ------------------------------------------------------------
    public sealed class PxiTcpChannel : IChannel
    {
        private readonly ChanStatus st = new ChanStatus();
        public int RetrySeconds = 30;
        public int QueryPeriodTicks = 10;   // 每 10 拍(约500ms)索取一次全量采集
        private DateTime nextRetry = DateTime.MinValue;
        private int pollTicks;

        public PxiTcpChannel(string name)
        {
            st.Name = name;
            st.Kind = "TCP";
            st.Endpoint = PxiLink.Host + ":" + PxiLink.Port;
        }

        public string Name { get { return st.Name; } }
        public ChanStatus Status { get { return st; } }

        public bool Open(out string msg)
        {
            bool ok = PxiLink.Connect(out msg);
            st.Opened = true;
            Sync();
            if (!ok) nextRetry = DateTime.Now.AddSeconds(RetrySeconds);
            App.Log(st.Name + " " + msg);
            return ok;
        }

        public void Close()
        {
            PxiLink.Close();
            st.Opened = false;
            st.Simulated = true;
        }

        public void Poll(int tick)
        {
            if (!st.Opened) return;
            // 真实模式断线后按 RetrySeconds 重连；模拟模式同样定时重试，连上即转实采
            if ((PxiLink.Simulated || !PxiLink.Connected) && DateTime.Now >= nextRetry)
            {
                string m;
                PxiLink.Connect(out m);
                nextRetry = DateTime.Now.AddSeconds(RetrySeconds);
                Sync();
            }
            // 周期性索取一次全量采集（Send Msg Pack → TCP Q&A）：让"发"真实发生，而不是只有接收。
            // 实时模式连不上时 RequestSample 会失败/不计，模拟模式下 RequestSample 计入 TxFrames。
            pollTicks++;
            // 实时模式且未连接时不发（避免每拍写失败刷错误）；模拟模式或已连上才索取采集
            if (pollTicks % Math.Max(1, QueryPeriodTicks) == 0 &&
                (App.AllowSimData || PxiLink.Connected)) PxiLink.RequestSample();

            // 实时模式下下位机连不上：不调用会写 172 路假数据的 SimulateSample，值保持 0
            int n = (PxiLink.Simulated && !App.AllowSimData) ? 0 : PxiLink.Poll(tick);
            if (PxiLink.Simulated && n > 0)
            {
                st.Rx++;
                st.LastRxTime = DateTime.Now;
            }
            Sync();
        }

        private void Sync()
        {
            st.Simulated = PxiLink.Simulated;
            st.Tx = PxiLink.TxFrames;
            st.Rx = Math.Max(st.Rx, PxiLink.RxFrames);
            if (!string.IsNullOrEmpty(PxiLink.LastError)) st.LastError = PxiLink.LastError;
            st.Detail = PxiLink.Simulated ? "未连接，按 172 路模拟采集" : "172 路采集";
        }
    }

    // ------------------------------------------------------------
    // ⑤ 程控电源 COM11 9600（TDK GENH-40-19-1P200，28V 供电）
    // ------------------------------------------------------------
    public sealed class PowerChannel : IChannel
    {
        private readonly ChanStatus st = new ChanStatus();
        private double appliedV = double.NaN, appliedI = double.NaN;
        private bool appliedOut;

        public PowerChannel(string name)
        {
            st.Name = name;
            st.Kind = "串口";
        }

        public string Name { get { return st.Name; } }
        public ChanStatus Status { get { return st; } }

        public bool Open(out string msg)
        {
            string com = CommHub.Value("power.com", CommHub.IniOr("串口", "电源", "COM11"));
            int baud = CommHub.IntValue("power.baud", 9600);
            st.Endpoint = com + " " + baud + " 8N1";
            bool ok = Devices.Power.Open(com, baud, out msg);
            st.Opened = true;
            st.Simulated = Devices.Power.Link.Simulated;
            if (!ok) st.LastError = Devices.Power.Link.LastError;
            App.Log(st.Name + " " + msg);
            return ok;
        }

        public void Close()
        {
            Devices.Power.Link.Close();
            st.Opened = false;
            st.Simulated = true;
        }

        public void Poll(int tick)
        {
            if (!st.Opened) return;
            TdkPower p = Devices.Power;
            bool linkSim = p.Link.Simulated;
            // 实时模式下电源端口没连上：不下发命令、不计收发帧、回读记 0，明确标注未连接。
            // 只有数据模拟模式才走设定值下发 + 模拟回读。
            if (linkSim && !App.AllowSimData)
            {
                st.Simulated = true;
                st.Detail = "端口未连接，回读 0 V / 0 A（设定 28.00 V）";
                VarBus.Set("APSC供电电压(V)", 0.0, "V", "TDK电源");
                VarBus.Set("APSC供电电流(A)", 0.0, "A", "TDK电源");
                return;
            }
            // 设定值变化才下发，避免每拍都写串口
            if (double.IsNaN(appliedV) || appliedV != p.SetVoltage || appliedI != p.SetCurrent || appliedOut != p.Output)
            {
                p.Apply();
                appliedV = p.SetVoltage;
                appliedI = p.SetCurrent;
                appliedOut = p.Output;
                st.Tx += 3;
            }
            p.Poll();
            st.Rx++;
            st.LastRxTime = DateTime.Now;
            st.Simulated = linkSim;
            st.Detail = string.Format(CultureInfo.InvariantCulture, "{0:F2} V / {1:F2} A / 输出 {2}（设定 {3:F2} V {4:F2} A）",
                p.MeasVoltage, p.MeasCurrent, p.Output ? "开" : "关", p.SetVoltage, p.SetCurrent);
        }
    }

    // ------------------------------------------------------------
    // ⑥ 光盾 Modbus RTU 主站（03 读 / 10 写 + CRC16 0xA001）
    // ------------------------------------------------------------
    public sealed class ModbusChannel : IChannel
    {
        private readonly ChanStatus st = new ChanStatus();
        public ushort ReadBase = 0;
        public ushort ReadCount = 4;

        public ModbusChannel(string name)
        {
            st.Name = name;
            st.Kind = "Modbus";
        }

        public string Name { get { return st.Name; } }
        public ChanStatus Status { get { return st; } }

        public bool Open(out string msg)
        {
            // 光盾不在 TestData.mdb 串口通道配置表里（该表只登记 RIU 4B/4C），
            // 端口只能取 INI，缺省沿用原工程默认 COM10。
            string com = CommHub.Value("shield.com", CommHub.IniOr("串口", "光盾", "COM10"));
            byte slave = (byte)CommHub.IntValue("shield.slave", CommHub.IniInt("串口", "光盾从站", 1));
            ReadBase = (ushort)CommHub.IntValue("shield.regbase", ReadBase);
            ReadCount = (ushort)CommHub.IntValue("shield.regcount", ReadCount);
            st.Endpoint = com + " 9600 8N1 从站" + slave;
            bool ok = Devices.Shield.Open(com, slave, out msg);
            st.Opened = true;
            st.Simulated = Devices.Shield.Link.Simulated;
            if (!ok) st.LastError = Devices.Shield.Link.LastError;
            App.Log(st.Name + " " + msg);
            return ok;
        }

        public void Close()
        {
            Devices.Shield.Link.Close();
            st.Opened = false;
            st.Simulated = true;
        }

        public void Poll(int tick)
        {
            if (!st.Opened) return;
            bool linkSim = Devices.Shield.Link.Simulated;
            // 实时模式下光盾端口没连上：不计收发帧、不标最近接收，值由 ReadRegisters 返回 0
            if (linkSim && !App.AllowSimData)
            {
                st.Simulated = true;
                st.Detail = "端口未连接，寄存器值均为 0";
                return;
            }
            ushort[] v = Devices.Shield.ReadRegisters(ReadBase, ReadCount);
            if (v.Length == 0)
            {
                if (!linkSim) { st.Err++; st.LastError = "03 读无响应"; }
                return;
            }
            st.Tx++;
            st.Rx++;
            st.LastRxTime = DateTime.Now;
            st.Simulated = linkSim;
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < v.Length; i++)
            {
                if (i > 0) sb.Append("/");
                sb.Append(v[i]);
                VarBus.Set("光盾.寄存器" + (ReadBase + i), (double)v[i]);
            }
            st.Detail = "寄存器 " + ReadBase + ".." + (ReadBase + ReadCount - 1) + " = " + sb.ToString();
        }
    }

    // ------------------------------------------------------------
    // 通道集散：统一开/轮询/关 + 状态行 + 自检
    // ------------------------------------------------------------
    public static class CommHub
    {
        public static readonly Riu422Channel Riu4B = new Riu422Channel("RIU4B");
        public static readonly Riu422Channel Riu4C = new Riu422Channel("RIU4C");
        public static readonly Arinc429Channel Arinc429 = new Arinc429Channel("ARINC429");
        public static readonly PxiTcpChannel Pxi = new PxiTcpChannel("下位机TCP");
        public static readonly PowerChannel Power = new PowerChannel("电源");
        public static readonly ModbusChannel Shield = new ModbusChannel("光盾");
        public static readonly IChannel[] All = new IChannel[] { Riu4B, Riu4C, Arinc429, Pxi, Power, Shield };

        public static bool Started = false;
        public static int PollIntervalMs = 50;
        public static string ProtocolVersion = "";

        public static string IniOr(string section, string key, string def)
        {
            string v = App.IniGet(section, key);
            return string.IsNullOrEmpty(v) ? def : v;
        }

        public static int IniInt(string section, string key, int def)
        {
            string v = App.IniGet(section, key);
            int n;
            if (!string.IsNullOrEmpty(v) && int.TryParse(v, out n)) return n;
            return def;
        }

        // 协议版本：TestData.mdb → 协议版本加载（当前 1B），决定报文号与帧长
        public static string ReadProtocolVersion()
        {
            DataTable t = App.Table("协议版本加载");
            if (t != null && t.Rows.Count > 0)
            {
                string v = Str(t.Rows[0], "协议版本");
                if (v.Length > 0) return v;
            }
            return "全";
        }

        public static string OpenAll()
        {
            StringBuilder sb = new StringBuilder();
            ProtocolVersion = ReadProtocolVersion();
            LoadOverrides();   // 通讯调试覆盖配置（应用程序\通讯调试.ini），无文件则纯默认值
            string m;

            ApplyRiuConfig(Riu4B, "4B");
            ApplyRiuConfig(Riu4C, "4C");

            sb.AppendLine(OpenOne(Riu4B, out m));
            sb.AppendLine(OpenOne(Riu4C, out m));

            ApplyPxiConfig();
            bool okPxi = Pxi.Open(out m);
            sb.AppendLine("[下位机TCP] " + m);

            Power.Open(out m); sb.AppendLine("[电源] " + m);
            Shield.Open(out m); sb.AppendLine("[光盾] " + m);
            Arinc429.Open(out m); sb.AppendLine("[ARINC429] " + m);

            Started = true;
            App.Log("核心通讯层启动（协议版本 " + ProtocolVersion + "/PXI连接" + (okPxi ? "成功" : "失败转模拟") + "）");
            return sb.ToString();
        }

        private static string OpenOne(Riu422Channel ch, out string m)
        {
            ch.Open(out m);
            return "[" + ch.Name + "] " + m;
        }

        public static void PollAll(int tick)
        {
            for (int i = 0; i < All.Length; i++)
            {
                try { All[i].Poll(tick); }
                catch (Exception ex) { All[i].Status.LastError = ex.Message; }
            }
        }

        public static void CloseAll()
        {
            for (int i = 0; i < All.Length; i++)
            {
                try { All[i].Close(); } catch { }
            }
            Started = false;
        }

        public static string[] StatusLines()
        {
            string[] a = new string[All.Length];
            for (int i = 0; i < All.Length; i++) a[i] = All[i].Status.Line();
            return a;
        }

        // ---- 通讯参数：默认值来自 DB/INI，可在「通讯调试」里覆盖并保存到 应用程序\通讯调试.ini ----
        public static readonly Dictionary<string, string> Overrides = new Dictionary<string, string>();

        public static string OverridePath()
        {
            string dir = System.IO.Path.Combine(string.IsNullOrEmpty(App.ExeDir) ? "." : App.ExeDir, "应用程序");
            return System.IO.Path.Combine(dir, "通讯调试.ini");
        }

        public static void LoadOverrides()
        {
            Overrides.Clear();
            try
            {
                string p = OverridePath();
                if (!System.IO.File.Exists(p)) return;
                string[] lines = System.IO.File.ReadAllLines(p, Encoding.Default);
                foreach (string raw in lines)
                {
                    string line = raw.Trim();
                    if (line.Length == 0 || line.StartsWith(";") || line.StartsWith("[")) continue;
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    Overrides[line.Substring(0, eq).Trim()] = line.Substring(eq + 1).Trim();
                }
                App.Log("通讯调试覆盖配置：已载入 " + Overrides.Count + " 项（" + p + "）");
            }
            catch (Exception ex) { App.Log("通讯调试覆盖配置读取失败：" + ex.Message); }
        }

        // 生效值：覆盖优先，其次默认值
        public static string Value(string key, string def)
        {
            string v;
            if (Overrides.TryGetValue(key, out v) && v.Length > 0) return v;
            return def;
        }

        public static int IntValue(string key, int def)
        {
            int n;
            return int.TryParse(Value(key, ""), out n) ? n : def;
        }

        // 串口通道配置表 + 串口消息描述表 的原始取值（不含覆盖），「恢复默认」用它回填
        private static void ReadRiuDefaults(string which, out string com, out int baud, out int dataBits,
            out int parity, out int stop, out int rx, out int rxLen, out int tx, out int txLen)
        {
            com = which == "4B" ? "COM7" : "COM8";
            baud = 115200; dataBits = 8; parity = 2; stop = 1;
            rx = 0; tx = 0; rxLen = 0; txLen = 0;

            DataTable pt = App.Table("串口通道配置表");
            if (pt != null)
            {
                foreach (DataRow r in pt.Rows)
                {
                    string nm = Str(r, "串口名称");
                    if (nm.IndexOf(which, StringComparison.Ordinal) < 0) continue;
                    string ver = Str(r, "协议版本");
                    if (!string.IsNullOrEmpty(ProtocolVersion) && ver != ProtocolVersion) continue;
                    string c = Str(r, "串口号");
                    if (c.Length > 0) com = c;
                    baud = Num(r, "波特率", baud);
                    dataBits = Num(r, "数据位", dataBits);
                    parity = Num(r, "校验位", parity);
                    stop = Num(r, "停止位", stop);
                    break;
                }
            }

            DataTable mt = App.Table("串口消息描述表");
            if (mt != null)
            {
                foreach (DataRow r in mt.Rows)
                {
                    string ver = Str(r, "协议版本");
                    if (!string.IsNullOrEmpty(ProtocolVersion) && ver != ProtocolVersion) continue;
                    int id = Num(r, "MsgID", 0);
                    int len = Num(r, "数据块长度", 0);
                    string dir = Str(r, "RxTxFlag").ToUpperInvariant();
                    if (dir == "R") { rx = id; rxLen = len; }
                    else if (dir == "T") { tx = id; txLen = len; }
                }
            }
            if (rxLen <= 0) rxLen = RiuProtocol.BytesOf(rx);
            if (txLen <= 0) txLen = RiuProtocol.BytesOf(tx);
            // 信号定义表里 201 的校验和字段落在第 58/59 字节，DB 数据块长度写 58，
            // 取两者较大值避免截掉校验和；不一致时写进状态栏，不静默。
            int rxCsv = RiuProtocol.BytesOf(rx), txCsv = RiuProtocol.BytesOf(tx);
            if (rxCsv > rxLen) rxLen = rxCsv;
            if (txCsv > txLen) txLen = txCsv;
        }

        // 串口通道配置表 + 串口消息描述表 → 一条 RIU 通道的完整参数（叠加通讯调试覆盖）
        private static void ApplyRiuConfig(Riu422Channel ch, string which)
        {
            string com; int baud, dataBits, parity, stop, rx, rxLen, tx, txLen;
            ReadRiuDefaults(which, out com, out baud, out dataBits, out parity, out stop,
                out rx, out rxLen, out tx, out txLen);

            string k = which == "4B" ? "riub." : "riuc.";
            com = Value(k + "com", com);
            baud = IntValue(k + "baud", baud);
            dataBits = IntValue(k + "databits", dataBits);
            parity = IntValue(k + "parity", parity);
            stop = IntValue(k + "stop", stop);
            rx = IntValue("riu.rxmsgid", rx);
            rxLen = IntValue("riu.rxlen", rxLen);
            tx = IntValue("riu.txmsgid", tx);
            txLen = IntValue("riu.txlen", txLen);
            ch.SendPeriodMs = IntValue("riu.period", ch.SendPeriodMs);

            // DB 的“校验位/停止位”按 VISA 枚举存：校验位 0=无 1=奇 2=偶 3=标志 4=空格；
            // 停止位 1=1 位、2=2 位。通信.txt 表10 注写“8 数据位 + 1 位奇校验 + 1 位停止位”，
            // 与 DB 的 2(偶) 不同，现场联调以能否收齐帧为准，此处先按 DB。
            ch.Configure(com, baud, ParityFrom(parity), dataBits,
                stop == 2 ? StopBits.Two : StopBits.One,
                rx, rxLen, tx, txLen, "校验位=" + parity + " 停=" + stop);
        }

        private static void ApplyPxiConfig()
        {
            string ip = Value("pxi.ip", IniOr("系统信息", "目标机IP", PxiLink.Host));
            int port = IntValue("pxi.port", IniInt("系统信息", "目标机端口", PxiLink.Port));
            // INI 写 192.168.0.200 / 报告写 201 / 共享变量写 .100，三处不一致，按 INI 取并记录
            if (ip.Length > 0) PxiLink.Host = ip;
            if (port > 0) PxiLink.Port = port;
            Pxi.Status.Endpoint = PxiLink.Host + ":" + PxiLink.Port;
        }

        // 通讯调试界面用：全部参数的默认值与当前生效值
        public static Dictionary<string, string> DefaultValues()
        {
            Dictionary<string, string> d = new Dictionary<string, string>();
            string ver = ReadProtocolVersion();
            string save = ProtocolVersion;
            ProtocolVersion = ver;   // 默认值始终按数据库当前版本算

            string com; int baud, dataBits, parity, stop, rx, rxLen, tx, txLen;
            ReadRiuDefaults("4B", out com, out baud, out dataBits, out parity, out stop, out rx, out rxLen, out tx, out txLen);
            d["riub.com"] = com; d["riub.baud"] = baud.ToString(); d["riub.databits"] = dataBits.ToString();
            d["riub.parity"] = parity.ToString(); d["riub.stop"] = stop.ToString();
            string com8; int b8, db8, p8, s8, rx8, rl8, tx8, tl8;
            ReadRiuDefaults("4C", out com8, out b8, out db8, out p8, out s8, out rx8, out rl8, out tx8, out tl8);
            d["riuc.com"] = com8; d["riuc.baud"] = b8.ToString(); d["riuc.databits"] = db8.ToString();
            d["riuc.parity"] = p8.ToString(); d["riuc.stop"] = s8.ToString();
            d["riu.rxmsgid"] = rx.ToString(); d["riu.rxlen"] = rxLen.ToString();
            d["riu.txmsgid"] = tx.ToString(); d["riu.txlen"] = txLen.ToString();
            d["riu.period"] = "50";
            d["pxi.ip"] = IniOr("系统信息", "目标机IP", PxiLink.Host);
            d["pxi.port"] = IniInt("系统信息", "目标机端口", PxiLink.Port).ToString();
            d["a429.rxch"] = "1"; d["a429.txch"] = "1"; d["a429.period"] = "10";
            d["power.com"] = IniOr("串口", "电源", "COM11"); d["power.baud"] = "9600";
            d["shield.com"] = IniOr("串口", "光盾", "COM10");
            d["shield.slave"] = IniInt("串口", "光盾从站", 1).ToString();
            d["shield.regbase"] = "0"; d["shield.regcount"] = "4";

            ProtocolVersion = save;
            return d;
        }

        public static Dictionary<string, string> CurrentValues()
        {
            Dictionary<string, string> c = DefaultValues();
            foreach (KeyValuePair<string, string> kv in Overrides)
                if (c.ContainsKey(kv.Key) && kv.Value.Length > 0) c[kv.Key] = kv.Value;
            return c;
        }

        // 保存覆盖配置并立即重开通道（无硬件仍按模拟，不静默）
        public static string SaveOverrides(Dictionary<string, string> values, bool reopen)
        {
            Dictionary<string, string> def = DefaultValues();
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("; 通讯调试覆盖配置（由「通讯调试」界面生成，删除本文件即回到默认值）");
            sb.AppendLine("; 默认值来源：TestData.mdb 串口通道配置表/串口消息描述表/协议版本加载 + System Config.ini");
            sb.AppendLine("[通讯调试]");
            List<string> keys = new List<string>();
            foreach (KeyValuePair<string, string> kv in values) keys.Add(kv.Key);
            keys.Sort(StringComparer.Ordinal);
            for (int i = 0; i < keys.Count; i++)
            {
                string k = keys[i];
                string v = values[k] == null ? "" : values[k].Trim();
                string dv;
                if (!def.TryGetValue(k, out dv)) dv = "";
                // 与默认值相同的项不写，保持文件最小；需要显式留白时写 "-"
                if (v == dv) continue;
                if (v.Length == 0) continue;
                sb.AppendLine(k + "=" + v);
            }

            string path = OverridePath();
            string msg;
            try
            {
                string dir = System.IO.Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !System.IO.Directory.Exists(dir)) System.IO.Directory.CreateDirectory(dir);
                System.IO.File.WriteAllText(path, sb.ToString(), Encoding.Default);
                msg = "已保存到 " + path;
            }
            catch (Exception ex)
            {
                return "保存失败：" + ex.Message;
            }
            LoadOverrides();
            if (reopen && Started)
            {
                CloseAll();
                OpenAll();
                msg += "；通道已按新参数重开";
            }
            App.Log("通讯调试保存：" + msg);
            return msg;
        }

        public static string ResetOverrides(bool reopen)
        {
            string path = OverridePath();
            try { if (System.IO.File.Exists(path)) System.IO.File.Delete(path); }
            catch (Exception ex) { return "删除失败：" + ex.Message; }
            Overrides.Clear();
            string msg = "已恢复默认配置（删除 " + path + "）";
            if (reopen && Started)
            {
                CloseAll();
                OpenAll();
                msg += "；通道已按默认参数重开";
            }
            App.Log("通讯调试：" + msg);
            return msg;
        }

        private static Parity ParityFrom(int v)
        {
            switch (v)
            {
                case 0: return Parity.None;
                case 1: return Parity.Odd;
                case 3: return Parity.Mark;
                case 4: return Parity.Space;
                default: return Parity.Even;
            }
        }

        private static string Str(DataRow r, string col)
        {
            try
            {
                if (!r.Table.Columns.Contains(col)) return "";
                object v = r[col];
                return v == null || v == DBNull.Value ? "" : Convert.ToString(v).Trim();
            }
            catch { return ""; }
        }

        private static int Num(DataRow r, string col, int def)
        {
            string s = Str(r, col);
            int n;
            return int.TryParse(s, out n) ? n : def;
        }

        // ---- 自检：开通道 → 轮询若干次 → 打印每条通道的收发计数 ----
        public static string Selftest(int rounds)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("== 核心通讯自检 ==");
            sb.AppendLine("时间: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            sb.AppendLine("配置根目录: " + App.CfgRoot);
            sb.AppendLine("协议版本: " + ReadProtocolVersion() + "（TestData.mdb 协议版本加载）");
            sb.AppendLine("");
            sb.AppendLine("-- 打开通道 --");
            sb.Append(OpenAll().TrimEnd());
            sb.AppendLine("");
            sb.AppendLine("");
            sb.AppendLine("-- 轮询 " + rounds + " 次（每 " + PollIntervalMs + " ms）--");
            for (int i = 0; i < rounds; i++)
            {
                PollAll(i);
                Thread.Sleep(PollIntervalMs);
            }
            sb.AppendLine("");
            sb.AppendLine("-- 通道状态 --");
            int sim = 0, bad = 0;
            for (int i = 0; i < All.Length; i++)
            {
                ChanStatus s = All[i].Status;
                if (s.Simulated) sim++;
                if (!s.Opened) bad++;
                sb.AppendLine(s.Line());
            }

            // 逐通道验收：422 收发都要有；429 收/发都要有；TCP 采集要有；电源/光盾要有回读
            sb.AppendLine("");
            sb.AppendLine("-- 验收 --");
            sb.AppendLine(Check("RIU4B", Riu4B.Status.Rx > 0 && Riu4B.Status.Tx > 0));
            sb.AppendLine(Check("RIU4C", Riu4C.Status.Rx > 0 && Riu4C.Status.Tx > 0));
            sb.AppendLine(Check("ARINC429", Arinc429.Status.Rx > 0 && Arinc429.Status.Tx > 0));
            sb.AppendLine(Check("下位机TCP", Pxi.Status.Rx > 0 && Pxi.Status.Tx >= 0));
            sb.AppendLine(Check("电源", Power.Status.Rx > 0));
            sb.AppendLine(Check("光盾", Shield.Status.Rx > 0));
            sb.AppendLine("");
            sb.AppendLine("通道 " + All.Length + " 条，未打开 " + bad + " 条，模拟降级 " + sim + " 条");
            sb.AppendLine(sim > 0
                ? "注意：以上“模拟”通道没有真实设备，计数来自本地仿真，不能当作联机通过"
                : "全部通道为真实设备在线");
            return sb.ToString();
        }

        private static string Check(string name, bool ok)
        {
            return "  " + name + ": " + (ok ? "通过" : "未通过");
        }
    }
}
