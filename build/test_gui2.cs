using System;
using System.Windows.Forms;
using ProductCtrl;

// GUI 冒烟：确认新增 429 信号页签能构建、91 行信号能显示
class TestGui2
{
    static int p = 0, f = 0;
    static void Ck(string n, bool ok, string d)
    { if (ok) { p++; Console.WriteLine("[PASS] " + n + " " + d); } else { f++; Console.WriteLine("[FAIL] " + n + " " + d); } }

    static void Main()
    {
        string m1, m2;
        InitModule.Run(out m1);
        ProtocolRepo.Load(out m2);

        SignalPanel sp = new SignalPanel();
        Ck("SignalPanel构建", sp != null && sp.Controls.Count > 0, "控件数=" + sp.Controls.Count);

        // 找 DataGridView
        DataGridView dg = null;
        foreach (Control c in sp.Controls) if (c is DataGridView) dg = (DataGridView)c;
        Ck("信号表格存在", dg != null, dg == null ? "null" : "列数=" + dg.Columns.Count);
        if (dg != null)
        {
            Ck("91行信号显示", dg.Rows.Count == 91, "行数=" + dg.Rows.Count);
            Ck("11列定义", dg.Columns.Count == 11, "列数=" + dg.Columns.Count);
        }

        // 主窗体（不显示，仅构建）
        MainForm mf = new MainForm();
        Ck("主窗体构建", mf != null, "标题=" + mf.Text);
        TabControl tab = null;
        foreach (Control c in mf.Controls) if (c is TabControl) tab = (TabControl)c;
        Ck("页签数=5", tab != null && tab.TabPages.Count == 5, tab == null ? "null" : "页签=" + tab.TabPages.Count);
        if (tab != null)
        {
            bool has429 = false;
            foreach (TabPage tp in tab.TabPages) if (tp.Text.Contains("429")) has429 = true;
            Ck("含429协议信号页签", has429, "");
        }

        Console.WriteLine("\n总计: " + p + " PASS / " + f + " FAIL");
        Environment.Exit(f == 0 ? 0 : 1);
    }
}
