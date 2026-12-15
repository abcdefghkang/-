using System;
using System.Drawing;
using System.Windows.Forms;
using ProductCtrl;
class CaptureUI
{
    [STAThread]
    static void Main(string[] args)
    {
        Application.EnableVisualStyles();
        string m1,m2; InitModule.Run(out m1); ProtocolRepo.Load(out m2);
        string which = args.Length>0 ? args[0] : "riu";
        string outp = args.Length>1 ? args[1] : "preview.png";
        Form f = new Form();
        f.Text = "UI预览 - " + which;
        f.AutoScaleMode = AutoScaleMode.None;
        f.Size = new Size(1920, 1000);
        f.StartPosition = FormStartPosition.Manual;
        f.Location = new Point(0,0);
        Control panel;
        int tabIndex = -1;
        if (which=="riu") panel = new RiuMainPanel();
        else if (which=="riu2") { panel = new RiuMainPanel(); tabIndex = 1; }
        else if (which=="riu3") { panel = new RiuMainPanel(); tabIndex = 3; }
        else if (which=="riustate") { panel = new RiuMainPanel(); tabIndex = 2; }
        else if (which=="riuloop") { panel = new RiuMainPanel(); tabIndex = 8; }
        else if (which=="riumotor") { panel = new RiuMainPanel(); tabIndex = 10; }
        else if (which=="monitor") panel = new MonitorPanel();
        else if (which=="curve") panel = new CurveFaithfulPanel();
        else if (which=="calib") panel = new CalibFaithfulPanel();
        else if (which=="429") panel = new Comm429FaithfulPanel();
        else panel = new RiuMainPanel();
        panel.Dock = DockStyle.Fill;
        f.Controls.Add(panel);
        f.Show();
        Application.DoEvents();

        // 切换到指定选项卡，验证页可打开
        if (tabIndex >= 0)
        {
            foreach (Control c in panel.Controls)
            {
                TabControl tc = c as TabControl;
                if (tc != null && tc.TabPages.Count > tabIndex) { tc.SelectedIndex = tabIndex; break; }
            }
            Application.DoEvents();
        }

        // 灌入模拟数据（跑 12 帧，约等同界面运行 1.5 秒）
        for (int k = 1; k <= 12; k++) { SimEngine.Tick(k, 0.12); ProtocolRepo.Simulate(k); }
        // 触发各面板刷新
        System.Reflection.MethodInfo rv = panel.GetType().GetMethod("RefreshValues");
        if (rv != null) rv.Invoke(panel, null);
        Application.DoEvents();
        System.Threading.Thread.Sleep(400);
        Application.DoEvents();
        Bitmap bmp = new Bitmap(f.Width, f.Height);
        f.DrawToBitmap(bmp, new Rectangle(0,0,f.Width,f.Height));
        bmp.Save(outp, System.Drawing.Imaging.ImageFormat.Png);
        Console.WriteLine("captured " + which + " -> " + outp);
    }
}
