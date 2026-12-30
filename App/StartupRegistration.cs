using System;
using System.IO;
using Microsoft.Win32;

internal static class StartupRegistration
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "MeuPrint";

    public static string ReadCommand()
    {
        using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKey))
            return key == null ? null : key.GetValue(ValueName) as string;
    }

    public static bool NeedsRepair(string command, string executablePath)
    {
        if (command == null) return false;
        string legacyPath = Path.Combine(Path.GetDirectoryName(executablePath), "MeuPrint.exe");
        if (String.Equals(command, TrayCommand(legacyPath), StringComparison.OrdinalIgnoreCase)) return true;

        int closingQuote = command.StartsWith("\"", StringComparison.Ordinal) ? command.IndexOf('"', 1) : -1;
        return closingQuote < 2 ||
            !String.Equals(command.Substring(closingQuote + 1).Trim(), "--tray", StringComparison.OrdinalIgnoreCase) ||
            !File.Exists(command.Substring(1, closingQuote - 1));
    }

    public static void SetEnabled(bool enabled, string executablePath)
    {
        using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKey))
        {
            if (enabled) key.SetValue(ValueName, TrayCommand(executablePath));
            else key.DeleteValue(ValueName, false);
        }
    }

    private static string TrayCommand(string executablePath)
    {
        return "\"" + executablePath + "\" --tray";
    }
}
