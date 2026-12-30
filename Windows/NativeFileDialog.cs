using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

internal static class NativeFileDialog
{
    private const uint OverwritePrompt = 0x2;
    private const uint NoChangeDirectory = 0x8;
    private const uint PickFolders = 0x20;
    private const uint ForceFileSystem = 0x40;
    private const int Cancelled = unchecked((int)0x800704C7);
    private const uint FileSystemPath = 0x80058000;

    internal static string Save(IWin32Window owner, string fileName, string filter, bool preferJpeg)
    {
        return SaveFile(owner, fileName, filter, preferJpeg ? 2u : 1u, preferJpeg ? "jpg" : "png");
    }

    internal static string SaveVideo(IWin32Window owner, string fileName)
    {
        return SaveFile(owner, fileName, "MP4 (*.mp4)|*.mp4", 1, "mp4", true);
    }

    private static string SaveFile(IWin32Window owner, string fileName, string filter, uint index, string extension,
        bool topMost = false)
    {
        var type = Type.GetTypeFromCLSID(new Guid("C0B4E2F3-BA21-4773-8DBA-335EC946EB8B"), true);
        var dialog = (IFileDialog)Activator.CreateInstance(type);
        try
        {
            string[] parts = filter.Split('|');
            var filters = new FileFilter[parts.Length / 2];
            for (int i = 0; i < filters.Length; i++)
                filters[i] = new FileFilter { Name = parts[i * 2], Pattern = parts[i * 2 + 1] };
            dialog.SetOptions(dialog.GetOptions() | OverwritePrompt | NoChangeDirectory | ForceFileSystem);
            dialog.SetFileTypes((uint)filters.Length, filters);
            dialog.SetFileTypeIndex(index);
            dialog.SetDefaultExtension(extension);
            dialog.SetFileName(fileName);
            return Show(owner, dialog, topMost);
        }
        finally { Marshal.ReleaseComObject(dialog); }
    }

    internal static string Pick(IWin32Window owner, string initial, string title)
    {
        var type = Type.GetTypeFromCLSID(new Guid("DC1C5A9C-E88A-4DDE-A5A1-60F82A20AEF7"), true);
        var dialog = (IFileDialog)Activator.CreateInstance(type);
        try
        {
            dialog.SetOptions(dialog.GetOptions() | PickFolders | ForceFileSystem);
            dialog.SetTitle(title);
            Guid itemId = typeof(IShellItem).GUID;
            IShellItem folder;
            if (SHCreateItemFromParsingName(initial, IntPtr.Zero, ref itemId, out folder) == 0)
            {
                try { dialog.SetFolder(folder); }
                finally { Marshal.ReleaseComObject(folder); }
            }

            return Show(owner, dialog);
        }
        finally { Marshal.ReleaseComObject(dialog); }
    }

    private static string Show(IWin32Window owner, IFileDialog dialog, bool topMost = false)
    {
        int result = NativeDialogCaption.ShowWithoutIcon(owner, () => dialog.Show(owner.Handle), topMost);
        if (result == Cancelled) return null;
        Marshal.ThrowExceptionForHR(result);
        IShellItem selection = dialog.GetResult();
        try { return selection.GetDisplayName(FileSystemPath); }
        finally { Marshal.ReleaseComObject(selection); }
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct FileFilter
    {
        [MarshalAs(UnmanagedType.LPWStr)] public string Name;
        [MarshalAs(UnmanagedType.LPWStr)] public string Pattern;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int SHCreateItemFromParsingName(string path, IntPtr binding, ref Guid itemId,
        [MarshalAs(UnmanagedType.Interface)] out IShellItem item);

    [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("42F85136-DB7E-439C-85F1-E4075D135FC8")]
    private interface IFileDialog
    {
        [PreserveSig] int Show(IntPtr owner);
        void SetFileTypes(uint count, [MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 0)] FileFilter[] filters);
        void SetFileTypeIndex(uint index);
        uint GetFileTypeIndex();
        uint Advise(IntPtr events);
        void Unadvise(uint cookie);
        void SetOptions(uint options);
        uint GetOptions();
        void SetDefaultFolder(IShellItem folder);
        void SetFolder(IShellItem folder);
        IShellItem GetFolder();
        IShellItem GetCurrentSelection();
        void SetFileName([MarshalAs(UnmanagedType.LPWStr)] string name);
        [return: MarshalAs(UnmanagedType.LPWStr)] string GetFileName();
        void SetTitle([MarshalAs(UnmanagedType.LPWStr)] string title);
        void SetOkButtonLabel([MarshalAs(UnmanagedType.LPWStr)] string text);
        void SetFileNameLabel([MarshalAs(UnmanagedType.LPWStr)] string label);
        IShellItem GetResult();
        void AddPlace(IShellItem item, uint placement);
        void SetDefaultExtension([MarshalAs(UnmanagedType.LPWStr)] string extension);
    }

    [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE")]
    private interface IShellItem
    {
        IntPtr BindToHandler(IntPtr context, ref Guid handler, ref Guid interfaceId);
        IShellItem GetParent();
        [return: MarshalAs(UnmanagedType.LPWStr)] string GetDisplayName(uint kind);
    }
}
