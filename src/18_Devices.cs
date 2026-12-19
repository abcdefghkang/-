using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO.Ports;
using System.Text;
using System.Threading;

namespace ProductCtrl
{
    // ============================================================
    // 上位机串口设备层（对应原工程 协议控制/系统支持）
    //   COM7  RIU4B  115200 8E1   —— 产品 422 通道
    //   COM8  RIU4C  115200 8E1   —— 产品 422 通道
    //   COM11 9600               —— TDK GENH-40-19-1P200 程控电源
    //   光盾设备：Modbus RTU（03 读 / 10 写，CRC16）
    //   起动电机：Init / Write / Read / Close
    // 全部支持模拟模式：无硬件时返回量纲正确的合理值，界面不出现空白/异常。
    // ============================================================

    public sealed class SerialLink
    {
        private SerialPort port;
        public string Name = "";
        public bool Simulated = true;
        public string LastError = "";
        private readonly object sync = new object();

        public bool IsOpen
        {
            get { lock (sync) { return port != null && port.IsOpen; } }
        }

        public bool Open(string portName, int baud, Parity parity, int dataBits, StopBits stop, out string msg)
        {
            lock (sync)
            {
                Close();
                Name = portName;
                try
                {
                    port = new SerialPort(portName, baud, parity, dataBits, stop);
                    port.ReadTimeout = 800;
                    port.WriteTimeout = 800;
                    port.Open();
                    Simulated = false;
                    msg = "已打开 " + portName + " " + baud;
                    return true;
                }
                catch (Exception ex)
                {
                    LastError = ex.Message;
                    port = null;
                    Simulated = true;
                    msg = "打开 " + portName + " 失败（转模拟）：" + ex.Message;
                    return false;
                }
            }
        }

        public void Close()
        {
            lock (sync)
            {
                if (port == null) return;
                try { if (port.IsOpen) port.Close(); } catch { }
                try { port.Dispose(); } catch { }
                port = null;
                Simulated = true;
            }
        }

        public bool Write(byte[] data, int len, out string msg)
        {
            lock (sync)
            {
                if (port == null || !port.IsOpen) { msg = "端口未打开"; return false; }
                try
                {
                    port.Write(data, 0, len);
                    msg = "发送 " + len + " 字节";
                    return true;
                }
                catch (Exception ex) { LastError = ex.Message; msg = "发送失败：" + ex.Message; return false; }
            }
        }

        public byte[] Read(int expect, int timeoutMs)
        {
            lock (sync)
            {
                if (port == null || !port.IsOpen) return new byte[0];
                List<byte> got = new List<byte>();
                DateTime deadline = DateTime.Now.AddMilliseconds(timeoutMs);
                try
                {
                    while (got.Count < expect && DateTime.Now < deadline)
                    {
                        if (port.BytesToRead <= 0) { Thread.Sleep(10); continue; }
                        byte[] buf = new byte[Math.Min(port.BytesToRead, expect - got.Count)];
                        int n = port.Read(buf, 0, buf.Length);
                        for (int i = 0; i < n; i++) got.Add(buf[i]);
                    }
                }
                catch (Exception ex) { LastError = ex.Message; }
                return got.ToArray();
            }
        }

        // 非阻塞取走接收缓冲里的全部字节（422 连续帧流用，不做固定长度等待）
        public byte[] ReadAvailable()
        {
            lock (sync)
            {
                if (port == null || !port.IsOpen) return new byte[0];
                try
                {
                    int n = port.BytesToRead;
                    if (n <= 0) return new byte[0];
                    byte[] buf = new byte[n];
                    int got = port.Read(buf, 0, n);
                    if (got == n) return buf;
                    byte[] cut = new byte[got];
                    Array.Copy(buf, cut, got);
                    return cut;
                }
                catch (Exception ex) { LastError = ex.Message; return new byte[0]; }
            }
        }
    }

    // Modbus RTU CRC16（多项式 0xA001，低字节先发）
    public static class Modbus
    {
        public static ushort Crc16(byte[] data, int len)
        {
            ushort crc = 0xFFFF;
            for (int i = 0; i < len; i++)
            {
                crc ^= data[i];
                for (int b = 0; b < 8; b++)
                {
                    if ((crc & 1) != 0) { crc >>= 1; crc ^= 0xA001; }
                    else crc >>= 1;
                }
            }
            return crc;
        }

