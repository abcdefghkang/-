using System;
using System.Drawing;
using System.Windows.Forms;
using ProductCtrl;
class Capture
{
    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        string m1,m2; InitModule.Run(out m1); ProtocolRepo.Load(out m2);
        ProtocolRepo.Simulate(5);
        Form f = new Form();
        f.Text = "429信号界面预览";
        f.Size = new Size(1200, 760);
        SignalPanel sp = new SignalPanel();
        sp.Dock = DockStyle.Fill;
        f.Controls.Add(sp);
        f.Show();
        Application.DoEvents();
        System.Threading.Thread.Sleep(500);
        Application.DoEvents();
        Bitmap bmp = new Bitmap(f.Width, f.Height);
        f.DrawToBitmap(bmp, new Rectangle(0,0,f.Width,f.Height));
        bmp.Save("C:/Users/heiyashi/Desktop/161/产品测控软件/CSharpRewrite/429信号界面预览.png", System.Drawing.Imaging.ImageFormat.Png);
        Console.WriteLine("captured");
    }
}
