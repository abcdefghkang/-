using System;
using System.Collections.Generic;

namespace ProductCtrl
{
    // ============================================================
    // 模拟数据引擎：把界面登记的所有字段按名称生成合理模拟值
    // 目的：模拟模式下界面没有空白框，接近真实运行状态
    // ============================================================
    public static class SimEngine
    {
        private static readonly Random Rnd = new Random(20261212);
        private static readonly object RndLock = new object();

        // 进程累计试验时间（秒），模拟从上电起持续增加
        private static double simSeconds = 0;

        public static void Tick(int k, double dtSec)
        {
            simSeconds += dtSec;
            lock (RndLock)
            {
                // 1) 数值/文本类字段
                foreach (string key in Ui.ValueKeys)
                    VarBus.Set(key, BuildValue(key, k));

                // 2) LED 字段
                foreach (string key in Ui.LedKeys)
                    VarBus.Set(key, BuildLed(key, k));
            }

            // 3) 状态文本 / 故障文本（文本框）
            VarBus.Set("状态文本", BuildStatusText(k));
            VarBus.Set("故障文本", BuildFaultText(k));
            VarBus.Set("系统故障码缓存", BuildFaultText(k));
            VarBus.Set("计时显示", TimeSpan.FromSeconds((int)simSeconds).ToString(@"hh\:mm\:ss"));
            VarBus.Set("T协议", "T:" + Hex4(k * 7 + 0x2001));
            VarBus.Set("R协议", "R:" + Hex4(k * 5 + 0x1001));
            VarBus.Set("APS系统命令", CmdText(k));

            // 4) 曲线 10 路（与原曲线界面绑定名一致）
            VarBus.Set("APU转速(%)", 92 + 4 * Math.Sin(k / 18.0));
            VarBus.Set("EPU转速(%)", 87 + 5 * Math.Sin(k / 22.0 + 1));
            VarBus.Set("APU排气温度(℃)", 410 + 25 * Math.Sin(k / 28.0));
            VarBus.Set("EPU排气温度(℃)", 375 + 20 * Math.Sin(k / 26.0 + 2));
            VarBus.Set("滑油压力(kPa)", 248 + 14 * Math.Sin(k / 16.0));
            VarBus.Set("滑油温度(℃)", 84 + 6 * Math.Sin(k / 32.0));
            VarBus.Set("燃油压力(kPa)", 300 + 16 * Math.Sin(k / 20.0));
            VarBus.Set("EPU管路压力(kPa)", 178 + 11 * Math.Sin(k / 24.0));
            VarBus.Set("左ATS转速(%)", 68 + 7 * Math.Sin(k / 14.0));
            VarBus.Set("右ATS转速(%)", 70 + 7 * Math.Sin(k / 15.0 + 1));
            VarBus.Set("试验时间", TestSession.ElapsedSeconds, "s", "试验计时");
            VarBus.Set("计时（s）", simSeconds, "s", "仿真引擎");
        }

        private static string Hex4(int v) { return (v & 0xFFFF).ToString("X4"); }
        private static int R(int min, int max) { return Rnd.Next(min, max + 1); }

        // 主界面「协议版本」显示文本：取当前载入版本键对应的规则名称。
        // 例：键 1B → "控制器-1B（098）版本协议"；键 全 → "控制器-1A（090）版本协议"。
        // 读库失败时退回版本键本身，绝不显示与协议无关的 "2019 / 2034"。
        private static string CurrentVersionText()
        {
            try { return CommHub.ProtocolVersionDisplayName(); }
            catch { return "全"; }
        }

        // 按字段名称判断量纲，生成显示值：数值型返回 double（界面自动补单位），字/时间返回 string
        private static object BuildValue(string key, int k)
        {
            // 转速保护上下限是人工设定值，不参与仿真（原来两项都被算成同一个转速值）
            if (key == "转速保护下限" || key == "转速保护上限") return 0.0;

            // 状态字 / 故障字 / 命令字 / 有效字 / 数据包 / 报文 → 十六进制
            if (Has(key, "状态字") || Has(key, "故障字") || Has(key, "故障码") ||
                Has(key, "命令字") || Has(key, "有效字") || Has(key, "确认字") ||
                Has(key, "数据包") || Has(key, "包头") || Has(key, "HMC码") ||
                Has(key, "Rec4") || Has(key, "附加数据段") || Has(key, "连锁状态") ||
                Has(key, "工作状态") || Has(key, "在线加载"))
                return Hex4(k * 37 + key.Length * 11 + 0x2100);