        public static byte[] BuildRead(byte slave, ushort reg, ushort count)
        {
            byte[] f = new byte[8];
            f[0] = slave; f[1] = 0x03;
            f[2] = (byte)(reg >> 8); f[3] = (byte)reg;
            f[4] = (byte)(count >> 8); f[5] = (byte)count;
            ushort crc = Crc16(f, 6);
            f[6] = (byte)crc; f[7] = (byte)(crc >> 8);
            return f;
        }

        public static byte[] BuildWrite(byte slave, ushort reg, ushort value)
        {
            return BuildWriteMulti(slave, reg, new ushort[] { value });
        }

        // 功能码 0x06（写单个寄存器），变频器控制字用
        public static byte[] BuildWriteSingle(byte slave, ushort reg, ushort value)
        {
            byte[] f = new byte[8];
            f[0] = slave; f[1] = 0x06;
            f[2] = (byte)(reg >> 8); f[3] = (byte)reg;
            f[4] = (byte)(value >> 8); f[5] = (byte)value;
            ushort crc = Crc16(f, 6);
            f[6] = (byte)crc; f[7] = (byte)(crc >> 8);
            return f;
        }

        // 功能码 0x10（写多个寄存器），单寄存器时寄存器数 = 1：
        //   [0]从站 [1]0x10 [2..3]寄存器 [4..5]寄存器数 [6]字节数 [7..]数据 [末2]CRC16
        public static byte[] BuildWriteMulti(byte slave, ushort reg, ushort[] values)
        {
            int n = values == null ? 0 : values.Length;
            byte[] f = new byte[9 + 2 * n];
            f[0] = slave; f[1] = 0x10;
            f[2] = (byte)(reg >> 8); f[3] = (byte)reg;
            f[4] = (byte)(n >> 8); f[5] = (byte)n;
            f[6] = (byte)(2 * n);
            for (int i = 0; i < n; i++)
            {
                f[7 + 2 * i] = (byte)(values[i] >> 8);
                f[8 + 2 * i] = (byte)values[i];
            }
            ushort crc = Crc16(f, 7 + 2 * n);
            f[7 + 2 * n] = (byte)crc;
            f[8 + 2 * n] = (byte)(crc >> 8);
            return f;
        }

        public static bool Check(byte[] frame)
        {
            if (frame == null || frame.Length < 4) return false;
            ushort crc = Crc16(frame, frame.Length - 2);
            ushort got = (ushort)(frame[frame.Length - 2] | (frame[frame.Length - 1] << 8));
            return crc == got;
        }
    }

    // TDK GENH-40-19-1P200 程控电源（COM11 9600，GEN Addr=6）
    // 协议：GENser.llb（TDK Lambda Genesys），每条命令附 "$" + 2 位十六进制校验和 + CR；
    // 校验和 = 命令全部字符 ASCII 和的低 8 位取补（见 lambda genesys readme.htm §8）。
    public sealed class TdkPower
    {
        public readonly SerialLink Link = new SerialLink();
        public int Addr = 6;                 // 01_串口配置.csv「GEN Addr」，原 VI 常量 int16=6
        public double SetVoltage = 28.0;
        public double SetCurrent = 5.0;
        public double MeasVoltage = 28.0;
        public double MeasCurrent = 0.0;
        public bool Output = false;

        public bool Open(string com, out string msg)
        {
            return Open(com, 9600, out msg);
        }

        public bool Open(string com, int baud, out string msg)
        {
            bool ok = Link.Open(com, baud, Parity.None, 8, StopBits.One, out msg);
            if (ok) Send("GEN" + Addr.ToString(CultureInfo.InvariantCulture));
            return ok;
        }

        public static string Checksum(string text)
        {
            int sum = 0;
            for (int i = 0; i < text.Length; i++) sum += (byte)text[i];
            return ((0x100 - (sum & 0xFF)) & 0xFF).ToString("X2", CultureInfo.InvariantCulture);
        }

        private void Send(string cmd)
        {
            string line = cmd + "$" + Checksum(cmd) + "\r";
            byte[] b = Encoding.ASCII.GetBytes(line);
            string m;
            Link.Write(b, b.Length, out m);
        }

