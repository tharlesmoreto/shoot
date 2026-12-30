using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

internal sealed class ShootColorDialog : ColorDialog
{
    private IntPtr background = CreateSolidBrush(0x2B221D);
    private IntPtr field = CreateSolidBrush(0x3C3029);
    private delegate bool ChildWindowCallback(IntPtr window, IntPtr data);
    private delegate IntPtr ButtonWindowCallback(IntPtr window, uint message, IntPtr wparam, IntPtr lparam,
        UIntPtr id, UIntPtr data);
    private readonly ButtonWindowCallback paintButton = DrawNativeButton;
    private readonly ButtonWindowCallback paintPalette;
    private readonly Dictionary<int, NativePoint> originalPositions = new Dictionary<int, NativePoint>();
    private int originalHeight;
    private float layoutScale = 1;

    public ShootColorDialog()
    {
        paintPalette = DrawNativePalette;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect { public int Left, Top, Right, Bottom; }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint { public int X, Y; }

    [StructLayout(LayoutKind.Sequential)]
    private struct PaintData
    {
        public IntPtr Device;
        public int Erase;
        public NativeRect Bounds;
        public int Restore, IncUpdate, Unused1, Unused2, Unused3, Unused4, Unused5, Unused6, Unused7, Unused8;
    }

    [DllImport("comctl32.dll")]
    private static extern bool SetWindowSubclass(IntPtr window, ButtonWindowCallback callback, UIntPtr id, UIntPtr data);

    [DllImport("comctl32.dll")]
    private static extern IntPtr DefSubclassProc(IntPtr window, uint message, IntPtr wparam, IntPtr lparam);

    [DllImport("user32.dll")]
    private static extern IntPtr BeginPaint(IntPtr window, out PaintData data);

    [DllImport("user32.dll")]
    private static extern bool EndPaint(IntPtr window, ref PaintData data);

    [DllImport("user32.dll")]
    private static extern bool GetClientRect(IntPtr window, out NativeRect bounds);

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr window, out NativeRect bounds);

    [DllImport("user32.dll")]
    private static extern bool ScreenToClient(IntPtr window, ref NativePoint point);

    [DllImport("user32.dll")]
    private static extern IntPtr GetDlgItem(IntPtr window, int id);

    [DllImport("user32.dll")]
    private static extern IntPtr GetDC(IntPtr window);

    [DllImport("user32.dll")]
    private static extern int ReleaseDC(IntPtr window, IntPtr device);

    [DllImport("user32.dll")]
    private static extern bool IsWindowEnabled(IntPtr window);

    [DllImport("user32.dll")]
    private static extern int GetDlgCtrlID(IntPtr window);

    [DllImport("user32.dll")]
    private static extern int GetWindowLong(IntPtr window, int index);

