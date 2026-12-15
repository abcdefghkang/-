using System;
using ProductCtrl;

// 429 编解码 + 协议信号加载回归测试
class Test429
{
    static int pass = 0, fail = 0;
    static void Check(string name, bool ok, string detail)
    {
        if (ok) { pass++; Console.WriteLine("[PASS] " + name + "  " + detail); }
        else { fail++; Console.WriteLine("[FAIL] " + name + "  " + detail); }
    }

    static void Main()
    {
        // 1. Label 位反转往返
        int[] labels = { Convert.ToInt32("072",8), Convert.ToInt32("205",8), Convert.ToInt32("150",8), Convert.ToInt32("041",8), Convert.ToInt32("272",8) };
        foreach (int lab in labels)
        {
            uint bits = Arinc429.LabelToBits(lab);
            int back = Arinc429.BitsToLabel(bits);
            Check("Label反转 " + lab, lab == back, "oct(" + lab + ") -> bits -> " + back);
        }

        // 2. 构造字 -> 解出 label/SSM/SDI
        int lab205 = Convert.ToInt32("205",8);
        uint w = Arinc429.BuildWord(lab205, 1, 1000, 0, 3);
        Check("构造字Label", Arinc429.BitsToLabel(w) == lab205, Arinc429.ToHex(w) + " label=" + Arinc429.BitsToLabel(w));
        Check("构造字SSM", Arinc429.SSM(w) == 3, "SSM=" + Arinc429.SSM(w));
        Check("构造字SDI", Arinc429.SDI(w) == 1, "SDI=" + Arinc429.SDI(w));

        // 3. 奇校验：构造的字校验必须正确
        Check("奇校验位", Arinc429.ParityOk(w), Arinc429.ToBits(w) + " parityOk=" + Arinc429.ParityOk(w));

        // 4. BNR 解码往返：数据1000 * lsb 0.25 = 250
        double decoded = Arinc429.DecodeBNR(w, 0.25);
        Check("BNR解码", Math.Abs(decoded - 250) < 0.01, "decode=" + decoded + " (期望250)");

        // 5. 篡改一位 -> 校验失败
        uint bad = w ^ 0x00000400;
        Check("校验错误检测", !Arinc429.ParityOk(bad), "篡改后 parityOk=" + Arinc429.ParityOk(bad));

        // 6. 协议信号加载
        string pmsg;
        bool ok = ProtocolRepo.Load(out pmsg);
        Check("协议信号加载", ok && ProtocolRepo.Signals.Count == 91, pmsg);
        Check("RX信号数", ProtocolRepo.CountRx == 16, "RX=" + ProtocolRepo.CountRx);
        Check("TX信号数", ProtocolRepo.CountTx == 75, "TX=" + ProtocolRepo.CountTx);

        // 7. 收到一个 429 字 -> 找到 RX 信号并解码
        uint rxword = Arinc429.BuildWord(lab205, 1, 2000, 0, 3); // 飞机马赫数 lsb=0.000015625
        ArincSignal sig = ProtocolRepo.OnWord(rxword);
        Check("RX字解码", sig != null && sig.Label == lab205, sig == null ? "null" : sig.Name + " val=" + sig.Value);
        Check("RX写入VarBus", VarBus.Get("429_RX_205") != null, "VarBus[429_RX_205]=" + VarBus.Get("429_RX_205"));

        // 8. 仿真写值
        ProtocolRepo.Simulate(1);
        Check("仿真更新", ProtocolRepo.Signals[0].Version > 0, "ver=" + ProtocolRepo.Signals[0].Version);

        Console.WriteLine("\n总计: " + pass + " PASS / " + fail + " FAIL");
        Environment.Exit(fail == 0 ? 0 : 1);
    }
}
