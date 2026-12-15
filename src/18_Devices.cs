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
            byte[] f = new byte[8];
            f[0] = slave; f[1] = 0x10;
            f[2] = (byte)(reg >> 8); f[3] = (byte)reg;
            f[4] = 0; f[5] = 1;
            f[6] = (byte)(value >> 8); f[7] = (byte)value;
            byte[] full = new byte[9];
            Array.Copy(f, full, 6);
            full[6] = 2;
            full[7] = (byte)(value >> 8); full[8] = (byte)value;
            ushort crc = Crc16(full, 7);
            byte[] outp = new byte[9];
            Array.Copy(full, outp, 7);
            outp[7] = (byte)crc; outp[8] = (byte)(crc >> 8);
            return outp;
        }

        public static bool Check(byte[] frame)
        {
            if (frame == null || frame.Length < 4) return false;
            ushort crc = Crc16(frame, frame.Length - 2);
            ushort got = (ushort)(frame[frame.Length - 2] | (frame[frame.Length - 1] << 8));
            return crc == got;
        }
    }

    // TDK GENH-40-19-1P200 程控电源（COM11 9600）
    public sealed class TdkPower
    {
        public readonly SerialLink Link = new SerialLink();
        public double SetVoltage = 28.0;
        public double SetCurrent = 5.0;
        public double MeasVoltage = 28.0;
        public double MeasCurrent = 0.0;
        public bool Output = false;

        public bool Open(string com, out string msg)
        {
            return Link.Open(com, 9600, Parity.None, 8, StopBits.One, out msg);
        }

        private void Send(string cmd)
        {
            string line = cmd + "\r";
            byte[] b = Encoding.ASCII.GetBytes(line);
            string m;
            Link.Write(b, b.Length, out m);
        }

        public void Apply()
        {
            if (Link.Simulated) { MeasVoltage = Output ? SetVoltage : 0; MeasCurrent = Output ? SetCurrent * 0.6 : 0; return; }
            Send(string.Format(CultureInfo.InvariantCulture, "VOLT {0:F2}", SetVoltage));
            Send(string.Format(CultureInfo.InvariantCulture, "CURR {0:F2}", SetCurrent));
            Send(Output ? "OUTP ON" : "OUTP OFF");
        }

        public void Poll()
        {
            if (Link.Simulated)
            {
                double t = Environment.TickCount / 1000.0;
                MeasVoltage = Output ? SetVoltage + 0.05 * Math.Sin(t) : 0;
                MeasCurrent = Output ? SetCurrent * 0.6 + 0.02 * Math.Sin(t * 1.7) : 0;
            }
            else
            {
                Send("MEAS:VOLT?");
                byte[] r = Link.Read(32, 400);
                double v; if (double.TryParse(Encoding.ASCII.GetString(r).Trim('\r', '\n', ' '), NumberStyles.Any, CultureInfo.InvariantCulture, out v)) MeasVoltage = v;
                Send("MEAS:CURR?");
                r = Link.Read(32, 400);
                double a; if (double.TryParse(Encoding.ASCII.GetString(r).Trim('\r', '\n', ' '), NumberStyles.Any, CultureInfo.InvariantCulture, out a)) MeasCurrent = a;
            }
            VarBus.Set("APSC供电电压(V)", MeasVoltage, "V", "TDK电源");
            VarBus.Set("APSC供电电流(A)", MeasCurrent, "A", "TDK电源");
            VarBus.Set("APSC电源", Output, "bool", "TDK电源");
        }
    }

    // 光盾设备：Modbus RTU（03 读 / 10 写）
    public sealed class LightShield
    {
        public readonly SerialLink Link = new SerialLink();
        public byte Slave = 1;
        public ushort[] Registers = new ushort[16];

        public bool Open(string com, byte slave, out string msg)
        {
            Slave = slave;
            return Link.Open(com, 9600, Parity.None, 8, StopBits.One, out msg);
        }

        public ushort ReadRegister(ushort reg)
        {
            if (Link.Simulated)
            {
                int idx = reg % 16;
                Registers[idx] = (ushort)((Environment.TickCount / 100 + reg) % 1000);
                return Registers[idx];
            }
            byte[] req = Modbus.BuildRead(Slave, reg, 1);
            string m;
            Link.Write(req, req.Length, out m);
            byte[] resp = Link.Read(7, 500);
            if (resp.Length >= 7 && Modbus.Check(resp)) return (ushort)((resp[3] << 8) | resp[4]);
            return 0;
        }

        public bool WriteRegister(ushort reg, ushort value)
        {
            if (Link.Simulated) { Registers[reg % 16] = value; return true; }
            byte[] req = Modbus.BuildWrite(Slave, reg, value);
            string m;
            if (!Link.Write(req, req.Length, out m)) return false;
            byte[] resp = Link.Read(8, 500);
            return resp.Length >= 8 && Modbus.Check(resp);
        }
    }

    // 起动电机控制器：Init / Write / Read / Close
    public sealed class StarterMotor
    {
        public readonly SerialLink Link = new SerialLink();
        public double Speed = 0;
        public bool Running = false;

        public bool Open(string com, int baud, out string msg)
        {
            return Link.Open(com, baud, Parity.None, 8, StopBits.One, out msg);
        }

        public void Start(double percent)
        {
            Speed = percent;
            Running = true;
            if (!Link.Simulated)
            {
                string cmd = string.Format(CultureInfo.InvariantCulture, "RUN {0:F1}\r", percent);
                byte[] b = Encoding.ASCII.GetBytes(cmd);
                string m; Link.Write(b, b.Length, out m);
            }
            VarBus.Set("起动电机.目标转速", percent);
            VarBus.Set("起动电机.运行", true);
        }

        public void Stop()
        {
            Running = false; Speed = 0;
            if (!Link.Simulated)
            {
                byte[] b = Encoding.ASCII.GetBytes("STOP\r");
                string m; Link.Write(b, b.Length, out m);
            }
            VarBus.Set("起动电机.目标转速", 0.0);
            VarBus.Set("起动电机.运行", false);
        }

        public void Poll()
        {
            if (Link.Simulated)
            {
                double t = Environment.TickCount / 1000.0;
                double shown = Running ? Speed * (0.85 + 0.15 * Math.Sin(t)) : 0;
                VarBus.Set("起动电机.实际转速", shown);
            }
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

            string comPower = App.IniGet("串口", "电源") ;
            if (string.IsNullOrEmpty(comPower)) comPower = App.IniGet("Serial", "Power");
            if (string.IsNullOrEmpty(comPower)) comPower = "COM11";
            Power.Open(comPower, out m); sb.AppendLine("电源 " + m);

            string comShield = App.IniGet("串口", "光盾");
            if (string.IsNullOrEmpty(comShield)) comShield = "COM10";
            Shield.Open(comShield, 1, out m); sb.AppendLine("光盾 " + m);

            string comMotor = App.IniGet("串口", "电机");
            if (string.IsNullOrEmpty(comMotor)) comMotor = "COM9";
            Motor.Open(comMotor, 9600, out m); sb.AppendLine("电机 " + m);

            string comB = App.IniGet("串口", "RIU4B");
            if (string.IsNullOrEmpty(comB)) comB = "COM7";
            Riu4B.Open(comB, 115200, Parity.Even, 8, StopBits.One, out m); sb.AppendLine("RIU4B " + m);

            string comC = App.IniGet("串口", "RIU4C");
            if (string.IsNullOrEmpty(comC)) comC = "COM8";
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
