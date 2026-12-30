using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Threading;
using System.Runtime.InteropServices;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyTitle("Shoot")]
[assembly: System.Reflection.AssemblyProduct("Shoot")]

internal static class Program
{
    [DllImport("user32.dll")]
    private static extern bool SetProcessDpiAwarenessContext(IntPtr context);

    [DllImport("user32.dll")]
    private static extern bool SetProcessDPIAware();

    [STAThread]
    private static void Main(string[] args)
    {
        try { SetProcessDpiAwarenessContext(new IntPtr(-4)); }
        catch (EntryPointNotFoundException) { SetProcessDPIAware(); }
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        if (args.Length == 1 && args[0] == "--test")
        {
            using (Bitmap original = new Bitmap(12, 8))
            {
                original.SetPixel(4, 3, Color.Magenta);
                using (Bitmap crop = original.Clone(new Rectangle(4, 3, 5, 4), PixelFormat.Format32bppArgb))
                using (var buffer = new System.IO.MemoryStream())
                {
                    crop.Save(buffer, ImageFormat.Png);
                    buffer.Position = 0;
                    using (var png = new Bitmap(buffer))
                        Environment.ExitCode = png.Size == new Size(5, 4) &&
                            png.GetPixel(0, 0).ToArgb() == Color.Magenta.ToArgb() ? 0 : 1;
                }
            }
            return;
        }
        bool startInTray = args.Length == 1 && args[0] == "--tray";
        using (var showSettings = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\MeuPrint.ShowSettings"))
        {
            bool firstInstance;
            using (var instance = new Mutex(false, @"Local\MeuPrint.Instance", out firstInstance))
            {
                if (!firstInstance)
                {
                    if (!startInTray) showSettings.Set();
                    return;
                }
                using (var window = new PrintWindow())
                {
                    window.PrepareWindowHandle();
                    RegisteredWaitHandle listener = ThreadPool.RegisterWaitForSingleObject(showSettings,
                        delegate { window.RequestSettings(); }, null, Timeout.Infinite, false);
                    try
                    {
                        if (startInTray) RunInTray(window);
                        else Application.Run(window);
                    }
                    finally { listener.Unregister(null); }
                }
            }
        }
    }

    private static void RunInTray(PrintWindow window)
    {
        // WinForms automatically shows ApplicationContext.MainForm when the message loop starts.
        using (var context = new ApplicationContext())
        {
            window.FormClosed += delegate { context.ExitThread(); };
            window.StartInTray();
            Application.Run(context);
        }
    }
}
