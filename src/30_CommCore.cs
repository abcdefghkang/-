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
    // 把原工程全部对外通讯链路统一成
    //     IChannel { Open / Close / Poll / Status }
    //   ① RIU4B  串口 COM7 115200 8E1  产品 422 总线
    //   ② RIU4C  串口 COM8 115200 8E1  产品 422 总线
    //   ③ ARINC429  AEC429D6 (AEC429_PCI_88S3, 4收×8发) 飞机 429 总线
    //   ④ 下位机 TCP 6001 → 192.168.0.200（原 System Config.ini [系统信息] 目标机IP）
    //   ⑤ 程控电源 COM11 9600（TDK GENH-40-19，GEN Addr=6 + $HH 校验）
    //   ⑥ 光盾  Modbus RTU（COM10 38400 8N1，03 读 / 10 写 + CRC16）
    //   ⑦ 起动电机变频器 COM13 115200 8E1（Modbus 03/06，6 路回读）
    //   ⑧ NI 共享变量 PSP / 进程内镜像（16 个变量，25/26 共享变量层）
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
        public bool Fault;          // 打开/配置阶段抛异常
        public bool Failed;         // 初始化采集失败或采集异常：本路停止采集，等手动重连
        public long Tx, Rx, Err, Lost, SsmErr;
        public string LastError = "";
        public string Detail = "";
        public DateTime LastRxTime = DateTime.MinValue;

        public string StateText
        {
            get
            {
                if (Failed) return "通讯失败";
                if (Fault) return "异常";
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
        // 最近一帧收发原始报文（16 进制串）：供数据记录落盘（原工程 TDMS 的「接收源码/发送源码」通道）
        public string LastRxHex = "";
        public string LastTxHex = "";

        // 逐帧捕获（TDMS 存储，对应原工程 Rec4B/Rec4C/SaveSend4B/SaveSend4C/Error4B/Error4C 缓存）：
        // 收/发/校验错帧原始字节，由 TdmsStore 周期取走；上限自保护（超出丢最旧）
        public readonly List<byte[]> RxFrameLog = new List<byte[]>();
        public readonly List<byte[]> TxFrameLog = new List<byte[]>();
        public readonly List<byte[]> ErrFrameLog = new List<byte[]>();
        private const int FrameLogCap = 4000;

        private void LogFrame(List<byte[]> list, byte[] frame)
        {
            lock (list)
            {
                if (list.Count >= FrameLogCap) list.RemoveAt(0);
                list.Add((byte[])frame.Clone());
            }
        }

        // 取走全部已捕获帧（TDMS 批量落盘用）
        public int DrainFrames(List<byte[]> list, List<byte[]> into)
        {
            lock (list)
            {
                for (int i = 0; i < list.Count; i++) into.Add(list[i]);
                int n = list.Count;
                list.Clear();
                return n;
            }
        }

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
            // 日期/时间字段自动取系统时间（同原 LabVIEW 01_Obtain Date And Time 下发链）
            RiuProtocol.FillDateTime(TxMsgId, frame);
            LastTxHex = HexOf(frame);
            LogFrame(TxFrameLog, frame);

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
                LogFrame(ErrFrameLog, frame);   // 原工程 Error4B/4C 缓存：错帧源码也进 TDMS
                return false;
            }
            LastRxHex = HexOf(frame);
            LogFrame(RxFrameLog, frame);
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

        private static string HexOf(byte[] b)
        {
            StringBuilder sb = new StringBuilder(b.Length * 2);
            for (int i = 0; i < b.Length; i++) sb.Append(b[i].ToString("X2"));
            return sb.ToString();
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
    //   本软件=飞机侧/EICU：发 RX 类字（飞机→APU ECU，数据来自人工/系统时间/采集转发，
    //   按 429 位定义组字）；收 TX 类字（APU ECU→飞机回传）按标号解码写入信号表。
    // ------------------------------------------------------------
    public sealed class Arinc429Channel : IChannel
    {
        private readonly ChanStatus st = new ChanStatus();
        private Chr429Card card;
        public byte RxCh = 1;
        public byte TxCh = 1;
        public byte RxChannelCount = 4;      // Init429_88.vi：4 个接收通道
        public byte TxChannelCount = 8;      // Init429_88.vi：8 个发送通道
        public int TxPeriodTicks = 10;   // 信号周期 80/100 ms，轮询 10 次发一轮
        private int ticks;

        public Arinc429Channel(string name)
        {
            st.Name = name;
            st.Kind = "429";
            st.Endpoint = "AEC429D6 收1-" + RxChannelCount + "/发1-" + TxChannelCount;
        }

        public string Name { get { return st.Name; } }
        public ChanStatus Status { get { return st; } }

        public bool Open(out string msg)
        {
            RxCh = (byte)CommHub.IntValue("a429.rxch", RxCh);
            TxCh = (byte)CommHub.IntValue("a429.txch", TxCh);
            RxChannelCount = (byte)CommHub.IntValue("a429.rxcount", RxChannelCount);
            TxChannelCount = (byte)CommHub.IntValue("a429.txcount", TxChannelCount);
            TxPeriodTicks = CommHub.IntValue("a429.period", TxPeriodTicks);
            st.Endpoint = "AEC429D6 收1-" + RxChannelCount + "/发1-" + TxChannelCount;
            bool oldLink = Old429.IsActive;
            card = new Chr429Card(App.ExeDir, oldLink ? (byte)Old429State.Inputs.CardId : (byte)0);
            st.Opened = true;
            st.Simulated = card.Simulated;
            StringBuilder sb = new StringBuilder();
            sb.Append(card.Status).Append("（").Append(card.DriverName).Append("）");
            if (!card.Simulated)
            {
                int bad = 0;
                for (byte ch = 1; ch <= RxChannelCount; ch++)
                    if (card.ResetChannel((byte)(ch - 1)) != 0 || card.StartRx((byte)(ch - 1)) != 0) bad++;
                for (byte ch = 1; ch <= TxChannelCount; ch++)
                    if (card.ResetChannel((byte)(ch - 1)) != 0 || card.StartTx((byte)(ch - 1)) != 0) bad++;
                sb.Append("；通道复位/启动异常 ").Append(bad);
                if (bad > 0) st.LastError = "通道启动返回非 0（" + bad + "）";
            }
            else
            {
                sb.Append("；无驱动/无卡，按模拟");
            }
            // 老 429-88 绑定板卡 SN/工作状态（429_88_Main 顶部 SN、工作状态灯）
            Old429State.BindCard(card.CardSN, card.Simulated, App.AllowSimData);
            if (oldLink)
            {
                st.Detail = "老版 429-88：飞机→APU 发送 10 字（48/49/51/52/55/56/57/58/59/60）"
                    + " / APU 回传接收 182 行（72~97 模拟量、144~148/184~191 状态位、224~227 版本序列号）"
                    + "；发送通道 " + (Math.Min(7, Math.Max(0, Old429State.Inputs.TxChannel)) + 1)
                    + " / 接收通道 " + (Math.Min(3, Math.Max(0, Old429State.Inputs.RxChannel)) + 1);
            }
            else
            {
                st.Detail = "飞机侧下发 RX " + ProtocolRepo.ActiveCountRx + " 字 / 回传接收 TX " + ProtocolRepo.ActiveCountTx + " 字" +
                    (ProtocolRepo.ActiveProtocol.Length > 0
                        ? "（当前协议 " + ProtocolRepo.ActiveProtocol + "）"
                        : "（当前老协议，429 新协议未激活）");
            }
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
            bool oldLink = Old429.IsActive;

            if (card.Simulated)
            {
                // 实时模式无卡时：不收不发不填充，明确标注未连接；只有数据模拟模式才收发模拟429字
                if (App.AllowSimData)
                {
                    if (oldLink)
                    {
                        // 老 429-88：造 APU 回传字（DataHander 182 行）并组 10 个发送字
                        Old429State.Simulate(tick);
                        st.Rx++;
                        st.LastRxTime = DateTime.Now;
                        if (ticks % TxPeriodTicks == 0) st.Tx += TxOnce();
                    }
                    else
                    {
                        // 回传方向（TX=APU ECU→飞机）：仿真 ECU 回传字并解析
                        ProtocolRepo.Simulate(tick);
                        st.Rx++;
                        st.LastRxTime = DateTime.Now;
                        if (ticks % TxPeriodTicks == 0) st.Tx += TxOnce();
                    }
                }
                else
                {
                    if (oldLink) Old429State.WorkStatus = false;
                    st.Detail = "未检测到板卡/驱动，无收发";
                }
                return;
            }

            if (oldLink)
            {
                // 老 429-88：Recv429_88 读「接受通道」（0 起）→ 429 DataHander 整批解析；
                // Trans429_88 写「发送通道」（0 起）10 字（48/49/51/52/55/56/57/58/59/60）
                int rxIdx = Math.Min(Math.Max(0, Old429State.Inputs.RxChannel), Math.Max(0, RxChannelCount - 1));
                uint[] words = card.ReadWords(256, (byte)rxIdx);
                if (words.Length > 0)
                {
                    Old429State.DecodeBatch(words);
                    st.Rx += words.Length;
                    st.LastRxTime = DateTime.Now;
                }
                if (ticks % TxPeriodTicks == 0) st.Tx += TxOnce();
                return;
            }

            // 正常（软件=飞机侧/EICU）：接收通道读到的 429 字是 ECU 回传的 TX 类字，按 TX 解码
            int good = 0;
            for (byte ch = 1; ch <= RxChannelCount; ch++)
            {
                uint[] words = card.ReadWords(256, (byte)(ch - 1));
                for (int i = 0; i < words.Length; i++)
                {
                    uint w = words[i];
                    if (!Arinc429.ParityOk(w)) { st.Err++; continue; }
                    if (Arinc429.SSM(w) != 3) st.SsmErr++;
                    if (ProtocolRepo.OnWord(w) != null) good++;
                }
            }
            st.Rx += good;
            if (good > 0) st.LastRxTime = DateTime.Now;
            if (ticks % TxPeriodTicks == 0) st.Tx += TxOnce();
        }

        // 界面「发送」按钮 / 429 下发面板「立即下发」：同步把当前飞机侧数据组字写卡。
        public bool SendNow(out int n, out bool simulated, out string msg)
        {
            n = 0; simulated = true; msg = "";
            if (card == null) { msg = "429 通道未打开"; return false; }
            simulated = card.Simulated;
            n = TxOnce();
            st.Tx += n;
            if (simulated && !App.AllowSimData) msg = "板卡/驱动为模拟，仅按协议组字未写硬件";
            return n > 0;
        }

        // 飞机侧下发（RX=飞机/EICU→APU ECU）：按当前激活协议的 RX 类信号，
        // 由「飞机侧数据仓」（人工填写 / 系统时间自动 / 采集转发）取值，
        // 严格按位定义表组 32 位字（标号/SDI/位域/符号位/SSM/奇校验）后写发送通道。
        // 方向以原工程为准：429_88_Main 的「飞机发送给APU的数据」即本软件发出；
        // 原 Trans429_88 用选定的一个发送通道（a429.txch），这里同样按该通道写。
        private int TxOnce()
        {
            int n = 0;
            if (Old429.IsActive)
            {
                // 老 429-88：429 DataSender.vi 组 10 字 → Trans429_88 写发送通道（0 起）
                uint[] oldWords = Old429State.BuildTxWords();
                byte oldCh = (byte)Math.Min(Math.Max(0, Old429State.Inputs.TxChannel), Math.Max(0, TxChannelCount - 1));
                for (int k = 0; k < oldWords.Length; k++)
                {
                    if (card == null || card.Simulated) { n++; continue; }
                    if (card.WriteWord(oldWords[k], oldCh)) n++;
                    else st.Err++;
                }
                return n;
            }
            List<ArincSignal> list = ProtocolRepo.ActiveSignals;
            DateTime now = DateTime.Now;
            byte ch = (byte)((TxCh > 0 ? TxCh : 1) - 1);
            for (int i = 0; i < list.Count; i++)
            {
                ArincSignal s = list[i];
                if (s.Direction != "RX") continue;
                ArincEncoded e = ArincCodec.Encode(s, now);
                if (e.Word == 0) continue;
                s.RawWord = e.Word;
                s.Value = e.Value;
                s.SSM = e.Ssm;
                s.ParityOk = Arinc429.ParityOk(e.Word);
                s.Version++;
                s.UpdateTime = now;
                VarBus.Set("429_RX_" + s.LabelOct, s.Value, s.Unit, "飞机侧下发·" + e.Source);
                if (!string.IsNullOrEmpty(s.Name)) VarBus.Set(s.Name, s.Value, s.Unit, "429:" + s.LabelOct);
                if (card == null || card.Simulated) { n++; continue; }
                if (card.WriteWord(e.Word, ch)) n++;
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
        public int QueryPeriodTicks = 10;   // 每 10 拍(约500ms)索取一次全量采集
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
            if (!st.Opened || st.Fault || st.Failed) return;
            // 初始化失败/断线后不自动重连：由通讯界面「重新开始连接并正常通讯」按钮触发。
            // 周期性索取一次全量采集（Send Msg Pack → TCP Q&A）：让"发"真实发生，而不是只有接收。
            // 实时模式连不上时 RequestSample 会失败/不计，模拟模式下 RequestSample 计入 TxFrames。
            pollTicks++;
            // 实时模式且未连接时不发（避免每拍写失败刷错误）；模拟模式或已连上才索取采集
            if (pollTicks % Math.Max(1, QueryPeriodTicks) == 0 &&
                (App.AllowSimData || PxiLink.Connected)) PxiLink.RequestSample();

            // 原 TCP Send(The).vi「Writing」状态：CmdType=3(CtrlOut) 把 AO/DO 全量下发下位机
            // （下位机由 采集控制.vi → DO批量输出.vi 写 PXI-6515 的 DO 通道）。
            MonitorDo.TickCtrlOut(App.AllowSimData || PxiLink.Connected);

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
            // 缺省端口/波特率/GEN 地址取 accdb [01 串口配置] 的「程控电源」行（改库即生效）
            string pDefCom = AccdbConfig.Com3("程控电源", "APSC电源控制", "COM11");
            int pDefBaud = AccdbConfig.Baud3("程控电源", "APSC电源控制", "COM11", 9600);
            int pDefAddr = AccdbConfig.GenAddr3("程控电源", "APSC电源控制", "COM11", 6);
            string com = CommHub.Value("power.com", CommHub.IniOr("串口", "电源", pDefCom));
            int baud = CommHub.IntValue("power.baud", pDefBaud);
            Devices.Power.Addr = CommHub.IntValue("power.addr", pDefAddr);
            st.Endpoint = com + " " + baud + " 8N1 GEN Addr=" + Devices.Power.Addr;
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
            // 光盾不在 TestData.mdb 串口通道配置表里（该表只登记 RIU 4B/4C）；
            // 缺省取 accdb [01 串口配置]（PORT4：COM10 38400 8N1），INI [串口] 显式项仍优先。
            string sDefCom = AccdbConfig.Com3("光盾", "PORT4", "COM10");
            int sDefBaud = AccdbConfig.Baud3("光盾", "PORT4", "COM10", 38400);
            string com = CommHub.Value("shield.com", CommHub.IniOr("串口", "光盾", sDefCom));
            int baud = CommHub.IntValue("shield.baud", sDefBaud);
            byte slave = (byte)CommHub.IntValue("shield.slave", CommHub.IniInt("串口", "光盾从站", 1));
            ReadBase = (ushort)CommHub.IntValue("shield.regbase", ReadBase);
            ReadCount = (ushort)CommHub.IntValue("shield.regcount", ReadCount);
            st.Endpoint = com + " " + baud + " 8N1 从站" + slave;
            bool ok = Devices.Shield.Open(com, baud, slave, out msg);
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

        // 原 产品参数监控.vi「左/右 ATS 力矩马达控制电流（mA）」Value Change 事件：
        // 数值×100 → 光盾控制组包.vi（0x10 写寄存器 1）→ VISA Write（COM10）
        public bool WriteCurrent(double ma, string source, out string msg)
        {
            bool ok = Devices.Shield.WriteCurrent(ma, source, out msg);
            if (ok) st.Tx++;
            double scaled = ma * LightShield.CurrentScale;
            if (scaled < 0) scaled = 0;
            if (scaled > 65535) scaled = 65535;
            ushort raw = (ushort)Math.Round(scaled, MidpointRounding.AwayFromZero);
            st.Detail = "写入 " + source + " " + ma.ToString("0.00", CultureInfo.InvariantCulture) +
                " mA → 寄存器 1 = " + raw + "；" + Devices.Shield.LastWriteStatus;
            VarBus.Set("光盾.写入值(mA)", ma, "mA", "光盾写");
            VarBus.Set("光盾.写入源", source ?? "", null, "光盾写");
            VarBus.Set("光盾.寄存器1", (double)raw, null, "光盾写");
            VarBus.Set("光盾.写入帧", Devices.Shield.LastWriteFrame, null, "光盾写");
            VarBus.Set("光盾.写入状态", Devices.Shield.LastWriteStatus, null, "光盾写");
            App.Log("光盾写入 " + source + " " + ma.ToString("0.00", CultureInfo.InvariantCulture) + " mA：" + msg);
            return ok;
        }
    }

    // ------------------------------------------------------------
    // ⑦ 起动电机变频器（COM13 115200 8E1，Modbus 03 读 6 量 / 06 写）
    //    原 起动电机串口_LV2.vi + 起动电机数据解析.vi + 01_串口配置.csv PORT7
    // ------------------------------------------------------------
    public sealed class StarterMotorChannel : IChannel
    {
        private readonly ChanStatus st = new ChanStatus();
        private bool lastStarting;      // 原 起动电机启停控制.vi 的 APU起动中 边沿
        private bool lastSpeedHigh;     // 原 VI 的 TPU转速 >= 55 边沿（Boolean Crossing PtByPt）
        public StarterMotorChannel(string name)
        {
            st.Name = name;
            st.Kind = "Modbus";
            st.Endpoint = "COM13 115200 8E1 从站1";
        }

        public string Name { get { return st.Name; } }
        public ChanStatus Status { get { return st; } }

        public bool Open(out string msg)
        {
            // 缺省取 accdb [01 串口配置]（PORT7：COM13 115200 8E1），INI 显式项优先
            string mDefCom = AccdbConfig.Com3("电机", "PORT7", "COM13");
            int mDefBaud = AccdbConfig.Baud3("电机", "PORT7", "COM13", 115200);
            string com = CommHub.Value("motor.com", CommHub.IniOr("串口", "电机", mDefCom));
            int baud = CommHub.IntValue("motor.baud", mDefBaud);
            int parity = CommHub.IntValue("motor.parity", 2);
            int stop = CommHub.IntValue("motor.stop", 1);
            Devices.Motor.Slave = (byte)CommHub.IntValue("motor.slave", 1);
            st.Endpoint = com + " " + baud + " " + (parity == 2 ? "8E" : (parity == 1 ? "8O" : "8N")) +
                stop + " 从站" + Devices.Motor.Slave;
            bool ok = Devices.Motor.Open(com, baud, CommHub.ParityOf(parity), 8,
                stop == 2 ? StopBits.Two : StopBits.One, out msg);
            st.Opened = true;
            st.Simulated = Devices.Motor.Link.Simulated;
            if (!ok) st.LastError = Devices.Motor.Link.LastError;
            App.Log(st.Name + " " + msg);
            return ok;
        }

        public void Close()
        {
            Devices.Motor.Link.Close();
            st.Opened = false;
            st.Simulated = true;
        }

        public void Poll(int tick)
        {
            if (!st.Opened) return;
            bool linkSim = Devices.Motor.Link.Simulated;
            // 实时模式端口未连接：不计收发、回读 0，不用模拟值冒充；模拟模式才填充
            if (linkSim && !App.AllowSimData)
            {
                st.Simulated = true;
                st.Detail = "端口未连接，回读 0";
                VarBus.Set("起动电机.实际转速", 0.0);
                return;
            }
            // 原 起动电机控制.vi → 起动电机启停控制.vi：APU起动中 上升沿或转速上穿 55 → 写 0x6000=1；
            // 下降沿或下穿 55 → 写 0x6000=5，并置「电机数据存储标志」
            bool starting;
            VarBus.TryGetBool("APU起动中", out starting);
            double rpm;
            if (!VarBus.TryGetDouble("APU转速", out rpm) && !VarBus.TryGetDouble("APU转速1", out rpm)) rpm = 0;
            bool high = rpm >= 55;
            bool rise = (starting && !lastStarting) || (high && !lastSpeedHigh);
            bool fall = (!starting && lastStarting) || (!high && lastSpeedHigh);
            if (rise || fall)
            {
                string m;
                bool ok = Devices.Motor.WriteControl(rise ? StarterMotor.CtrlStart : StarterMotor.CtrlStop,
                    "起动电机启停控制", out m);
                if (ok) st.Tx++;
                VarBus.Set("电机数据存储标志", rise);
                App.Log("起动电机启停控制：" + m);
            }
            lastStarting = starting;
            lastSpeedHigh = high;

            Devices.Motor.Poll();
            if (!linkSim)
            {
                st.Tx++;
                if (Devices.Motor.LastError.Length > 0) { st.Err++; st.LastError = Devices.Motor.LastError; }
                else { st.Rx++; st.LastRxTime = DateTime.Now; }
            }
            else { st.Rx++; st.Tx++; st.LastRxTime = DateTime.Now; }
            st.Simulated = linkSim;
            ushort[] r = Devices.Motor.Registers;
            st.Detail = string.Format(CultureInfo.InvariantCulture,
                "运行频率 {0:F2}Hz 设定 {1:F2}Hz 母线 {2:F1}V 电流 {3:F1}A 电压 {4:F1}V 转速 {5}；最近写帧 {6}",
                r[0] / 10.0, r[1] / 10.0, r[2] / 10.0, r[3] / 100.0, r[4] / 1.0, r[5] * 10.0,
                Devices.Motor.LastWriteFrame);
        }
    }

    // ------------------------------------------------------------
    // ⑧ NI 共享变量（psp://192.168.0.200/共享变量/…，16 个变量）
    //    PSP/DataSocket 不可用时降级为进程内镜像，并在状态/自检中明示
    // ------------------------------------------------------------
    public sealed class SharedVarChannel : IChannel
    {
        private readonly ChanStatus st = new ChanStatus();
        public SharedVarChannel(string name)
        {
            st.Name = name;
            st.Kind = "PSP";
            st.Endpoint = "psp://" + SharedVars.Host + "/共享变量";
        }

        public string Name { get { return st.Name; } }
        public ChanStatus Status { get { return st; } }

        public bool Open(out string msg)
        {
            SharedVars.Host = CommHub.Value("sv.host", SharedVars.Host);
            bool initialized = SharedVars.Init(true);
            st.Opened = true;
            st.Simulated = !SharedVars.Connected || SharedVars.TransportName == "进程内";
            st.Endpoint = "psp://" + SharedVars.Host + "/共享变量";
            st.Detail = "传输 " + SharedVars.TransportName + "，变量 " + SharedVars.Defs.Count + " 个";
            string e = SharedVars.LastError;
            if (st.Simulated && !string.IsNullOrEmpty(e)) st.LastError = e;
            msg = st.Name + " " + st.Detail + (st.Simulated ? "（PSP 不可用，进程内镜像）" : "（PSP 已连接）");
            App.Log(msg);
            return initialized;
        }

        public void Close()
        {
            SharedVars.Close();
            st.Opened = false;
            st.Simulated = true;
        }

        public void Poll(int tick)
        {
            if (!st.Opened) return;
            st.Simulated = !SharedVars.Connected || SharedVars.TransportName == "进程内";
            if (!st.Simulated || App.AllowSimData)
            {
                st.Tx++;
                st.Rx++;
                st.LastRxTime = DateTime.Now;
                st.Detail = "传输 " + SharedVars.TransportName + "，变量 " + SharedVars.Defs.Count + " 个";
            }
            else st.Detail = "PSP 未连接，进程内镜像（无外部收发）";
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
        public static readonly StarterMotorChannel Motor = new StarterMotorChannel("起动电机");
        public static readonly SharedVarChannel SharedVar = new SharedVarChannel("共享变量");
        public static readonly IChannel[] All = new IChannel[] {
            Riu4B, Riu4C, Arinc429, Pxi, Power, Shield, Motor, SharedVar };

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

        // 当前协议版本的界面显示名称（与原工程 6 个版本按钮一一对应）。
        // 供主界面「协议版本」框在实时/仿真两种模式下统一显示，绝不再出现
        // 与协议无关的 "2019 / 2034" 或空值 0.00。
        public static string ProtocolVersionDisplayName()
        {
            try
            {
                // 当前生效的是新协议（2019/2034）时直接显示新协议版本名
                if (ProtocolState.IsNew && ProtocolState.NewName.Length > 0) return ProtocolState.NewName;
                string key = ProtocolVersion;
                if (string.IsNullOrEmpty(key)) key = ReadProtocolVersion();
                VersionRule vr = VersionRules.ByKey(key);
                if (vr != null && !string.IsNullOrEmpty(vr.Name)) return vr.Name;
                if (!string.IsNullOrEmpty(key)) return key;
            }
            catch { }
            return "全";
        }

        // 切换协议版本：对应原工程「电子控制器协议版本选择.vi」——
        // 该 VI 执行 UPDATE [协议版本加载表] SET 协议版本 = 'xx'，再 SELECT 刷新，
        // 并由共享变量通知 RIU状态_MainVI / 429_88_Main 等按新版本重载。
        // 这里写回主库 + 同步内存表 + 更新静态字段，随后由调用方 BeginReconnect 按新版本重取报文号/帧长。
        public static bool SetProtocolVersion(string ver, out string msg)
        {
            msg = "";
            if (string.IsNullOrEmpty(ver)) { msg = "协议版本为空，未切换"; return false; }
            string db = App.MdbPath;
            if (string.IsNullOrEmpty(db) || !System.IO.File.Exists(db))
            {
                // 配置根主库缺失时，退到协议库副本（工程内 TestData.mdb 同样含 协议版本加载 表）
                db = App.ProtocolMdbPath;
            }
            try
            {
                string conn = "Provider=Microsoft.ACE.OLEDB.12.0;Data Source=" + db + ";Persist Security Info=False;";
                using (System.Data.OleDb.OleDbConnection c = new System.Data.OleDb.OleDbConnection(conn))
                {
                    c.Open();
                    using (System.Data.OleDb.OleDbCommand q = new System.Data.OleDb.OleDbCommand(
                        "UPDATE [协议版本加载] SET [协议版本] = ?", c))
                    {
                        q.Parameters.AddWithValue("p1", ver);
                        int n = q.ExecuteNonQuery();
                        if (n <= 0) { msg = "版本表未更新（库：" + db + "）"; return false; }
                    }
                }
                // 同步内存表，使当前进程立刻一致（重启后从库读到同一值）
                DataTable t = App.Table("协议版本加载");
                if (t == null)
                {
                    t = new DataTable("协议版本加载");
                    t.Columns.Add("协议版本");
                    t.Rows.Add(ver);
                    App.Tables["协议版本加载"] = t;
                }
                else
                {
                    if (t.Rows.Count == 0) t.Rows.Add(ver);
                    else t.Rows[0]["协议版本"] = ver;
                    t.AcceptChanges();
                }
                ProtocolVersion = ver;
                msg = "协议版本已切换为 " + ver + "（写入 " + System.IO.Path.GetFileName(db) + "）";
                App.Log(msg);
                return true;
            }
            catch (Exception ex)
            {
                msg = "协议版本写入失败：" + ex.Message;
                App.Log(msg);
                return false;
            }
        }

        public static volatile bool Opening = false;
        public static string LastInitReport = "";   // 最近一次初始化采集报告
        public static DateTime LastInitTime = DateTime.MinValue;

        private static string MarkFault(IChannel ch, Exception ex)
        {
            ch.Status.Opened = false;
            ch.Status.Simulated = true;
            ch.Status.Fault = true;
            ch.Status.Failed = true;
            ch.Status.LastError = ex.Message;
            App.CrashLog("通道 " + ch.Name + " 打开异常", ex);
            return "打开异常（已停止本路采集，其余链路不受影响）：" + ex.Message;
        }

        // 逐通道打开：实时模式下该路未真正连上即判「通讯失败」并停止该路采集，
        // 其余链路照常初始化与采集；数据模拟模式不依赖硬件，不判失败。
        private static string SafeOpen(IChannel ch)
        {
            ch.Status.Fault = false;
            ch.Status.Failed = false;
            string m = "";
            bool ok = false;
            try { ok = ch.Open(out m); }
            catch (Exception ex) { return "[" + ch.Name + "] " + MarkFault(ch, ex); }

            bool initFailed = !App.SimulateMode &&
                (!ok || ch.Status.Simulated || !ch.Status.Opened || ch.Status.Fault);
            if (initFailed)
            {
                ch.Status.Failed = true;
                ch.Status.Fault = false;
                ch.Status.Opened = false;
                if (string.IsNullOrEmpty(ch.Status.LastError))
                    ch.Status.LastError = string.IsNullOrEmpty(m) ? "初始化未连上" : m;
                m = m + "；通讯失败，本路停止采集（可在通讯界面点「重新开始连接并正常通讯」）";
                App.Log("[" + ch.Name + "] " + m);
            }
            return "[" + ch.Name + "] " + m;
        }

        public static string OpenAll()
        {
            StringBuilder sb = new StringBuilder();
            try { ProtocolVersion = ReadProtocolVersion(); }
            catch (Exception ex) { ProtocolVersion = "全"; App.Log("读取协议版本异常：" + ex.Message); }
            try { LoadOverrides(); }   // 通讯调试覆盖配置（应用程序\通讯调试.ini），无文件则纯默认值
            catch (Exception ex) { App.Log("载入通讯覆盖配置异常：" + ex.Message); }

            try { ApplyRiuConfig(Riu4B, "4B"); }
            catch (Exception ex) { Riu4B.Status.Fault = true; Riu4B.Status.Failed = true; Riu4B.Status.LastError = "配置异常：" + ex.Message; }
            try { ApplyRiuConfig(Riu4C, "4C"); }
            catch (Exception ex) { Riu4C.Status.Fault = true; Riu4C.Status.Failed = true; Riu4C.Status.LastError = "配置异常：" + ex.Message; }

            sb.AppendLine(SafeOpen(Riu4B));
            sb.AppendLine(SafeOpen(Riu4C));

            try { ApplyPxiConfig(); }
            catch (Exception ex) { Pxi.Status.Fault = true; Pxi.Status.Failed = true; Pxi.Status.LastError = "配置异常：" + ex.Message; }
            sb.AppendLine(SafeOpen(Pxi));

            sb.AppendLine(SafeOpen(Power));
            sb.AppendLine(SafeOpen(Shield));
            sb.AppendLine(SafeOpen(Motor));
            sb.AppendLine(SafeOpen(SharedVar));
            sb.AppendLine(SafeOpen(Arinc429));

            LastInitReport = sb.ToString();
            LastInitTime = DateTime.Now;
            Started = true;
            App.Log("初始化采集完成（协议版本 " + ProtocolVersion + "，通讯失败 " + FailedCount + "/" + All.Length + " 路）");
            return LastInitReport;
        }

        // 后台启动全部通道：调用方（UI 线程）不等待任何串口/网络/板卡阻塞
        public static void BeginOpenAll(Action<string> completed)
        {
            Opening = true;
            Thread th = new Thread(delegate()
            {
                string report = "";
                try
                {
                    CloseAll();
                    report = OpenAll();
                }
                catch (Exception ex)
                {
                    report = "通讯启动异常：" + ex.Message;
                    LastInitReport = report;
                    App.CrashLog("通讯启动异常", ex);
                    for (int i = 0; i < All.Length; i++)
                    {
                        All[i].Status.Opened = false;
                        All[i].Status.Simulated = true;
                        All[i].Status.Fault = false;
                        All[i].Status.Failed = true;
                        All[i].Status.LastError = "通讯启动中断：" + ex.Message;
                    }
                }
                finally { Opening = false; }
                if (completed != null) { try { completed(report); } catch { } }
            });
            th.IsBackground = true;
            th.Name = "CommOpen";
            th.Start();
        }

        // 通讯界面「重新开始连接并正常通讯」：在后台重开所有通道，不阻塞 UI。
        // 后台采集循环已在跑时走同一条线程的重启标志，避免与 PollAll 竞争。
        private static volatile bool restartPending;
        private static Action<string> restartCallback;

        public static void BeginReconnect(Action<string> completed)
        {
            Opening = true;
            if (acqThread != null && acqThread.IsAlive)
            {
                restartCallback = completed;
                restartPending = true;
            }
            else
            {
                BeginOpenAll(completed);
            }
        }

        public static string RunRestart()
        {
            Opening = true;
            string report = "";
            try
            {
                CloseAll();
                report = OpenAll();
            }
            catch (Exception ex)
            {
                report = "重新连接异常：" + ex.Message;
                LastInitReport = report;
                LastInitTime = DateTime.Now;
                App.CrashLog("重新连接异常", ex);
                for (int i = 0; i < All.Length; i++)
                {
                    All[i].Status.Opened = false;
                    All[i].Status.Simulated = true;
                    All[i].Status.Failed = true;
                    All[i].Status.LastError = report;
                }
            }
            finally { Opening = false; }
            return report;
        }

        public static int FailedCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < All.Length; i++)
                    if (All[i].Status.Failed || All[i].Status.Fault) n++;
                return n;
            }
        }

        // 失败链路摘要：通讯界面据此显示「通讯失败」及每路原因
        public static string FailedSummary()
        {
            List<string> parts = new List<string>();
            for (int i = 0; i < All.Length; i++)
            {
                ChanStatus s = All[i].Status;
                if (s.Failed || s.Fault)
                {
                    string e = string.IsNullOrEmpty(s.LastError) ? "未连上" : s.LastError;
                    parts.Add(s.Name + "（" + e + "）");
                }
            }
            return string.Join("；", parts.ToArray());
        }

        public static string InitStateText()
        {
            if (Opening) return "连接中…（后台，界面不卡顿）";
            if (!Started && LastInitTime == DateTime.MinValue)
                return "尚未初始化采集（请点「重新开始连接并正常通讯」）";
            int n = FailedCount;
            if (n > 0) return "通讯失败：" + n + "/" + All.Length + " 路已停止采集";
            if (App.SimulateMode) return "数据模拟（" + All.Length + " 路，不依赖硬件）";
            int online = 0;
            for (int i = 0; i < All.Length; i++) if (All[i].Status.Opened && !All[i].Status.Simulated) online++;
            return "通讯正常：在线 " + online + "/" + All.Length;
        }

        // ---- 统一后台采集循环：所有界面共用一条采集线程，UI 线程不碰通讯 ----
        private static readonly object acqLock = new object();
        private static Thread acqThread;
        private static volatile bool acqRunning;
        private static int acqUsers;

        public static void StartBackground()
        {
            lock (acqLock)
            {
                acqUsers++;
                if (acqThread != null && acqThread.IsAlive) return;
                // 先装载纯配置（只读数据库/INI，不碰硬件），保证首屏报文号/帧长正确
                try { ProtocolVersion = ReadProtocolVersion(); }
                catch { ProtocolVersion = "全"; }
                try { LoadOverrides(); } catch { }
                try { ApplyRiuConfig(Riu4B, "4B"); ApplyRiuConfig(Riu4C, "4C"); ApplyPxiConfig(); }
                catch (Exception ex) { App.CrashLog("通讯配置读取异常", ex); }
                acqRunning = true;
                acqThread = new Thread(delegate()
                {
                    RunRestart();
                    int k = 0;
                    while (acqRunning)
                    {
                        try
                        {
                            if (restartPending)
                            {
                                restartPending = false;
                                string report = RunRestart();
                                Opening = false;
                                Action<string> cb = restartCallback;
                                restartCallback = null;
                                if (cb != null) { try { cb(report); } catch { } }
                                continue;
                            }
                            k++;
                            PollAll(k);
                            // 50ms 一拍：每 4 拍(200ms)跑一次仿真，每 20 拍(1s)轮询一次设备
                            if (App.SimulateMode && k % 4 == 0)
                            {
                                SimEngine.Tick(k, 0.2);
                                ProtocolRepo.Simulate(k);
                                RiuProtocol.Simulate(k);
                                PxiLink.Poll(k);
                                if (k % 20 == 0) Devices.Poll();
                            }
                        }
                        catch (Exception ex)
                        {
                            if (k % 20 == 1) App.CrashLog("通讯采集循环异常", ex);
                        }
                        Thread.Sleep(PollIntervalMs);
                    }
                    try { CloseAll(); } catch { }
                });
                acqThread.IsBackground = true;
                acqThread.Name = "CommAcq";
                acqThread.Start();
            }
        }

        public static void StopBackground()
        {
            lock (acqLock)
            {
                acqUsers--;
                if (acqUsers <= 0) { acqUsers = 0; acqRunning = false; }
            }
        }

        // 逐路采集：初始化失败或采集抛异常的路停止本路采集，其余路照常轮询
        public static void PollAll(int tick)
        {
            if (Opening) return;   // 重连/初始化期间不采集，避免与 CloseAll/OpenAll 竞争
            for (int i = 0; i < All.Length; i++)
            {
                IChannel ch = All[i];
                ChanStatus s = ch.Status;
                if (s.Failed || s.Fault || !s.Opened) continue;
                try { ch.Poll(tick); }
                catch (Exception ex)
                {
                    s.Failed = true;
                    s.Fault = false;
                    s.Opened = false;
                    s.LastError = "采集异常（已停止本路）：" + ex.Message;
                    App.CrashLog("通道 " + ch.Name + " 采集异常", ex);
                }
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

            // 原工程 accdb [01 串口配置] 的 RIU4B / RIU4C 行为准（改库即生效）
            AccSerial aser = AccdbConfig.FindSerial3(which == "4B" ? "RIU4B" : "RIU4C",
                which == "4B" ? "4B" : "4C", which == "4B" ? "COM7" : "COM8");
            if (aser != null)
            {
                if (aser.Com.Length > 0) com = aser.Com;
                if (aser.Baud > 0) baud = aser.Baud;
                if (aser.DataBits > 0) dataBits = aser.DataBits;
                if (aser.Parity >= 0) parity = aser.Parity;
                if (aser.StopBits > 0) stop = aser.StopBits;
            }

            // 收发报文号/帧长优先来自用户可编辑的「协议版本规则表」（按当前版本键匹配），
            // 这样在 Access 里改表名/规则重启即生效；规则表不可用或该版本无规则时回退主库「串口消息描述表」。
            VersionRule vr = VersionRules.ByKey(ProtocolVersion);
            if (vr != null && vr.RxMsgId > 0 && vr.TxMsgId > 0)
            {
                rx = vr.RxMsgId; rxLen = vr.RxLen;
                tx = vr.TxMsgId; txLen = vr.TxLen;
            }
            else
            {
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

        // VISA 校验位枚举：0=无 1=奇 2=偶 3=标志 4=空格
        public static Parity ParityOf(int v)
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

        private static void ApplyPxiConfig()
        {
            // 以运行时载入的 System Config.ini [系统信息] 为准（目标机IP=192.168.0.200，端口 6001），
            // 与 01_Init.cs / 交付说明口径一致；PC 侧 产品System Config.ini [The PXI] 为 192.168.0.201，
            // 仅作 [系统信息] 缺失时的兜底，现场联调可用 pxi.ip 覆盖。
            string ip = Value("pxi.ip", IniOr("系统信息", "目标机IP",
                IniOr("The PXI", "目标机IP", PxiLink.Host)));
            int port = IntValue("pxi.port", IniInt("系统信息", "目标机端口",
                IniInt("The PXI", "目标机端口", PxiLink.Port)));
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
            d["a429.rxcount"] = "4"; d["a429.txcount"] = "8";
            d["power.com"] = IniOr("串口", "电源", AccdbConfig.Com3("程控电源", "APSC电源控制", "COM11"));
            d["power.baud"] = AccdbConfig.Baud3("程控电源", "APSC电源控制", "COM11", 9600).ToString();
            d["power.addr"] = AccdbConfig.GenAddr3("程控电源", "APSC电源控制", "COM11", 6).ToString();
            d["shield.com"] = IniOr("串口", "光盾", AccdbConfig.Com3("光盾", "PORT4", "COM10"));
            d["shield.baud"] = AccdbConfig.Baud3("光盾", "PORT4", "COM10", 38400).ToString();
            d["shield.slave"] = IniInt("串口", "光盾从站", 1).ToString();
            d["shield.regbase"] = "0"; d["shield.regcount"] = "4";
            d["motor.com"] = IniOr("串口", "电机", AccdbConfig.Com3("电机", "PORT7", "COM13"));
            d["motor.baud"] = AccdbConfig.Baud3("电机", "PORT7", "COM13", 115200).ToString();
            d["motor.parity"] = "2"; d["motor.stop"] = "1"; d["motor.slave"] = "1";
            d["sv.host"] = SharedVars.Host;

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
            sb.AppendLine("初始化结果: " + InitStateText());
            if (FailedCount > 0) sb.AppendLine("失败链路: " + FailedSummary());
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

            // 逐通道验收：所有 8 条链路逐条列明，模拟降级时标注不计联机通过
            sb.AppendLine("");
            sb.AppendLine("-- 验收 --");
            sb.AppendLine(Check("RIU4B", !Riu4B.Status.Simulated && Riu4B.Status.Rx > 0 && Riu4B.Status.Tx > 0));
            sb.AppendLine(Check("RIU4C", !Riu4C.Status.Simulated && Riu4C.Status.Rx > 0 && Riu4C.Status.Tx > 0));
            sb.AppendLine(Check("ARINC429", !Arinc429.Status.Simulated && Arinc429.Status.Rx > 0 && Arinc429.Status.Tx > 0));
            sb.AppendLine(Check("下位机TCP", !Pxi.Status.Simulated && Pxi.Status.Rx > 0));
            sb.AppendLine(Check("电源", !Power.Status.Simulated && Power.Status.Rx > 0));
            sb.AppendLine(Check("光盾", !Shield.Status.Simulated && Shield.Status.Rx > 0));
            sb.AppendLine(Check("起动电机", !Motor.Status.Simulated && Motor.Status.Rx > 0));
            sb.AppendLine(Check("共享变量", !SharedVar.Status.Simulated));
            sb.AppendLine("");
            sb.AppendLine("通道 " + All.Length + " 条，未打开 " + bad + " 条，模拟降级 " + sim + " 条");
            sb.AppendLine(sim > 0
                ? "注意：以上“模拟”通道没有真实设备，计数来自本地仿真，不能当作联机通过"
                : "全部通道为真实设备在线");
            sb.AppendLine("");
            sb.AppendLine("-- 429 协议编解码自检（飞机侧下发 RX / 回传 TX）--");
            try
            {
                if (!ProtocolRepo.Loaded) { string pm; ProtocolRepo.Load(out pm); }
                sb.Append(ProtocolRepo.SelfCheck());
            }
            catch (Exception ex429)
            {
                sb.AppendLine("429 自检异常: " + ex429.Message);
            }
            sb.AppendLine("");
            sb.AppendLine("-- 老版 429-88 协议自检（原 429_88_Main / DataSender / GenNumber / DataHander / ParseASCII）--");
            try
            {
                sb.Append(Old429.SelfCheck());
            }
            catch (Exception exOld429)
            {
                sb.AppendLine("老版 429-88 自检异常: " + exOld429.Message);
            }
            sb.AppendLine("");
            sb.AppendLine("-- 光盾 Modbus 组包自检（原 光盾控制组包.vi / CRC(16).vi）--");
            try
            {
                sb.Append(LightShield.SelfCheck());
            }
            catch (Exception exShield)
            {
                sb.AppendLine("光盾组包自检异常: " + exShield.Message);
            }
            sb.AppendLine("");
            sb.AppendLine("-- 起动电机 Modbus 帧自检（原 起动电机启停控制 / 数据解析）--");
            try
            {
                sb.Append(StarterMotor.SelfCheck());
            }
            catch (Exception exMotor)
            {
                sb.AppendLine("起动电机帧自检异常: " + exMotor.Message);
            }
            sb.AppendLine("");
            sb.AppendLine("-- PXI TCP 组包自检（原 03.PackMsg[TCP].vi）--");
            try
            {
                sb.Append(PxiLink.SelfCheck());
            }
            catch (Exception exPxi)
            {
                sb.AppendLine("PXI TCP 组包自检异常: " + exPxi.Message);
            }
            sb.AppendLine("");
            try
            {
                sb.Append(ApscPowerFlow.SelfCheck());
            }
            catch (Exception exPwr)
            {
                sb.AppendLine("APSC 电源流程自检异常: " + exPwr.Message);
            }
            sb.AppendLine("");
            try
            {
                sb.Append(MonitorDo.SelfCheck());
            }
            catch (Exception exMon)
            {
                sb.AppendLine("产品参数监控 DO 下发自检异常: " + exMon.Message);
            }
            sb.AppendLine("");
            sb.AppendLine("-- TDMS 存储自检（原 01_Create TDMS file / 02_SaveData / 06_SaveEventData 结构）--");
            try
            {
                sb.Append(TdmsStore.SelfCheck());
            }
            catch (Exception exTdms)
            {
                sb.AppendLine("TDMS 存储自检异常: " + exTdms.Message);
            }
            return sb.ToString();
        }

        private static string Check(string name, bool ok)
        {
            return "  " + name + ": " + (ok ? "通过" : "未通过");
        }
    }
}
