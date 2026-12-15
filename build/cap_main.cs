using System;
using System.Drawing;
using System.Windows.Forms;
using ProductCtrl;
class CapMain
{
    [STAThread]
    static void Main(string[] a)
    {
        Application.EnableVisualStyles();
        string m1,m2; InitModule.Run(out m1); ProtocolRepo.Load(out m2);
        App.SimulateMode = true;
        App.CurrentUser = new UserInfo(); App.CurrentUser.Name="admin"; App.CurrentUser.Right="管理员";
        FaithfulMainForm f = new FaithfulMainForm();
        f.Show();
        DateTime end = DateTime.Now.AddSeconds(3);
        while (DateTime.Now < end) { Application.DoEvents(); System.Threading.Thread.Sleep(50); }
        Bitmap b = new Bitmap(f.Width, f.Height);
        f.DrawToBitmap(b, new Rectangle(0,0,f.Width,f.Height));
        b.Save(a.Length>0?a[0]:"main.png", System.Drawing.Imaging.ImageFormat.Png);
        Console.WriteLine("main captured " + b.Width + "x" + b.Height);
        f.Close();
    }
}
