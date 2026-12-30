using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

internal static class NativeDialogCaption
{
    private delegate IntPtr HookProc(int code, IntPtr window, IntPtr details);
    private static readonly uint PromoteDialog = RegisterWindowMessage("Shoot.PromoteSaveDialog");

    private sealed class CaptionWindow : NativeWindow
    {
        private const int GetIcon = 0x007F;
        private const int SetIcon = 0x0080;
        private readonly IntPtr blank;

        internal CaptionWindow(IntPtr window, IntPtr blank)
        {
            this.blank = blank;
            AssignHandle(window);
            SendMessage(window, SetIcon, IntPtr.Zero, blank);
            SendMessage(window, SetIcon, new IntPtr(1), blank);
        }

        protected override void WndProc(ref Message message)
        {
            if (PromoteDialog != 0 && message.Msg == PromoteDialog)
            {
                SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x0003);
                SetForegroundWindow(Handle);
                return;
            }
            // The shell can request its alternate small icon without sending WM_SETICON.
            if (message.Msg == GetIcon)
            {
                message.Result = blank;
                return;
            }
            if (message.Msg == SetIcon) message.LParam = blank;
            base.WndProc(ref message);
        }
    }

    internal static T ShowWithoutIcon<T>(IWin32Window owner, Func<T> show, bool topMost = false)
    {
        IntPtr ownerHandle = owner.Handle;
        // A null icon lets the shell fall back to the window class or owner icon.
        IntPtr blank;
        using (var bitmap = new Bitmap(16, 16)) blank = bitmap.GetHicon();
        CaptionWindow caption = null;
        HookProc callback = delegate(int code, IntPtr window, IntPtr details)
        {
            if (code == 5 && GetWindow(window, 4) == ownerHandle)
            {
                var name = new StringBuilder(16);
                GetClassName(window, name, name.Capacity);
                if (name.ToString() == "#32770" && (caption == null || caption.Handle == IntPtr.Zero))
                {
                    caption = new CaptionWindow(window, blank);
                    const int exStyle = -20;
                    const int modalFrame = 0x0001;
                    int style = GetWindowLong(window, exStyle);
                    if ((style & modalFrame) == 0)
                        SetWindowLong(window, exStyle, style | modalFrame);
                    if (topMost)
                    {
                        SetWindowPos(window, new IntPtr(-1), 0, 0, 0, 0, 0x0033);
                        if (PromoteDialog != 0) PostMessage(window, PromoteDialog, IntPtr.Zero, IntPtr.Zero);
                    }
                    else
                        SetWindowPos(window, IntPtr.Zero, 0, 0, 0, 0, 0x0037);
                }
            }
            return CallNextHookEx(IntPtr.Zero, code, window, details);
        };

        IntPtr hook = SetWindowsHookEx(5, callback, IntPtr.Zero, GetCurrentThreadId());
        try { return show(); }
        finally
        {
            if (hook != IntPtr.Zero) UnhookWindowsHookEx(hook);
            GC.KeepAlive(callback);
            if (caption != null) caption.ReleaseHandle();
            if (blank != IntPtr.Zero) DestroyIcon(blank);
        }
    }

    [DllImport("kernel32.dll")]
    private static extern uint GetCurrentThreadId();

    [DllImport("user32.dll")]
    private static extern bool DestroyIcon(IntPtr icon);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr SetWindowsHookEx(int type, HookProc callback, IntPtr module, uint thread);

    [DllImport("user32.dll")]
    private static extern bool UnhookWindowsHookEx(IntPtr hook);

    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern IntPtr GetWindow(IntPtr window, uint command);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(IntPtr window, StringBuilder name, int length);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowLong(IntPtr window, int index);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int SetWindowLong(IntPtr window, int index, int value);

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int width, int height, uint flags);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern uint RegisterWindowMessage(string name);

    [DllImport("user32.dll")]
    private static extern bool PostMessage(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr window);

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);
}
