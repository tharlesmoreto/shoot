using System;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyTitle("Shoot Installer")]
[assembly: System.Reflection.AssemblyProduct("Shoot")]

internal static class InstallerProgram
{
    [DllImport("user32.dll")]
    private static extern bool SetProcessDpiAwarenessContext(IntPtr context);

    [STAThread]
    private static void Main(string[] args)
    {
        try { SetProcessDpiAwarenessContext(new IntPtr(-4)); }
        catch (EntryPointNotFoundException) { }
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        if (args.Length == 0 && String.Equals(Path.GetFileName(Application.ExecutablePath),
            Installation.UninstallerFile, StringComparison.OrdinalIgnoreCase))
            args = new[] { "--uninstall" };
        if (args.Length != 0)
        {
            WindowsInstallation.HandleUninstall(args);
            return;
        }
        RunWizard();
    }

    internal static void RunWizard()
    {
        var wizard = new WizardState();
        string destination = Installation.DefaultDirectory;
        Point? position = null;
        bool launch = false;
        while (true)
        {
            using (var page = new InstallerWindow(wizard, destination))
            {
                if (position.HasValue)
                {
                    page.StartPosition = FormStartPosition.Manual;
                    page.Location = position.Value;
                }
                DialogResult result = page.ShowDialog();
                destination = page.Destination;
                launch = page.LaunchRequested;
                if (launch || result != DialogResult.OK) break;
                position = page.Location;
            }
        }
        if (!launch) return;
        try { WindowsInstallation.LaunchShoot(destination); }
        catch (Exception error)
        {
            if (!(error is System.ComponentModel.Win32Exception) && !(error is COMException) &&
                !(error is InvalidOperationException) && !(error is Microsoft.CSharp.RuntimeBinder.RuntimeBinderException))
                throw;
            MessageBox.Show(wizard.Language.Get("launchError") + Environment.NewLine + destination,
                wizard.Language.Get("title"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
