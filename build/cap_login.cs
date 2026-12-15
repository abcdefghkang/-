using System;
using System.Drawing;
using System.Windows.Forms;
using ProductCtrl;
class CapLogin
{
    [STAThread]
    static void Main(string[] a)
    {
        Application.EnableVisualStyles();
        string m; InitModule.Run(out m);
        Form f = new LoginForm();
        f.StartPosition = FormStartPosition.Manual;
        f.Location = new Point(0,0);
        f.Show();
        Application.DoEvents();
        System.Threading.Thread.Sleep(300);
        Application.DoEvents();
        Bitmap b = new Bitmap(f.Width, f.Height);
        f.DrawToBitmap(b, new Rectangle(0,0,f.Width,f.Height));
        b.Save(a.Length>0?a[0]:"login.png", System.Drawing.Imaging.ImageFormat.Png);
        Console.WriteLine("login captured " + b.Width + "x" + b.Height);
    }
}