            // 日期/时间分量（字符串，避免显示成 2026.00）
            DateTime now = DateTime.Now;
            if (key == "年") return now.Year.ToString("0000");
            if (key == "月") return now.Month.ToString("00");
            if (key == "日") return now.Day.ToString("00");
            if (key == "时") return now.Hour.ToString("00");
            if (key == "分") return now.Minute.ToString("00");
            if (key == "秒") return now.Second.ToString("00");
            // ATS 起动时间设定值：人工设定的常数
            if (Has(key, "起动时间设置")) return 30.0;
            if (Has(key, "试验时间") || Has(key, "计时") || Has(key, "时间"))
                return TestSession.ElapsedSeconds;
            // 上电时刻：显示成计时串，而不是一个莫名的小数
            if (Has(key, "时刻"))
                return TimeSpan.FromSeconds((int)simSeconds).ToString(@"hh\:mm\:ss");

            // 温度
            if (Has(key, "温度"))
                return 390 + 30 * Math.Sin(k / 25.0 + key.Length);
            // 压力
            if (Has(key, "压力"))
                return 230 + 40 * Math.Sin(k / 19.0 + key.Length);
            // 转速 / 位置 / 开度
            if (Has(key, "转速") || Has(key, "位置") || Has(key, "开度"))
                return 75 + 20 * Math.Sin(k / 17.0 + key.Length);
            // 电压
            if (Has(key, "电压"))
                return 27.5 + 1.5 * Math.Sin(k / 12.0);
            // 电流
            if (Has(key, "电流"))
                return 3.2 + 1.1 * Math.Sin(k / 14.0 + 1);
            // 频率
            if (Has(key, "频率"))
                return 400 + 20 * Math.Sin(k / 16.0);
            // 计数
            if (Has(key, "计数") || Has(key, "次数"))
                return (int)(k % 10000);
            // 伺服阀 / 百分比
            if (Has(key, "伺服阀") || Has(key, "%"))
                return 45 + 25 * Math.Sin(k / 13.0 + key.Length);
            // SN / ID
            if (key == "SN" || Has(key, "SN"))
                return "SN" + (1200 + R(1, 99)).ToString("0000");
            // 协议版本：显示当前实际载入的版本（与原工程版本选择一一对应）。
            // 旧实现硬编码 "2019 / 2034"，与用户选的 1B/128/20A 等不一致；
            // 这里按「协议版本加载」的当前键从可编辑规则表取显示名称，随选择实时联动。
            if (Has(key, "协议版本")) return CurrentVersionText();
            // 其它默认值
            return 50 + 30 * Math.Sin(k / 21.0 + key.Length);
        }

        // LED：按名称决定常亮/闪烁/熄灭，模拟真实状态
        private static bool BuildLed(string key, int k)
        {
            // 试验状态是操作员控件（点击启停试验），不参与仿真，否则会把真人操作冲掉
            if (key == "试验状态" || key == "试 验 状 态") return TestSession.Running;
            if (Has(key, "未开始试验") || Has(key, "停止") || Has(key, "关")) return false;
            if (Has(key, "故障") && !Has(key, "故障复位"))
                return ((k / 20) % 5) == 0;      // 偶发故障
            if (Has(key, "PBIT") || Has(key, "MBIT"))
                return ((k / 15) % 4) != 0;
            if (Has(key, "通讯丢失"))
                return false;
            if (Has(key, "空中") || Has(key, "地面") || Has(key, "WOW"))
                return (k / 30) % 2 == 0;
            // 大多数状态 LED 常亮
            return true;
        }

        private static string BuildStatusText(int k)
        {
            return "[" + DateTime.Now.ToString("HH:mm:ss") + "] 系统运行正常\r\n" +
                   "试验阶段: APU 起动过程\r\n" +
                   "循环计数: " + (k % 100000) + "\r\n" +
                   "总线状态: 2019/4C 通讯正常\r\n" +
                   "最近事件: 参数刷新 " + k % 1000;
        }

        private static string BuildFaultText(int k)
        {
            if ((k / 40) % 6 == 0)
                return "[" + DateTime.Now.ToString("HH:mm:ss") + "] 一般故障: 转速传感器2偏差过大\r\n" +
                       "处理: 已记录，不影响试验继续";
            return "[" + DateTime.Now.ToString("HH:mm:ss") + "] 无故障\r\n" +
                   "故障记录: 0 条活动故障";
        }

        private static string CmdText(int k)
        {
            string[] cmds = { "无命令", "辅助动力自动起动请求", "辅助动力停车请求", "故障复位", "维护模式" };
            return cmds[(k / 25) % cmds.Length];
        }

        private static bool Has(string s, string sub)
        {
            return s != null && s.IndexOf(sub, StringComparison.Ordinal) >= 0;
        }
    }
}