        // 去掉响应尾部的 $HH 校验并核对
        public static string StripResponse(string s)
        {
            int d = s.LastIndexOf('$');
            if (d >= 0 && s.Length - d >= 3)
            {
                string tail = s.Substring(d + 1, 2).ToUpperInvariant();
                if (tail == Checksum(s.Substring(0, d))) return s.Substring(0, d).Trim();
            }
            return s.Trim('\r', '\n', ' ');
        }

        public void Apply()
        {
            if (Link.Simulated) { MeasVoltage = Output ? SetVoltage : 0; MeasCurrent = Output ? SetCurrent * 0.6 : 0; return; }
            Send("GEN" + Addr.ToString(CultureInfo.InvariantCulture));
            Send(string.Format(CultureInfo.InvariantCulture, "VOLT {0:F2}", SetVoltage));
            Send(string.Format(CultureInfo.InvariantCulture, "CURR {0:F2}", SetCurrent));
            Send(Output ? "OUTP ON" : "OUTP OFF");
        }

        public void Poll()
        {
            if (Link.Simulated)
            {
                // 实时模式电源没连上：回读记 0，不用设定值冒充实测；只有数据模拟模式才填充
                if (!App.AllowSimData)
                {
                    MeasVoltage = 0;
                    MeasCurrent = 0;
                }
                else
                {
                    double t = Environment.TickCount / 1000.0;
                    MeasVoltage = Output ? SetVoltage + 0.05 * Math.Sin(t) : 0;
                    MeasCurrent = Output ? SetCurrent * 0.6 + 0.02 * Math.Sin(t * 1.7) : 0;
                }
            }
            else
            {
                Send("MEAS:VOLT?");
                byte[] r = Link.Read(32, 400);
                double v; if (double.TryParse(TdkPower.StripResponse(Encoding.ASCII.GetString(r)), NumberStyles.Any, CultureInfo.InvariantCulture, out v)) MeasVoltage = v;
                Send("MEAS:CURR?");
                r = Link.Read(32, 400);
                double a; if (double.TryParse(TdkPower.StripResponse(Encoding.ASCII.GetString(r)), NumberStyles.Any, CultureInfo.InvariantCulture, out a)) MeasCurrent = a;
            }
            VarBus.Set("APSC供电电压(V)", MeasVoltage, "V", "TDK电源");
            VarBus.Set("APSC供电电流(A)", MeasCurrent, "A", "TDK电源");
            VarBus.Set("APSC电源", Output, "bool", "TDK电源");
        }
    }

    // 光盾设备：Modbus RTU（03 读 / 10 写）
    // 原工程依据：光盾控制组包.vi = 仪表地址 \01 + 功能码 \10 + 首寄存器 \00\01 +
    //   连续写入寄存器数 \00\01 + 数据字节数 \02 + 数值×100 拆高/低字节 + CRC(16).vi；
    //   产品参数监控.vi 的「左/右 ATS 力矩马达控制电流（mA）」Value Change 事件调用它后 VISA Write。
    public sealed class LightShield
    {
        public const ushort WriteReg = 0x0001;   // 光盾控制组包 首寄存器地址 \00\01
        public const int CurrentScale = 100;     // 光盾控制组包 常量 y=100（数值×100）
        public readonly SerialLink Link = new SerialLink();
        public byte Slave = 1;
        public ushort[] Registers = new ushort[16];
        public string LastWriteFrame = "";       // 最近一次 0x10 写帧（十六进制，含 CRC）
        public int WriteCount;                   // 组帧/发送次数
        public DateTime LastWriteTime;
        public string LastWriteStatus = "未写入";

        public bool Open(string com, byte slave, out string msg)
        {
            return Open(com, 38400, slave, out msg);   // 01_串口配置.csv PORT4 COM10 38400 8N1
        }

        public bool Open(string com, int baud, byte slave, out string msg)
        {
            Slave = slave;
            return Link.Open(com, baud, Parity.None, 8, StopBits.One, out msg);
        }

        public ushort ReadRegister(ushort reg)
        {
            ushort[] v = ReadRegisters(reg, 1);
            return v.Length > 0 ? v[0] : (ushort)0;
        }

