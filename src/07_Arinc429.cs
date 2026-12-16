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
        public bool Simulated { get; private set; }
        public bool Opened { get; private set; }
        public IntPtr Handle { get; private set; }
        public string Status { get; private set; }
        public byte RxChannel = 1;
        public byte TxChannel = 1;

        public Chr429Card(string dllDir)
        {
            Status = "";
            Simulated = false; Opened = false; Handle = IntPtr.Zero;
            string dll = System.IO.Path.Combine(dllDir, "CHR429.dll");
            if (!System.IO.File.Exists(dll))
            {
                Status = "未找到 CHR429.dll，使用仿真模式";
                Simulated = true; return;
            }
            try
            {
                IntPtr h;
                int r = Chr429Native.CHR429_OpenDev(out h, 0);
                if (r == 0 && h != IntPtr.Zero)
                {
                    Handle = h; Opened = true;
                    Chr429Native.CHR429_ResetDev(h);
                    Chr429Native.CHR429_EnableTimeStamp(h, 0);
                    Status = "CHR429 板卡已打开 (devId=0)";
                }
                else
                {
                    Simulated = true;
                    Status = "CHR429 打开失败(返回" + r + ")，使用仿真模式";
                }
            }
            catch (Exception ex)
            {
                Simulated = true;
                Status = "CHR429 加载异常(" + ex.Message + ")，使用仿真模式";
            }
        }

        public uint[] ReadWords(int max)
        {
            uint[] buf = new uint[max];
            if (Simulated || !Opened) return new uint[0];
            uint ret = 0;
            int r = Chr429Native.CHR429_Rx_Channel_Read(Handle, RxChannel, buf, (uint)max, out ret);
            if (r != 0 || ret == 0) return new uint[0];
            uint[] result = new uint[ret];
            Array.Copy(buf, result, ret);
            return result;
        }

        // 收发通道复位 + 启动（对应原 VI Init429_88：Channel_Reset → Rx/Tx Start）。
        // 返回库函数原始返回码，0 = 成功；调用方据此判断是否真在收发。
        public int ResetChannel(byte ch)
        {
            if (Simulated || !Opened) return -1;
            try { return Chr429Native.CHR429_Channel_Reset(Handle, ch); }
            catch { return -2; }
        }

        public int StartRx(byte ch)
        {
            if (Simulated || !Opened) return -1;
            try { return Chr429Native.CHR429_Rx_Channel_Start(Handle, ch); }
            catch { return -2; }
        }

        public int StartTx(byte ch)
        {
            if (Simulated || !Opened) return -1;
            try { return Chr429Native.CHR429_Tx_Channel_Start(Handle, ch); }
            catch { return -2; }
        }

        // 实时采集：读一批字 -> 按标号解码 -> 写入全局（由主循环周期性调用）
        public int Poll()
        {
            uint[] words = ReadWords(256);
            int n = 0;
            foreach (uint w in words)
            {
                if (ProtocolRepo.OnWord(w) != null) n++;
            }
            return n;
        }

        public bool WriteWord(uint word)
        {
            if (Simulated || !Opened) return false;
            uint[] buf = new uint[] { word };
            uint written = 0;
            int r = Chr429Native.CHR429_Tx_Channel_Write(Handle, TxChannel, buf, 1, out written);
            return r == 0 && written == 1;
        }

        public void Dispose()
        {
            if (Opened && Handle != IntPtr.Zero)
            {
                try { Chr429Native.CHR429_CloseDev(Handle); } catch { }
                Handle = IntPtr.Zero; Opened = false;
            }
        }
    }
}
