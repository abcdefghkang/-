using System;
using System.IO;
using System.Text;

namespace ProductCtrl
{
    // 全链路自检：初始化 -> 429/422/IO 载入 -> 模拟采集 100 帧 -> 关键值抽查
    internal static class TestAll
    {
        private static void Main()
        {
            App.ExeDir = AppDomain.CurrentDomain.BaseDirectory;
            StringBuilder sb = new StringBuilder();

            string m;
            bool init = InitModule.Run(out m);
            sb.AppendLine("[初始化] " + init + "  " + m);

            bool p429 = ProtocolRepo.Load(out m);
            sb.AppendLine("[429] " + p429 + "  " + m);
            bool p422 = RiuProtocol.Load(out m);
            sb.AppendLine("[422] " + p422 + "  " + m);
            bool io = IoConfig.Load(out m);
            sb.AppendLine("[IO] " + io + "  " + m);

            if (p422)
            {
                int[] ids = RiuProtocol.MsgIds;
                sb.AppendLine("[422报文] " + ids.Length + " 个");
                for (int i = 0; i < ids.Length; i++)
                    sb.AppendLine("   Msg" + ids[i] + " 字节=" + RiuProtocol.BytesOf(ids[i])
                        + " 字段=" + RiuProtocol.FieldsOf(ids[i]).Count);
            }

            if (io)
            {
                sb.AppendLine("[IO通道] AI=" + IoConfig.Ai.Count + " DI=" + IoConfig.Di.Count
                    + " AO=" + IoConfig.Ao.Count + " DO=" + IoConfig.Do.Count
                    + " 合计=" + IoConfig.Total);
            }

            // 模拟采集 100 帧
            for (int k = 1; k <= 100; k++)
            {
                ProtocolRepo.Simulate(k);
                RiuProtocol.Simulate(k);
                PxiLink.Poll(k);
                if (k % 5 == 0) Devices.Poll();
            }
            sb.AppendLine("[模拟] 已跑 100 帧");

            string[] probe = new string[] {
                "APU转速", "APSC供电电压", "起动电机.实际转速", "程控电源.电压",
                "光盾.寄存器0", "PXI.采集路数", "PXI.帧计数"
            };
            for (int i = 0; i < probe.Length; i++)
            {
                object v = VarBus.Get(probe[i]);
                sb.AppendLine("   " + probe[i] + " = " + (v == null ? "(无)" : v.ToString()));
            }

            if (IoConfig.Ai.Count > 0)
            {
                SignalDef s = IoConfig.Ai[0];
                sb.AppendLine("[量程换算] " + s.Name + " raw=" + s.AiMin + " -> "
                    + IoConfig.Scale(s, s.AiMin).ToString("F2") + " " + s.Unit
                    + " ；满量程 raw=" + s.AiMax + " -> " + IoConfig.Scale(s, s.AiMax).ToString("F2"));
            }

            sb.AppendLine("[PXI] " + PxiLink.StatusText());
            sb.AppendLine("[设备] " + Devices.StatusText());
            sb.AppendLine("[全局变量] " + VarBus.Count + " 个");

            File.WriteAllText(Path.Combine(App.ExeDir, "selftest_all.txt"), sb.ToString(), Encoding.UTF8);
        }
    }
}