        // 03 功能码读连续寄存器：响应 [从站][03][字节数][数据...][CRC16]
        public ushort[] ReadRegisters(ushort reg, ushort count)
        {
            if (count == 0) return new ushort[0];
            if (Link.Simulated)
            {
                ushort[] sim = new ushort[count];
                // 实时采集模式下端口没连上：返回全 0（没采到就是没有），不用随时间跳动的假值填充。
                // 只有登录选「数据模拟」才生成模拟寄存器值。
                if (!App.AllowSimData)
                {
                    for (int i = 0; i < count; i++) Registers[(reg + i) % 16] = 0;
                    return sim;
                }
                for (int i = 0; i < count; i++)
                {
                    sim[i] = (ushort)((Environment.TickCount / 100 + reg + i) % 1000);
                    Registers[(reg + i) % 16] = sim[i];
                }
                return sim;
            }
            byte[] req = Modbus.BuildRead(Slave, reg, count);
            string m;
            if (!Link.Write(req, req.Length, out m)) return new ushort[0];
            byte[] resp = Link.Read(5 + 2 * count, 500);
            if (resp.Length < 5 + 2 * count) return new ushort[0];
            if (resp[0] != Slave || resp[1] != 0x03) return new ushort[0];
            if (resp[2] != 2 * count) return new ushort[0];
            if (!Modbus.Check(resp)) return new ushort[0];
            ushort[] val = new ushort[count];
            for (int i = 0; i < count; i++)
            {
                val[i] = (ushort)((resp[3 + 2 * i] << 8) | resp[4 + 2 * i]);
                Registers[(reg + i) % 16] = val[i];
            }
            return val;
        }

        public bool WriteRegister(ushort reg, ushort value)
        {
            if (Link.Simulated) { Registers[reg % 16] = value; return true; }
            byte[] req = Modbus.BuildWrite(Slave, reg, value);
            string m;
            if (!Link.Write(req, req.Length, out m)) return false;
            // 0x10 正常响应 8 字节：从站 10 寄存器 寄存器数 CRC16
            byte[] resp = Link.Read(8, 500);
            return resp.Length >= 8 && resp[0] == Slave && resp[1] == 0x10 && Modbus.Check(resp);
        }

        // 原 光盾控制组包.vi 的 ATS 力矩马达电流写入：数值 U16 = mA×100，写寄存器 1
        // 左/右力矩马达电流共用该寄存器（原工程两个事件都传同样的 \00\01），故保留来源名供日志区分。
        public bool WriteCurrent(double ma, string source, out string msg)
        {
            double scaled = ma * CurrentScale;
            if (scaled < 0) scaled = 0;
            if (scaled > 65535) scaled = 65535;
            ushort raw = (ushort)Math.Round(scaled, MidpointRounding.AwayFromZero);
            byte[] frame = Modbus.BuildWriteMulti(Slave, WriteReg, new ushort[] { raw });
            LastWriteFrame = Hex(frame);
            LastWriteTime = DateTime.Now;
            WriteCount++;
            string status;
            bool ok;
            if (Link.Simulated)
            {
                if (App.AllowSimData)
                {
                    Registers[WriteReg] = raw;
                    status = "数据模拟：已写入寄存器 1 = " + raw;
                    ok = true;
                }
                else
                {
                    status = "端口未连接，仅组帧未写硬件";
                    ok = false;
                }
            }
            else
            {
                string m;
                if (!Link.Write(frame, frame.Length, out m)) { status = "写串口失败：" + m; ok = false; }
                else
                {
                    byte[] resp = Link.Read(8, 500);
                    if (resp.Length >= 8 && resp[0] == Slave && resp[1] == 0x10 && Modbus.Check(resp))
                    {
                        Registers[WriteReg] = raw;
                        status = "写入寄存器 1 = " + raw;
                        ok = true;
                    }
                    else { status = "0x10 写无应答/CRC 不符"; ok = false; }
                }
            }
            LastWriteStatus = status;
            msg = (string.IsNullOrEmpty(source) ? "" : source + "：") + status + "；帧 " + LastWriteFrame;
            return ok;
        }

