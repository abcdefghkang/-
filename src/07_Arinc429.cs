using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace ProductCtrl
{
    // ============================================================
    // CHR429 板卡驱动封装（神州飞航 CHR32XXX 系列）
    // 来源：硬件驱动和协议\CHR32XXX\Labview\VIs\CHR429.dll
    // 函数签名从 LabVIEW CLFN 节点内嵌的 C 原型提取（41 个）
    // 所有函数为 __stdcall，与 LabVIEW "stdcall(WINAPI)" 一致
    // ============================================================
    public static class Chr429Native
    {
        public const string Dll = "CHR429.dll";

        // ---- 设备 ----
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int CHR429_OpenDev(out IntPtr hCard, byte devId);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int CHR429_OpenDevEx(out IntPtr hCard, byte busNo, byte devNo, byte funcNo);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int CHR429_CloseDev(IntPtr hCard);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int CHR429_ResetDev(IntPtr hCard);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int CHR429_GetDevParInfo(IntPtr hCard, IntPtr pstParinfo);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int CHR429_GetDevBusInfo(IntPtr hCard, IntPtr pstBusinfo);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int CHR429_GetDevSn(IntPtr hCard, IntPtr sn, IntPtr len);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int CHR429_GetCoreSN(IntPtr hCard, IntPtr sn);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int CHR429_EnableTimeStamp(IntPtr hCard, int enabled);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int CHR429_SetWorkMode(IntPtr hCard, byte mode);

        // ---- 通道通用 ----
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int CHR429_Channel_Dir(IntPtr hCard, byte channel, byte dir);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int CHR429_Channel_Mode(IntPtr hCard, byte channel, byte mode);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int CHR429_Channel_Reset(IntPtr hCard, byte channel);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int CHR429_Channel_SetWordFormat(IntPtr hCard, byte channel, byte wordFormat);

        // ---- 接收 ----
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int CHR429_Rx_Channel_Init(IntPtr hCard, byte channel, IntPtr pstInit);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int CHR429_Rx_Channel_InitEx(IntPtr hCard, byte channel, IntPtr pstInitEx);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int CHR429_Rx_Channel_Start(IntPtr hCard, byte channel);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int CHR429_Rx_Channel_Stop(IntPtr hCard, byte channel);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int CHR429_Rx_Channel_Read(IntPtr hCard, byte channel,
            [Out] uint[] pBuffer, uint length, out uint pReturned);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int CHR429_Rx_Channel_FIFOCount(IntPtr hCard, byte channel, out uint count);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int CHR429_Rx_Channel_FIFOState(IntPtr hCard, byte channel, out uint state);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int CHR429_Rx_Channel_ClearFIFO(IntPtr hCard, byte channel);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int CHR429_Rx_Channel_AddFilter(IntPtr hCard, byte channel, byte sd, byte label, int enabled);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int CHR429_Rx_Channel_EnableFilter(IntPtr hCard, byte channel, int enabled);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int CHR429_Rx_Channel_AddTimeStamp(IntPtr hCard, byte channel, byte enabled);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int CHR429_Rx_Channel_SetInt(IntPtr hCard, byte channel, int enabled, ushort depth);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int CHR429_Rx_Channel_CreateEvent(IntPtr hCard, out IntPtr hEvent);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int CHR429_Rx_Channel_CloseEvent(IntPtr hCard, IntPtr hEvent);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern uint CHR429_Rx_Channel_WaitEvent(IntPtr hCard, IntPtr hEvent, uint milliseconds);

        // ---- 发送 ----
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int CHR429_Tx_Channel_Init(IntPtr hCard, byte channel, IntPtr pstInit);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int CHR429_Tx_Channel_InitEx(IntPtr hCard, byte channel, IntPtr pstInitEx);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int CHR429_Tx_Channel_Config(IntPtr hCard, byte channel, IntPtr pstTxCfg);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int CHR429_Tx_Channel_Start(IntPtr hCard, byte channel);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int CHR429_Tx_Channel_Stop(IntPtr hCard, byte channel);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int CHR429_Tx_Channel_Write(IntPtr hCard, byte channel,
            uint[] pBuffer, uint length, out uint pWritten);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int CHR429_Tx_Channel_FIFOCount(IntPtr hCard, byte channel, out uint count);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int CHR429_Tx_Channel_FIFOState(IntPtr hCard, byte channel, out uint state);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int CHR429_Tx_Channel_ClearFIFO(IntPtr hCard, byte btCh);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int CHR429_Tx_Channel_MsgRunning(IntPtr hCard, byte channel, ushort msgNum, int isRunning);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int CHR429_Tx_Channel_TrigMode(IntPtr hCard, byte channel, byte trigMode, uint gap);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int CHR429_Tx_Channel_WriteCB(IntPtr hCard, byte channel, ushort msgNum, IntPtr pstTxcb);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int CHR429_Tx_Channel_WriteCBData(IntPtr hCard, byte channel, ushort msgNum, uint cbData);

        // ---- 触发/ROM ----
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int CHR429_SetTxPeroidUnit(IntPtr hCard, byte unit);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int CHR429_SetTrigOutMode(IntPtr hCard, byte mode);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int CHR429_ROM_Read(IntPtr hCard, uint addr, IntPtr buf, uint len);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int CHR429_ROM_Write(IntPtr hCard, uint addr, IntPtr buf, uint len);
    }

    // ============================================================
    // AEC429D6 板卡驱动（原上位机 429通信\神州飞航429_88\AEC429_PCI_88S3）
    // 函数原型逐条取自 AEC429D6.lvlib 各 VI 的 CLFN 内嵌 C 声明（33 个），
    // 全部 __stdcall；HDEVICE 在 32 位进程中等价于 uint32，BOOL 为 int32。
    // 调用顺序按 Init429_88 / Recv429_88 / Trans429_88：
    //   Open → GetCardSN → Reset → SetRxCfgWord×4 → SetTxCfgWord×8
    //   RxLen → RxRead(≤100 字)；TxFIFOSTR==1 → TxWrite → EnableTimerMode
    // ============================================================
    public static class Aec429Native
    {
        public const string Dll = "AEC429D6.dll";

        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int AEC429D6_Open(out IntPtr phAEC429D6, byte CardId);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int AEC429D6_Close(IntPtr hAEC429D6);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int AEC429D6_Reset(IntPtr hAEC429D6);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern uint AEC429D6_GetCardSN(IntPtr hAEC429D6);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern void AEC429D6_GetCardType(IntPtr hAEC429D6, IntPtr Type);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int AEC429D6_AddTimeTag(IntPtr hAEC429D6, byte ChanNo, int Enable);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int AEC429D6_EnableTimerMode(IntPtr hAEC429D6, byte ChanNo, int Enable);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int AEC429D6_ExternalTriggerEnable(IntPtr hAEC429D6, byte ChanNo, int Enable);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int AEC429D6_InnerTriggerEnable(IntPtr hAEC429D6, byte ChanNo, int Enable);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int AEC429D6_NumToSend(IntPtr hAEC429D6, byte ChanNo, ushort Num);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int AEC429D6_ResetRxFIFO(IntPtr hAEC429D6, byte ChanNo);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int AEC429D6_ResetTxFIFO(IntPtr hAEC429D6, byte ChanNo);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern ushort AEC429D6_RxFIFOSTR(IntPtr hAEC429D6, byte ChanNo);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern uint AEC429D6_RxLen(IntPtr hAEC429D6, byte ChanNo);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern void AEC429D6_RxRead(IntPtr hAEC429D6, byte ChanNo, ushort RxLen,
            uint[] RxBuf, out ushort nResult);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int AEC429D6_Rx_Start(IntPtr hAEC429D6, byte ChanNo, int Enable);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int AEC429D6_SetDelayTime(IntPtr hAEC429D6, byte ChanNo, ushort Time);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int AEC429D6_SetEvent(IntPtr hAEC429D6, IntPtr hEvent);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int AEC429D6_SetInnerTriggerPeriod(IntPtr hAEC429D6, byte ChanNo, ushort Period);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern void AEC429D6_SetIntMaskReg(IntPtr hAEC429D6, int IntEnable);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int AEC429D6_SetLabelFilter(IntPtr hAEC429D6, byte ChanNo, IntPtr FilterAry);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int AEC429D6_SetRxCfgWord(IntPtr hAEC429D6, byte ChanNo, IntPtr CfgWord);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int AEC429D6_SetTriggerDepth(IntPtr hAEC429D6, byte ChanNo, ushort Depth);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int AEC429D6_SetTriggerLevel(IntPtr hAEC429D6, byte ChanNo, int FallEdge, int RiseEdge);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int AEC429D6_SetTxCfgWord(IntPtr hAEC429D6, byte ChanNo, IntPtr CfgWord);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int AEC429D6_SetWordInterval(IntPtr hAEC429D6, byte ChanNo, ushort WordInterval);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int AEC429D6_StartLabelFilter(IntPtr hAEC429D6, byte ChanNo, int Enable);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int AEC429D6_TriggerCnt(IntPtr hAEC429D6, byte ChanNo, ushort Count);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern ushort AEC429D6_TxFIFOSTR(IntPtr hAEC429D6, byte ChanNo);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern uint AEC429D6_TxLen(IntPtr hAEC429D6, byte ChanNo);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern int AEC429D6_TxStart(IntPtr hAEC429D6, byte ChanNo, int Enable);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern void AEC429D6_TxWrite(IntPtr hAEC429D6, byte ChanNo, ushort TxLen,
            uint[] TxBuf, out ushort nResult);
        [DllImport(Dll, CallingConvention = CallingConvention.StdCall)]
        public static extern void AEC429D6_WordConvertEn(IntPtr hAEC429D6, int Enable);
    }

    // AEC429D6 卡高层封装：对应 Init429_88 / Recv429_88 / Trans429_88
    public sealed class Aec429Card : IDisposable
    {
        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr LoadLibrary(string lpFileName);
        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern bool SetDllDirectory(string lpPathName);

        public bool Simulated { get; private set; }
        public bool Opened { get; private set; }
        public IntPtr Handle { get; private set; }
        public string Status { get; private set; }
        public uint CardSN { get; private set; }
        public byte CardId { get; private set; }
        public byte RxChannelCount = 4;
        public byte TxChannelCount = 8;

        public Aec429Card(string dllDir, byte cardId)
        {
            CardId = cardId;
            Status = "";
            Simulated = true; Opened = false; Handle = IntPtr.Zero;
            string dll = FindDriver(dllDir);
            if (dll == null)
            {
                Status = "未找到 AEC429D6.dll（原 429_88 板卡驱动）";
                return;
            }
            try
            {
                // DllImport 按裸名加载找不到原驱动目录及其依赖；先切目录并按全路径预加载模块
                SetDllDirectory(System.IO.Path.GetDirectoryName(dll));
                IntPtr lib = LoadLibrary(dll);
                if (lib == IntPtr.Zero)
                {
                    Simulated = true;
                    Status = "AEC429D6.dll 加载失败(Win32=" + Marshal.GetLastWin32Error() + "，依赖/位数不符)";
                    return;
                }
                IntPtr h;
                int r = Aec429Native.AEC429D6_Open(out h, cardId);
                // AEC429D6 返回 BOOL：非 0 = 成功（与 CHR429 返回 0 成功的约定相反）
                if (r == 0 || h == IntPtr.Zero)
                {
                    Simulated = true;
                    Status = "AEC429D6 打开失败(返回" + r + ")";
                    return;
                }
                Handle = h; Opened = true; Simulated = false;
                CardSN = Aec429Native.AEC429D6_GetCardSN(h);
                int rr = Aec429Native.AEC429D6_Reset(h);
                // Init429_88：4 个接收通道写默认全 0 的 Rx Cfg Word，8 个发送通道写默认全 0 的 Tx Cfg Word
                IntPtr rxCfg = Marshal.AllocHGlobal(2);
                IntPtr txCfg = Marshal.AllocHGlobal(16);
                try
                {
                    for (int i = 0; i < 2; i++) Marshal.WriteByte(rxCfg, i, 0);
                    for (int i = 0; i < 16; i++) Marshal.WriteByte(txCfg, i, 0);
                    for (byte ch = 0; ch < RxChannelCount; ch++)
                        Aec429Native.AEC429D6_SetRxCfgWord(h, ch, rxCfg);
                    for (byte ch = 0; ch < TxChannelCount; ch++)
                        Aec429Native.AEC429D6_SetTxCfgWord(h, ch, txCfg);
                }
                finally
                {
                    Marshal.FreeHGlobal(rxCfg);
                    Marshal.FreeHGlobal(txCfg);
                }
                Status = "AEC429D6 板卡已打开 (CardId=" + cardId + " SN=" + CardSN + " Reset=" + rr +
                    " 收" + RxChannelCount + "/发" + TxChannelCount + "通道)";
            }
            catch (Exception ex)
            {
                Simulated = true; Opened = false;
                Status = "AEC429D6 加载异常(" + ex.Message + ")";
            }
        }

        private static string FindDriver(string dllDir)
        {
            string[] dirs = new string[] {
                dllDir,
                App.ExeDir,
                System.IO.Path.Combine(App.ExeDir, "429"),
                // 2026-12-18 路径迁移：原工程 429 驱动目录
                System.IO.Path.Combine(App.ExeDir, "..", "..", "..", "原有工程", "临时台产品侧", "新建文件夹", "产品测控软件 - 副本", "上位机程序", "429通信", "神州飞航429_88", "AEC429_PCI_88S3")
            };
            for (int i = 0; i < dirs.Length; i++)
            {
                if (string.IsNullOrEmpty(dirs[i])) continue;
                string p = System.IO.Path.Combine(dirs[i], Aec429Native.Dll);
                if (System.IO.File.Exists(p)) return p;
            }
            return null;
        }

        public int ResetChannel(byte ch)
        {
            if (Simulated || !Opened) return -1;
            try { return Aec429Native.AEC429D6_ResetRxFIFO(Handle, ch) == 0 &&
                Aec429Native.AEC429D6_ResetTxFIFO(Handle, ch) == 0 ? 0 : -3; }
            catch { return -2; }
        }

        public int StartRx(byte ch)
        {
            if (Simulated || !Opened) return -1;
            try { return Aec429Native.AEC429D6_Rx_Start(Handle, ch, 1); }
            catch { return -2; }
        }

        public int StartTx(byte ch)
        {
            if (Simulated || !Opened) return -1;
            try { return Aec429Native.AEC429D6_TxStart(Handle, ch, 1); }
            catch { return -2; }
        }

        // Recv429_88：RxLen →（非 0 才读，单次最多 100 字）→ RxRead
        public uint[] ReadWords(int max, byte ch)
        {
            if (Simulated || !Opened) return new uint[0];
            try
            {
                uint len = Aec429Native.AEC429D6_RxLen(Handle, ch);
                if (len == 0) return new uint[0];
                int want = (int)Math.Min((uint)max, Math.Min(len, 100));
                uint[] buf = new uint[want];
                ushort got = 0;
                Aec429Native.AEC429D6_RxRead(Handle, ch, (ushort)want, buf, out got);
                int n = Math.Min(got, want);
                uint[] res = new uint[n];
                Array.Copy(buf, res, n);
                return res;
            }
            catch { return new uint[0]; }
        }

        // Trans429_88：TxFIFOSTR==1（缓冲区空）才写，写完开定时器模式
        public bool WriteWord(uint word, byte ch)
        {
            if (Simulated || !Opened) return false;
            try
            {
                if (Aec429Native.AEC429D6_TxFIFOSTR(Handle, ch) != 1) return false;
                uint[] buf = new uint[] { word };
                ushort written = 0;
                Aec429Native.AEC429D6_TxWrite(Handle, ch, 1, buf, out written);
                if (written == 1) Aec429Native.AEC429D6_EnableTimerMode(Handle, ch, 0);
                return written == 1;
            }
            catch { return false; }
        }

        public void Dispose()
        {
            if (Opened && Handle != IntPtr.Zero)
            {
                try { Aec429Native.AEC429D6_Close(Handle); } catch { }
                Handle = IntPtr.Zero; Opened = false; Simulated = true;
            }
        }
    }

    // ============================================================
    // ARINC429 32位字 编解码
    // 位序(1..32)：1-8标号(按位反序存储) 9-10 SDI 11-28数据 29符号 30-31 SSM 32校验
    // ============================================================
    public static class Arinc429
    {
        // 八进制标号(如 205) -> ARINC32位字中低8位(位反序)
        // ARINC429 规定 label 以 bit-reversed 方式放在 bit1-8
        public static uint LabelToBits(int octalLabel)
        {
            int v = 0;
            for (int i = 0; i < 8; i++) v |= ((octalLabel >> i) & 1) << (7 - i);
            return (uint)v;
        }

        // 从32位字取出八进制标号
        public static int BitsToLabel(uint word)
        {
            int rev = (int)(word & 0xFF), v = 0;
            for (int i = 0; i < 8; i++) v |= ((rev >> i) & 1) << (7 - i);
            return v;
        }

        public static int SDI(uint word) { return (int)((word >> 8) & 0x3); }
        public static int SSM(uint word) { return (int)((word >> 29) & 0x3); }
        public static int Sign(uint word) { return (int)((word >> 28) & 0x1); }

        // 奇校验：bit1..bit31 中1的个数为奇则校验位(bit32)=0？ARINC429 默认奇校验
        public static bool ParityOk(uint word)
        {
            uint w = word & 0x7FFFFFFF; // 低31位
            int ones = 0;
            for (int i = 0; i < 31; i++) ones += (int)((w >> i) & 1);
            int parity = (int)((word >> 31) & 1);
            return ((ones + parity) % 2) == 1; // 奇校验
        }

        // 生成完整字：标号(8) | SDI(2) | 数据(18,bit11-28) | 符号(1,bit29) | SSM(2) | 校验(1)
        public static uint BuildWord(int octalLabel, int sdi, uint data18, int sign, int ssm)
        {
            uint w = LabelToBits(octalLabel);
            w |= ((uint)(sdi & 0x3)) << 8;
            w |= (data18 & 0x3FFFF) << 10;   // bit11-28 = 位10..27
            w |= ((uint)(sign & 0x1)) << 28;
            w |= ((uint)(ssm & 0x3)) << 29;
            // 奇校验
            uint low = w & 0x7FFFFFFF;
            int ones = 0;
            for (int i = 0; i < 31; i++) ones += (int)((low >> i) & 1);
            if (ones % 2 == 0) w |= 0x80000000;
            return w;
        }

        // BNR 数据解码：取 bit11-28 的18位，按符号位还原
        // lsb: 分辨率(如 0.25)
        public static double DecodeBNR(uint word, double lsb)
        {
            uint data = (word >> 10) & 0x3FFFF; // 18位数据
            int sign = Sign(word);
            int max = 1 << 17;
            int raw = sign == 1 ? (int)(data - (uint)max) : (int)data; // 补码
            return raw * lsb;
        }

        // BCD 数据解码（如日期/时间）
        public static string DecodeBCD(uint word)
        {
            uint data = (word >> 10) & 0x3FFFF;
            // 每4位一个BCD数字，低6组
            StringBuilder sb = new StringBuilder();
            for (int i = 16; i >= 0; i -= 4)
            {
                int d = (int)((data >> i) & 0xF);
                sb.Append(d < 10 ? d.ToString() : "-");
            }
            return sb.ToString();
        }

        public static string ToHex(uint word) { return "0x" + word.ToString("X8"); }

        // 把 32位字按位显示（bit32..bit1）
        public static string ToBits(uint word)
        {
            StringBuilder sb = new StringBuilder(32);
            for (int i = 31; i >= 0; i--) sb.Append((word >> i) & 1);
            return sb.ToString();
        }
    }

    // ============================================================
    // 429 板卡高层封装：自动探测驱动、打开、读写
    // 无硬件时自动降级为仿真模式，界面照常刷新
    // ============================================================
    public sealed class Chr429Card : IDisposable
    {
        private Aec429Card aec;                 // 原上位机 AEC429D6 卡（优先）
        public bool Simulated { get; private set; }
        public bool Opened { get; private set; }
        public IntPtr Handle { get; private set; }
        public string Status { get; private set; }
        public byte RxChannel = 1;
        public byte TxChannel = 1;
        public string DriverName { get; private set; }
        public uint CardSN { get { return aec == null ? 0 : aec.CardSN; } }
        public byte RxChannelCount { get { return aec == null ? (byte)1 : aec.RxChannelCount; } }
        public byte TxChannelCount { get { return aec == null ? (byte)1 : aec.TxChannelCount; } }

        public Chr429Card(string dllDir, byte cardId = 0)
        {
            Status = "";
            Simulated = true; Opened = false; Handle = IntPtr.Zero;
            DriverName = "无驱动";
            // 原上位机 429_88_Main / Init429_88 走 AEC429D6.dll，优先接它；
            // 只有现场换装 CHR32XXX 系列卡时才退回 CHR429.dll。
            aec = new Aec429Card(dllDir, cardId);
            if (aec.Opened)
            {
                Simulated = false; Opened = true; Handle = aec.Handle;
                Status = aec.Status;
                DriverName = Aec429Native.Dll;
                return;
            }
            string aecErr = aec.Status;
            aec = null;
            string dir = string.IsNullOrEmpty(dllDir) ? "." : dllDir;
            string dll = System.IO.Path.Combine(dir, "CHR429.dll");
            if (!System.IO.File.Exists(dll))
            {
                Status = aecErr + "；未找到 CHR429.dll，使用仿真模式";
                return;
            }
            try
            {
                IntPtr h;
                int r = Chr429Native.CHR429_OpenDev(out h, 0);
                if (r == 0 && h != IntPtr.Zero)
                {
                    Handle = h; Opened = true; Simulated = false;
                    Chr429Native.CHR429_ResetDev(h);
                    Chr429Native.CHR429_EnableTimeStamp(h, 0);
                    DriverName = Chr429Native.Dll;
                    Status = aecErr + "；退回 CHR429 板卡已打开 (devId=0)";
                }
                else
                {
                    Simulated = true;
                    Status = aecErr + "；CHR429 打开失败(返回" + r + ")，使用仿真模式";
                }
            }
            catch (Exception ex)
            {
                Simulated = true;
                Status = aecErr + "；CHR429 加载异常(" + ex.Message + ")，使用仿真模式";
            }
        }

        public uint[] ReadWords(int max) { return ReadWords(max, RxChannel); }
        public uint[] ReadWords(int max, byte ch)
        {
            if (aec != null) return aec.ReadWords(max, ch);
            uint[] buf = new uint[max];
            if (Simulated || !Opened) return new uint[0];
            uint ret = 0;
            int r = Chr429Native.CHR429_Rx_Channel_Read(Handle, ch, buf, (uint)max, out ret);
            if (r != 0 || ret == 0) return new uint[0];
            uint[] result = new uint[ret];
            Array.Copy(buf, result, ret);
            return result;
        }

        // 收发通道复位 + 启动（对应原 VI Init429_88：Reset FIFO → Rx/Tx Start）。
        // 返回库函数原始返回码，0 = 成功；调用方据此判断是否真在收发。
        public int ResetChannel(byte ch)
        {
            if (aec != null) return aec.ResetChannel(ch);
            if (Simulated || !Opened) return -1;
            try { return Chr429Native.CHR429_Channel_Reset(Handle, ch); }
            catch { return -2; }
        }

        public int StartRx(byte ch)
        {
            if (aec != null) return aec.StartRx(ch);
            if (Simulated || !Opened) return -1;
            try { return Chr429Native.CHR429_Rx_Channel_Start(Handle, ch); }
            catch { return -2; }
        }

        public int StartTx(byte ch)
        {
            if (aec != null) return aec.StartTx(ch);
            if (Simulated || !Opened) return -1;
            try { return Chr429Native.CHR429_Tx_Channel_Start(Handle, ch); }
            catch { return -2; }
        }

        // 实时采集：读一批字 -> 按标号解码 -> 写入全局（由主循环周期性调用）
        public int Poll()
        {
            uint[] words = ReadWords(256, RxChannel);
            int n = 0;
            foreach (uint w in words)
            {
                if (ProtocolRepo.OnWord(w) != null) n++;
            }
            return n;
        }

        public bool WriteWord(uint word) { return WriteWord(word, TxChannel); }
        public bool WriteWord(uint word, byte ch)
        {
            if (aec != null) return aec.WriteWord(word, ch);
            if (Simulated || !Opened) return false;
            uint[] buf = new uint[] { word };
            uint written = 0;
            int r = Chr429Native.CHR429_Tx_Channel_Write(Handle, ch, buf, 1, out written);
            return r == 0 && written == 1;
        }

        public void Dispose()
        {
            if (aec != null) { aec.Dispose(); aec = null; }
            if (Opened && Handle != IntPtr.Zero)
            {
                try { Chr429Native.CHR429_CloseDev(Handle); } catch { }
                Handle = IntPtr.Zero; Opened = false;
            }
            Simulated = true;
        }
    }
}
