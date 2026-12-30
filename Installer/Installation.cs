using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;

internal sealed class InstallationConflictException : IOException { }
internal sealed class ShootRunningException : IOException { }

internal sealed class Installation
{
    internal const string ApplicationFile = "Shoot.exe";
    internal const string UninstallerFile = "Shoot-Uninstall.exe";
    internal const string LicenseFile = "Shoot-License.txt";
    internal const string ReceiptFile = "Shoot-License-Acceptance.txt";
    internal const string CreatedFolderEntry = "CreatedFolder=1";
    private const string ReceiptHeader = "ShootInstaller";
    private static readonly Encoding Utf8 = new UTF8Encoding(false);

    private sealed class InstallFile
    {
        public string Target, Temporary, Backup;
        public bool Published;
        public bool Replaced;
    }

    public static string DefaultDirectory
    {
        get
        {
            string programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            if (String.IsNullOrEmpty(programFiles))
                programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            return Path.Combine(programFiles, "Shoot");
        }
    }

    public static string NormalizeDirectory(string input)
    {
        string path = Environment.ExpandEnvironmentVariables(input.Trim());
        bool drivePath = path.Length >= 3 && Char.IsLetter(path[0]) && path[1] == ':' &&
            (path[2] == '\\' || path[2] == '/');
        if ((!drivePath && !path.StartsWith(@"\\", StringComparison.Ordinal)) ||
            path.StartsWith(@"\\?\", StringComparison.Ordinal) || path.StartsWith(@"\\.\", StringComparison.Ordinal))
            throw new ArgumentException();
        return Path.GetFullPath(path);
    }

    public static string ReadLicense(InstallerLanguage language)
    {
        using (var reader = new StreamReader(OpenResource("Shoot.License." + language.Code), Utf8))
            return reader.ReadToEnd().TrimEnd();
    }

    public static void Run(WizardState state, string folder, IProgress<int> progress)
    {
        if (state.Step != InstallerStep.Installation || state.Phase != InstallPhase.Working ||
            !state.LicenseChecked || !state.AcceptedAtUtc.HasValue) throw new InvalidOperationException();
        folder = NormalizeDirectory(folder);
        WindowsInstallation.CheckShootClosed(folder, true);
        progress.Report(10);
        bool createdFolder = !Directory.Exists(folder);
        Directory.CreateDirectory(folder);
        string runId = ".shoot-" + Guid.NewGuid().ToString("N");
        var files = new[]
        {
            PrepareFile(folder, ApplicationFile, runId),
            PrepareFile(folder, LicenseFile, runId),
            PrepareFile(folder, ReceiptFile, runId),
            PrepareFile(folder, UninstallerFile, runId),
            PrepareFile(Path.GetDirectoryName(WindowsInstallation.GetShortcutPath(folder)), "Shoot.lnk", runId)
        };
        bool committed = false;
        try
        {
            using (Stream payload = OpenResource("Shoot.Payload"))
            using (var output = new FileStream(files[0].Temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                payload.CopyTo(output);
            string[] receipt = ReadReceipt(files[2].Target);
            CheckExistingFiles(files, receipt != null);
            createdFolder |= receipt != null && Array.IndexOf(receipt, CreatedFolderEntry) >= 0;
            progress.Report(50);
            File.WriteAllText(files[1].Temporary, ReadLicense(state.Language), Utf8);
            File.WriteAllLines(files[2].Temporary, new[]
            {
                ReceiptHeader,
                "EulaEdition=" + WizardState.LicenseEdition,
                "Language=" + state.Language.Code,
                createdFolder ? CreatedFolderEntry : "CreatedFolder=0",
                "AcceptedAtUtc=" + state.AcceptedAtUtc.Value.ToString("o", CultureInfo.InvariantCulture)
            }, Utf8);
            File.Copy(Assembly.GetExecutingAssembly().Location, files[3].Temporary);
            WindowsInstallation.CreateShortcut(files[4].Temporary, files[0].Target);
            progress.Report(75);
            WindowsInstallation.CheckShootClosed(folder, true);
            foreach (InstallFile file in files) Publish(file);
            WindowsInstallation.Register(folder);
            committed = true;
            progress.Report(100);
        }
        finally
        {
            if (!committed)
                for (int i = files.Length - 1; i >= 0; i--) RollBack(files[i]);
            foreach (InstallFile file in files)
            {
                TryDelete(file.Temporary);
                if (committed) TryDelete(file.Backup);
            }
        }
    }

    internal static string[] ReadReceipt(string path)
    {
        try
        {
            string[] lines = File.ReadAllLines(path, Utf8);
            return lines.Length > 0 && lines[0] == ReceiptHeader ? lines : null;
        }
        catch (FileNotFoundException) { return null; }
        catch (DirectoryNotFoundException) { return null; }
    }

    private static Stream OpenResource(string name)
    {
        Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
        if (stream == null) throw new InvalidOperationException("Missing installer resource: " + name);
        return stream;
    }

    private static InstallFile PrepareFile(string folder, string name, string runId)
    {
        string target = Path.Combine(folder, name);
        string extension = name.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase) ? ".lnk" : ".tmp";
        return new InstallFile { Target = target, Temporary = target + runId + extension, Backup = target + runId + ".bak" };
    }

    private static void CheckExistingFiles(InstallFile[] files, bool previouslyInstalled)
    {
        if (previouslyInstalled) return;
        if (File.Exists(files[1].Target) || File.Exists(files[2].Target) || File.Exists(files[3].Target) ||
            (File.Exists(files[0].Target) && !SameFileContents(files[0].Target, files[0].Temporary)))
            throw new InstallationConflictException();
    }

    private static bool SameFileContents(string first, string second)
    {
        using (var left = new FileStream(first, FileMode.Open, FileAccess.Read, FileShare.Read))
        using (var right = new FileStream(second, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            if (left.Length != right.Length) return false;
            var firstBlock = new byte[16384];
            var secondBlock = new byte[firstBlock.Length];
            long remaining = left.Length;
            while (remaining > 0)
            {
                int count = (int)Math.Min(remaining, firstBlock.Length);
                if (!ReadBlock(left, firstBlock, count) || !ReadBlock(right, secondBlock, count)) return false;
                for (int i = 0; i < count; i++)
                    if (firstBlock[i] != secondBlock[i]) return false;
                remaining -= count;
            }
            return true;
        }
    }

    private static bool ReadBlock(Stream stream, byte[] buffer, int count)
    {
        int offset = 0;
        while (offset < count)
        {
            int read = stream.Read(buffer, offset, count - offset);
            if (read == 0) return false;
            offset += read;
        }
        return true;
    }

    private static void Publish(InstallFile file)
    {
        if (File.Exists(file.Target))
        {
            File.Replace(file.Temporary, file.Target, file.Backup);
            file.Replaced = true;
        }
        else File.Move(file.Temporary, file.Target);
        file.Published = true;
    }

    private static void RollBack(InstallFile file)
    {
        if (!file.Published) return;
        try
        {
            if (file.Replaced) File.Replace(file.Backup, file.Target, null);
            else File.Delete(file.Target);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    private static void TryDelete(string path)
    {
        try { File.Delete(path); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}