    [DllImport("user32.dll")]
    private static extern int SetWindowLong(IntPtr window, int index, int value);

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y,
        int width, int height, uint flags);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr SendMessage(IntPtr window, uint message, IntPtr wparam, IntPtr lparam);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr window, System.Text.StringBuilder text, int capacity);

    [DllImport("gdi32.dll")]
    private static extern IntPtr CreateSolidBrush(uint color);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(IntPtr handle);

    [DllImport("gdi32.dll")]
    private static extern uint SetTextColor(IntPtr device, uint color);

    [DllImport("gdi32.dll")]
    private static extern uint SetBkColor(IntPtr device, uint color);

    [DllImport("user32.dll")]
    private static extern bool EnumChildWindows(IntPtr parent, ChildWindowCallback callback, IntPtr data);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(IntPtr window, System.Text.StringBuilder name, int capacity);

    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
    private static extern int SetWindowTheme(IntPtr window, string theme, string subId);

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

    protected override IntPtr HookProc(IntPtr window, int message, IntPtr wparam, IntPtr lparam)
    {
        const int initDialog = 0x0110;
        const int colorEdit = 0x0133;
        const int colorDialog = 0x0136;
        const int colorStatic = 0x0138;
        if (message == initDialog)
        {
            IntPtr result = base.HookProc(window, message, wparam, lparam);
            int dark = 1;
            if (DwmSetWindowAttribute(window, 20, ref dark, sizeof(int)) != 0)
                DwmSetWindowAttribute(window, 19, ref dark, sizeof(int));
            SetWindowSubclass(window, paintPalette, new UIntPtr(1), UIntPtr.Zero);
            EnumChildWindows(window, delegate(IntPtr child, IntPtr data)
            {
                var name = new System.Text.StringBuilder(32);
                GetClassName(child, name, name.Capacity);
                string control = name.ToString();
                if (control == "Button")
                    SetWindowSubclass(child, paintButton, new UIntPtr(1), UIntPtr.Zero);
                else if (control == "Edit")
                {
                    SetWindowTheme(child, "DarkMode_Explorer", null);
                    RemoveLightEdge(child);
                }
                else if (GetDlgCtrlID(child) == 710 || GetDlgCtrlID(child) == 702 || GetDlgCtrlID(child) == 709)
                    RemoveLightEdge(child);
                return true;
            }, IntPtr.Zero);
            SpaceColorControls(window);
            return result;
        }
        if (message == colorDialog || message == colorStatic || message == colorEdit)
        {
            SetTextColor(wparam, 0xF6EFEB);
            SetBkColor(wparam, message == colorEdit ? 0x3C3029u : 0x2B221Du);
            return message == colorEdit ? field : background;
        }
        return base.HookProc(window, message, wparam, lparam);
    }

    private static void RemoveLightEdge(IntPtr window)
    {
        const int extendedStyle = -20;
        const int edgeStyles = 0x00000200 | 0x00020000;
        int style = GetWindowLong(window, extendedStyle);
        if ((style & edgeStyles) == 0) return;
        SetWindowLong(window, extendedStyle, style & ~edgeStyles);
        // Recalculate the client area without moving or resizing the control.
        SetWindowPos(window, IntPtr.Zero, 0, 0, 0, 0, 0x0037);
    }

    private IntPtr DrawNativePalette(IntPtr window, uint message, IntPtr wparam, IntPtr lparam,
        UIntPtr id, UIntPtr data)
    {
        IntPtr result = DefSubclassProc(window, message, wparam, lparam);
        if (message == 0x0111 && (wparam.ToInt64() & 0xffff) == 719) SpaceColorControls(window);
        if ((message == 0x0317 || message == 0x0318) && wparam != IntPtr.Zero)
        {
            using (Graphics graphics = Graphics.FromHdc(wparam))
            {
                PaintPalette(window, graphics, 720, 6, message == 0x0317);
                PaintPalette(window, graphics, 721, 2, message == 0x0317);
            }
        }
        else if (message == 0x000F || message == 0x0111 || message == 0x0201 || message == 0x0202 || message == 0x0100)
        {
            RefreshPalette(window, 720, 6);
            RefreshPalette(window, 721, 2);
        }
        return result;
    }

    private void SpaceColorControls(IntPtr window)
    {
        NativeRect dialog;
        if (!GetWindowRect(window, out dialog)) return;
        if (originalHeight == 0)
        {
            originalHeight = dialog.Bottom - dialog.Top;
            NativeRect buttonBounds;
            if (GetWindowRect(GetDlgItem(window, 1), out buttonBounds))
                layoutScale = (buttonBounds.Bottom - buttonBounds.Top) / 23f;
            foreach (int id in new[] { 1, 2, 719, 712, 703, 704, 705, 706, 707, 708, 723, 724, 725, 726, 727, 728 })
            {
                NativeRect bounds;
                if (!GetWindowRect(GetDlgItem(window, id), out bounds)) continue;
                var point = new NativePoint { X = bounds.Left, Y = bounds.Top };
                if (ScreenToClient(window, ref point)) originalPositions.Add(id, point);
            }
        }
        SetWindowPos(window, IntPtr.Zero, 0, 0, dialog.Right - dialog.Left,
            originalHeight + (int)Math.Round(15 * layoutScale), 0x0016);
        foreach (var entry in originalPositions)
        {
            int id = entry.Key;
            int down = id == 1 || id == 2 || id == 712 ? 11 : 4;
            int right = id == 2 || (id >= 703 && id <= 708) ? 4 : 0;
            SetWindowPos(GetDlgItem(window, id), IntPtr.Zero,
                entry.Value.X + (int)Math.Round(right * layoutScale),
                entry.Value.Y + (int)Math.Round(down * layoutScale), 0, 0, 0x0015);
        }
    }

    private static void PaintPalette(IntPtr dialog, Graphics graphics, int id, int rows, bool windowCoordinates)
    {
        IntPtr control = GetDlgItem(dialog, id);
        NativeRect bounds;
        if (control == IntPtr.Zero || !GetWindowRect(control, out bounds)) return;
        var origin = new NativePoint { X = bounds.Left, Y = bounds.Top };
        if (windowCoordinates)
        {
            NativeRect dialogBounds;
            if (!GetWindowRect(dialog, out dialogBounds)) return;
            origin.X -= dialogBounds.Left;
            origin.Y -= dialogBounds.Top;
        }
        else if (!ScreenToClient(dialog, ref origin)) return;
        PaintSwatchEdges(graphics, origin.X, origin.Y, bounds.Right - bounds.Left, rows);
    }

    private static void RefreshPalette(IntPtr dialog, int id, int rows)
    {
        IntPtr control = GetDlgItem(dialog, id);
        NativeRect bounds;
        if (control == IntPtr.Zero || !GetClientRect(control, out bounds)) return;
        IntPtr device = GetDC(control);
        if (device == IntPtr.Zero) return;
        try
        {
            using (Graphics graphics = Graphics.FromHdc(device))
                PaintSwatchEdges(graphics, 0, 0, bounds.Right, rows);
        }
        finally { ReleaseDC(control, device); }
    }

    private static void PaintSwatchEdges(Graphics graphics, int x, int y, int paletteWidth, int rows)
    {
        float scale = paletteWidth / 210f;
        using (var outer = new Pen(Color.FromArgb(68, 79, 94)))
        using (var inner = new Pen(Color.FromArgb(45, 53, 66)))
        {
            for (int row = 0; row < rows; row++)
                for (int column = 0; column < 8; column++)
                {
                    int left = x + (int)Math.Round((4 + column * 26) * scale);
                    int top = y + (int)Math.Round((3 + row * 22) * scale);
                    int width = (int)Math.Round(18 * scale);
                    int height = (int)Math.Round(16 * scale);
                    graphics.DrawRectangle(outer, left, top, width, height);
                    if (width > 2 && height > 2) graphics.DrawRectangle(inner, left + 1, top + 1, width - 2, height - 2);
                }
        }
    }

    private static IntPtr DrawNativeButton(IntPtr window, uint message, IntPtr wparam, IntPtr lparam,
        UIntPtr id, UIntPtr data)
    {
        const uint paint = 0x000F;
        const uint printClient = 0x0318;
        if (message != paint && message != printClient) return DefSubclassProc(window, message, wparam, lparam);
        PaintData paintData = new PaintData();
        IntPtr device = message == paint ? BeginPaint(window, out paintData) : wparam;
        try
        {
            NativeRect native;
            if (device == IntPtr.Zero || !GetClientRect(window, out native)) return IntPtr.Zero;
            var bounds = new Rectangle(0, 0, native.Right, native.Bottom);
            if (bounds.Width < 3 || bounds.Height < 3) return IntPtr.Zero;
            var text = new System.Text.StringBuilder(128);
            GetWindowText(window, text, text.Capacity);
            int state = SendMessage(window, 0x00F2, IntPtr.Zero, IntPtr.Zero).ToInt32();
            bool primary = GetDlgCtrlID(window) == 1 && IsWindowEnabled(window);
            Color accent = Color.FromArgb(104, 229, 195);
            Color fill = primary ? accent : Color.FromArgb(41, 48, 60);
            if ((state & 4) != 0) fill = ControlPaint.Dark(fill);
            Color ink = primary ? Color.FromArgb(20, 23, 29) : Color.FromArgb(235, 239, 246);
            if (!IsWindowEnabled(window)) ink = Color.FromArgb(173, 187, 202);
            using (Graphics graphics = Graphics.FromHdc(device))
            using (var brush = new SolidBrush(fill))
            {
                graphics.FillRectangle(brush, bounds);
                TextRenderer.DrawText(graphics, text.ToString(), SystemFonts.MessageBoxFont, bounds, ink,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
                if ((state & 8) != 0)
                    ControlPaint.DrawFocusRectangle(graphics, Rectangle.Inflate(bounds, -3, -3), ink, fill);
            }
            return IntPtr.Zero;
        }
        finally
        {
            if (message == paint && device != IntPtr.Zero) EndPaint(window, ref paintData);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            if (background != IntPtr.Zero) DeleteObject(background);
            if (field != IntPtr.Zero) DeleteObject(field);
            background = field = IntPtr.Zero;
        }
        base.Dispose(disposing);
    }
}
