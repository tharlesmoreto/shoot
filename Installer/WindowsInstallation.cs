using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security;
using System.Security.Principal;
using System.Windows.Forms;
using Microsoft.Win32;

internal static class WindowsInstallation
{
    private const string RegistrationKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\Shoot";
    private const string StartupKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

    private static bool IsMachineInstallation(string folder)
    {
        return IsWithin(folder, Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86)) ||
            IsWithin(folder, Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles));
    }

    private static bool IsWithin(string folder, string root)
    {
        return !String.IsNullOrEmpty(root) && (String.Equals(folder, root, StringComparison.OrdinalIgnoreCase) ||
            folder.StartsWith(root.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar,
                StringComparison.OrdinalIgnoreCase));
    }

    internal static string GetShortcutPath(string folder)
    {
        var scope = IsMachineInstallation(folder) ? Environment.SpecialFolder.CommonPrograms : Environment.SpecialFolder.Programs;
        return Path.Combine(Environment.GetFolderPath(scope), "Shoot.lnk");
    }

    private static RegistryKey RegistrationRoot(string folder)
    {
        return IsMachineInstallation(folder) ? Registry.LocalMachine : Registry.CurrentUser;
    }

    internal static void CreateShortcut(string path, string application)
    {
        UseShortcut(path, delegate(dynamic shortcut)
        {
            shortcut.TargetPath = application;
            shortcut.WorkingDirectory = Path.GetDirectoryName(application);
            shortcut.IconLocation = application + ",0";
            shortcut.Save();
        });
    }

    internal static void LaunchShoot(string folder)
    {
        string application = Path.Combine(folder, Installation.ApplicationFile);
        const string settings = "--settings";
        using (var identity = WindowsIdentity.GetCurrent())
        {
            if (!new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator))
            {
                using (Process.Start(new ProcessStartInfo(application, settings)
                    { WorkingDirectory = folder, UseShellExecute = true })) { }
                return;
            }
        }

        // Open the app through the desktop shell using the interactive user's token.
        dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application", true));
        try
        {
            dynamic windows = shell.Windows();
            try
            {
                object location = 0;
                object root = Type.Missing;
                int handle;
                dynamic desktop = windows.FindWindowSW(ref location, ref root, 8, out handle, 1);
                if (desktop == null) throw new InvalidOperationException();
                try { desktop.Document.Application.ShellExecute(application, settings, folder, "open", 1); }
                finally { Marshal.FinalReleaseComObject(desktop); }
            }
            finally { Marshal.FinalReleaseComObject(windows); }
        }
        finally { Marshal.FinalReleaseComObject(shell); }
    }

    private static void UseShortcut(string path, Action<dynamic> action)
    {
        dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell", true));
        try
        {
            dynamic shortcut = shell.CreateShortcut(path);
            try { action(shortcut); }
            finally { Marshal.FinalReleaseComObject(shortcut); }
        }
        catch (COMException error) { throw new IOException(error.Message, error); }
        finally { Marshal.FinalReleaseComObject(shell); }
    }

    internal static void Register(string folder)
    {
        string application = Path.Combine(folder, Installation.ApplicationFile);
        string uninstall = Path.Combine(folder, Installation.UninstallerFile);
        var values = new System.Collections.Generic.Dictionary<string, object>
        {
            { "DisplayName", "Shoot" },
            { "DisplayVersion", ReleaseVersion.Number },
            { "Publisher", "Shoot" },
            { "DisplayIcon", Quote(application) + ",0" },
            { "InstallLocation", folder },
            { "UninstallString", Quote(uninstall) + " --uninstall" },
            { "NoModify", 1 },
            { "NoRepair", 1 }
        };

        RegistryKey root = RegistrationRoot(folder);
        bool existed;
        using (var current = root.OpenSubKey(RegistrationKey)) existed = current != null;
        using (var key = root.CreateSubKey(RegistrationKey))
        {
            var previous = values.Keys.ToDictionary(name => name, name => key.GetValue(name));
            try
            {
                foreach (var entry in values) key.SetValue(entry.Key, entry.Value);
            }
            catch
            {
                if (!existed) root.DeleteSubKeyTree(RegistrationKey, false);
                else foreach (var entry in previous)
                {
                    if (entry.Value == null) key.DeleteValue(entry.Key, false);
                    else key.SetValue(entry.Key, entry.Value);
                }
                throw;
            }
        }
    }

    internal static void HandleUninstall(string[] args)
    {
        bool direct = args.Length == 1 && args[0] == "--uninstall";
        int parent = 0;
        bool worker = args.Length == 3 && args[0] == "--remove" && Int32.TryParse(args[1], out parent);
        if (!direct && !worker) return;
        string uninstall = direct ? Application.ExecutablePath : args[2];
        if (!String.Equals(Path.GetFileName(uninstall), Installation.UninstallerFile, StringComparison.OrdinalIgnoreCase))
            return;
        string folder = Path.GetDirectoryName(uninstall);
        if (String.IsNullOrEmpty(folder)) return;
        using (var key = RegistrationRoot(folder).OpenSubKey(RegistrationKey))
            if (key == null || !String.Equals(key.GetValue("InstallLocation") as string, folder,
                StringComparison.OrdinalIgnoreCase)) return;

        InstallerLanguage language = InstallerLanguage.Supported[0];
        try
        {
            string[] record = Installation.ReadReceipt(Path.Combine(folder, Installation.ReceiptFile));
            if (record == null) return;
            language = InstallerLanguage.Supported.FirstOrDefault(candidate =>
                record.Contains("Language=" + candidate.Code)) ?? language;
            if (direct)
            {
                using (var current = Process.GetCurrentProcess())
                {
                    string copy = Path.Combine(Path.GetTempPath(), "Shoot-Uninstall-" + Guid.NewGuid().ToString("N") + ".exe");
                    File.Copy(Assembly.GetExecutingAssembly().Location, copy);
                    using (Process.Start(new ProcessStartInfo(copy, "--remove " + current.Id + " " + Quote(uninstall))
                        { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(copy) })) { }
                }
                return;
            }

            WaitForLauncher(parent);
            using (var window = new UninstallWindow(folder, language))
                window.ShowDialog();
        }
        catch (Exception error)
        {
            if (!IsRemovalError(error)) throw;
            MessageBox.Show(language.Get("uninstallError"), language.Get("uninstallTitle"),
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    internal static bool IsRemovalError(Exception error)
    {
        return error is IOException || error is UnauthorizedAccessException || error is SecurityException ||
            error is Win32Exception;
    }

    private static void WaitForLauncher(int pid)
    {
        try
        {
            using (var process = Process.GetProcessById(pid))
                if (!process.WaitForExit(10000)) throw new IOException();
        }
        catch (ArgumentException) { }
    }

    internal static bool IsShootRunning(string folder, bool includeOtherCopies = false)
    {
        string application = Path.Combine(folder, Installation.ApplicationFile);
        bool running = false;
        foreach (var process in Process.GetProcessesByName("Shoot"))
        {
            using (process)
            {
                try
                {
                    string path = process.MainModule.FileName;
                    bool installedCopy = String.Equals(path, application, StringComparison.OrdinalIgnoreCase);
                    bool otherCopy = includeOtherCopies &&
                        String.Equals(FileVersionInfo.GetVersionInfo(path).ProductName, "Shoot", StringComparison.Ordinal);
                    running |= (installedCopy || otherCopy) && !process.HasExited;
                }
                catch (Win32Exception) { continue; }
                catch (InvalidOperationException) { continue; }
                catch (IOException) { continue; }
                catch (UnauthorizedAccessException) { continue; }
            }
        }
        return running;
    }

    internal static void CheckShootClosed(string folder, bool includeOtherCopies = false)
    {
        if (IsShootRunning(folder, includeOtherCopies)) throw new ShootRunningException();
    }

    internal static void Remove(string folder, IProgress<int> progress)
    {
        CheckShootClosed(folder);
        string application = Path.Combine(folder, Installation.ApplicationFile);
        string receipt = Path.Combine(folder, Installation.ReceiptFile);
        string[] record = Installation.ReadReceipt(receipt);
        string legacyFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Shoot");
        bool removeFolder = (record != null && record.Contains(Installation.CreatedFolderEntry)) ||
            String.Equals(folder, Installation.DefaultDirectory, StringComparison.OrdinalIgnoreCase) ||
            String.Equals(folder, legacyFolder, StringComparison.OrdinalIgnoreCase);
        progress.Report(15);
        File.Delete(application);
        File.Delete(Path.Combine(folder, Installation.LicenseFile));

        progress.Report(45);
        using (var startup = Registry.CurrentUser.OpenSubKey(StartupKey, true))
            if (startup != null && String.Equals(startup.GetValue("MeuPrint") as string,
                Quote(application) + " --tray", StringComparison.OrdinalIgnoreCase))
                startup.DeleteValue("MeuPrint", false);

        string shortcutPath = GetShortcutPath(folder);
        if (File.Exists(shortcutPath))
        {
            bool owned = false;
            UseShortcut(shortcutPath, delegate(dynamic shortcut)
            {
                owned = String.Equals((string)shortcut.TargetPath, application, StringComparison.OrdinalIgnoreCase);
            });
            if (owned) File.Delete(shortcutPath);
        }

        progress.Report(75);
        File.Delete(Path.Combine(folder, Installation.UninstallerFile));
        RegistrationRoot(folder).DeleteSubKeyTree(RegistrationKey, false);
        File.Delete(receipt);
        if (removeFolder) TryRemoveEmptyFolder(folder);
        progress.Report(100);
    }

    private static void TryRemoveEmptyFolder(string folder)
    {
        // Programs such as Explorer may still have the otherwise empty directory open.
        try { Directory.Delete(folder, false); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        catch (SecurityException) { }
    }

    private static string Quote(string path) { return "\"" + path + "\""; }
}