        public static string Hex(byte[] data)
        {
            if (data == null) return "";
            StringBuilder sb = new StringBuilder(data.Length * 3);
            for (int i = 0; i < data.Length; i++)
            {
                if (i > 0) sb.Append(' ');
                sb.Append(data[i].ToString("X2", CultureInfo.InvariantCulture));
            }
            return sb.ToString();
        }

        // 离线自检：逐字节核对原 光盾控制组包.vi 的帧结构与 CRC(16).vi
        public static string SelfCheck()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("光盾 Modbus 组包自检（原 光盾控制组包.vi / CRC(16).vi）：");
            double[] vals = { 0, 12.34, 24.00, 120 };
            bool all = true;
            for (int i = 0; i < vals.Length; i++)
            {
                int raw = (int)Math.Round(vals[i] * CurrentScale, MidpointRounding.AwayFromZero);
                byte[] f = Modbus.BuildWriteMulti(1, WriteReg, new ushort[] { (ushort)raw });
                bool ok = f.Length == 11 && f[0] == 1 && f[1] == 0x10 &&
                          f[2] == 0 && f[3] == 1 && f[4] == 0 && f[5] == 1 && f[6] == 2 &&
                          f[7] == (byte)(raw >> 8) && f[8] == (byte)raw &&
                          Modbus.Check(f) && Modbus.Crc16(f, f.Length - 2) == (ushort)(f[9] | (f[10] << 8));
                if (!ok) all = false;
                sb.AppendLine("  [" + (ok ? "OK" : "FAIL") + "] " +
                    vals[i].ToString("0.00", CultureInfo.InvariantCulture) + " mA ×100=" + raw +
                    " → " + Hex(f));
            }
            sb.AppendLine("光盾组包合计 " + (all ? "通过" : "未通过"));
            return sb.ToString();
        }
    }

    // 起动电机变频器：原 起动电机串口_LV2.vi（VISA COM13，Init/Write/Read/Close）
    // 与 起动电机数据解析.vi / 起动电机启停控制.vi：
    //   03 读 0x4000 起 6 个寄存器（÷10,÷10,÷10,÷100,÷1,×10）
    //   06 写 0x6000 控制字：0x0001 起动 / 0x0005 停车（原 VI 常量帧，含 CRC 0xA56/0xC957）
    public sealed class StarterMotor
    {
        public const ushort ReadRegBase = 0x4000;
        public const ushort CtrlRegBase = 0x6000;
        public const ushort CtrlStart = 0x0001;
        public const ushort CtrlStop = 0x0005;
        public readonly SerialLink Link = new SerialLink();
        public byte Slave = 1;
        public ushort RegBase = ReadRegBase;
        public ushort CtrlReg = CtrlRegBase;
        public ushort FreqReg = 2;   // 保留字段：原工程未给出设定频率写帧，不用它下发
        public double Speed = 0;
        public bool Running = false;
        public ushort[] Registers = new ushort[6];
        public string LastError = "";
        public string LastWriteFrame = "";
        public string LastWriteStatus = "未写入";
        public int WriteCount;

        public bool Open(string com, int baud, out string msg)
        {
            return Open(com, baud, Parity.Even, 8, StopBits.One, out msg);
        }

        public bool Open(string com, int baud, Parity par, int bits, StopBits stop, out string msg)
        {
            return Link.Open(com, baud, par, bits, stop, out msg);
        }

        // 原 起动电机启停控制.vi 的 06 写控制字帧（0x6000 = 1 起动 / 5 停车）
        public bool WriteControl(ushort value, string source, out string msg)
        {
            byte[] req = Modbus.BuildWriteSingle(Slave, CtrlReg, value);
            LastWriteFrame = LightShield.Hex(req);
            WriteCount++;
            bool ok;
            if (Link.Simulated)
            {
                if (App.AllowSimData)
                {
                    LastWriteStatus = "数据模拟：已写控制字 " + value.ToString("X4");
                    ok = true;
                }
                else
                {
                    LastWriteStatus = "端口未连接，仅组帧未写硬件";
                    ok = false;
                }
            }
            else
            {
                string m;
                if (!Link.Write(req, req.Length, out m)) { LastError = m; LastWriteStatus = "写串口失败：" + m; ok = false; }
                else
                {
                    byte[] resp = Link.Read(8, 500);
                    ok = resp.Length >= 8 && resp[0] == Slave && resp[1] == 0x06 && Modbus.Check(resp);
                    LastWriteStatus = ok ? "已写控制字 " + value.ToString("X4") : "06 写无响应/CRC 错";
                    if (!ok) LastError = LastWriteStatus;
                }
            }
            msg = (string.IsNullOrEmpty(source) ? "" : source + "：") + LastWriteStatus + "；帧 " + LastWriteFrame;
            return ok;
        }

        private bool WriteReg(ushort reg, ushort value)
        {
            string m;
            return WriteControl(value, "电机寄存器 " + reg.ToString("X4"), out m);
        }

        // 离线自检：原 03 读帧与 06 起动/停车帧逐字节核对
        public static string SelfCheck()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("起动电机 Modbus 帧自检（原 起动电机串口_LV2 / 起动电机启停控制）：");
            byte[] rd = Modbus.BuildRead(1, ReadRegBase, 6);
            byte[] st = Modbus.BuildWriteSingle(1, CtrlRegBase, CtrlStart);
            byte[] sp = Modbus.BuildWriteSingle(1, CtrlRegBase, CtrlStop);
            bool ok = LightShield.Hex(rd) == "01 03 40 00 00 06 D0 08" &&
                      LightShield.Hex(st) == "01 06 60 00 00 01 56 0A" &&
                      LightShield.Hex(sp) == "01 06 60 00 00 05 57 C9";
            sb.AppendLine("  [" + (ok ? "OK" : "FAIL") + "] 读 03 " + LightShield.Hex(rd));
            sb.AppendLine("  [" + (ok ? "OK" : "FAIL") + "] 起动 " + LightShield.Hex(st));
            sb.AppendLine("  [" + (ok ? "OK" : "FAIL") + "] 停车 " + LightShield.Hex(sp));
            sb.AppendLine("起动电机帧合计 " + (ok ? "通过" : "未通过"));
            return sb.ToString();
        }

        // 03 读 6 个连续寄存器（运行频率/设定频率/母线电压/输出电流/输出电压/反馈转速）
        public ushort[] ReadRegisters()
        {
            if (Link.Simulated) return Registers;
            byte[] req = Modbus.BuildRead(Slave, RegBase, (ushort)Registers.Length);
            string m;
            if (!Link.Write(req, req.Length, out m)) { LastError = m; return new ushort[0]; }
            byte[] resp = Link.Read(5 + 2 * Registers.Length, 500);
            if (resp.Length < 5 + 2 * Registers.Length || resp[0] != Slave || resp[1] != 0x03 ||
                resp[2] != 2 * Registers.Length || !Modbus.Check(resp))
            {
                LastError = "03 读无响应/CRC 错";
                return new ushort[0];
            }
            for (int i = 0; i < Registers.Length; i++)
                Registers[i] = (ushort)((resp[3 + 2 * i] << 8) | resp[4 + 2 * i]);
            return Registers;
        }

        public void Start(double percent)
        {
            Speed = percent;
            Running = true;
            string m;
            WriteControl(CtrlStart, "起动电机启停控制", out m);
            VarBus.Set("起动电机.目标转速", percent);
            VarBus.Set("起动电机.运行", true);
        }

        public void Stop()
        {
            Running = false; Speed = 0;
            string m;
            WriteControl(CtrlStop, "起动电机启停控制", out m);
            VarBus.Set("起动电机.目标转速", 0.0);
            VarBus.Set("起动电机.运行", false);
        }

        public void Poll()
        {
            if (Link.Simulated)
            {
                // 实时模式电机没连上：转速记 0，不生成模拟值；只有数据模拟模式才填充
                if (!App.AllowSimData)
                {
                    VarBus.Set("起动电机.实际转速", 0.0);
                    return;
                }
                double t = Environment.TickCount / 1000.0;
                double shown = Running ? Speed * (0.85 + 0.15 * Math.Sin(t)) : 0;
                VarBus.Set("起动电机.实际转速", shown);
                Registers[0] = (ushort)Math.Round(shown * 100);
                Registers[1] = (ushort)Math.Round(Speed * 100);
                return;
            }
            ushort[] r = ReadRegisters();
            if (r.Length == 0) { VarBus.Set("起动电机.实际转速", 0.0); return; }
            // 原 起动电机数据解析.vi 常量：/10 /10 /10 /100 /1 ×10
            VarBus.Set("起动电机.运行频率(Hz)", (double)r[0] / 10.0, "Hz", "起动电机");
            VarBus.Set("起动电机.设定频率(Hz)", (double)r[1] / 10.0, "Hz", "起动电机");
            VarBus.Set("起动电机.母线电压(V)", (double)r[2] / 10.0, "V", "起动电机");
            VarBus.Set("起动电机.输出电流(A)", (double)r[3] / 100.0, "A", "起动电机");
            VarBus.Set("起动电机.输出电压(V)", (double)r[4] / 1.0, "V", "起动电机");
            VarBus.Set("起动电机.反馈转速", (double)r[5] * 10.0, "", "起动电机");
            VarBus.Set("起动电机.实际转速", (double)r[5] * 10.0);
        }
    }

    // 设备集合：统一创建、连接、轮询、关闭
    public static class Devices
    {
        public static readonly TdkPower Power = new TdkPower();
        public static readonly LightShield Shield = new LightShield();
        public static readonly StarterMotor Motor = new StarterMotor();
        public static SerialLink Riu4B = new SerialLink();
        public static SerialLink Riu4C = new SerialLink();
        public static bool Opened = false;

        public static string ConnectAll()
        {
            StringBuilder sb = new StringBuilder();
            string m;

            // 缺省端口取 accdb [01 串口配置]，INI [串口] 显式项优先
            string comPower = App.IniGet("串口", "电源");
            if (string.IsNullOrEmpty(comPower)) comPower = App.IniGet("Serial", "Power");
            if (string.IsNullOrEmpty(comPower)) comPower = AccdbConfig.Com3("程控电源", "APSC电源控制", "COM11");
            Power.Open(comPower, out m); sb.AppendLine("电源 " + m);

            string comShield = App.IniGet("串口", "光盾");
            if (string.IsNullOrEmpty(comShield)) comShield = AccdbConfig.Com3("光盾", "PORT4", "COM10");
            Shield.Open(comShield, AccdbConfig.Baud3("光盾", "PORT4", "COM10", 38400), 1, out m); sb.AppendLine("光盾 " + m);

            // 01 串口配置 PORT7 = COM13 115200 8E1；起动电机串口_LV2.vi 默认 COM13
            string comMotor = App.IniGet("串口", "电机");
            if (string.IsNullOrEmpty(comMotor)) comMotor = AccdbConfig.Com3("电机", "PORT7", "COM13");
            Motor.Open(comMotor, AccdbConfig.Baud3("电机", "PORT7", "COM13", 115200), out m); sb.AppendLine("电机 " + m);

            string comB = App.IniGet("串口", "RIU4B");
            if (string.IsNullOrEmpty(comB)) comB = AccdbConfig.Com3("RIU4B", "4B", "COM7");
            Riu4B.Open(comB, 115200, Parity.Even, 8, StopBits.One, out m); sb.AppendLine("RIU4B " + m);

            string comC = App.IniGet("串口", "RIU4C");
            if (string.IsNullOrEmpty(comC)) comC = AccdbConfig.Com3("RIU4C", "4C", "COM8");
            Riu4C.Open(comC, 115200, Parity.Even, 8, StopBits.One, out m); sb.AppendLine("RIU4C " + m);

            Opened = true;
            App.Log(sb.ToString());
            return sb.ToString();
        }

        public static void Poll()
        {
            Power.Poll();
            Motor.Poll();
            ushort v = Shield.ReadRegister(0);
            VarBus.Set("光盾.寄存器0", (double)v);
        }

        public static void CloseAll()
        {
            Power.Link.Close();
            Shield.Link.Close();
            Motor.Link.Close();
            Riu4B.Close();
            Riu4C.Close();
            Opened = false;
        }

        public static string StatusText()
        {
            return string.Format("电源:{0} 光盾:{1} 电机:{2} RIU4B:{3} RIU4C:{4}",
                Power.Link.Simulated ? "模拟" : "在线",
                Shield.Link.Simulated ? "模拟" : "在线",
                Motor.Link.Simulated ? "模拟" : "在线",
                Riu4B.Simulated ? "模拟" : "在线",
                Riu4C.Simulated ? "模拟" : "在线");
        }
    }
}
