using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

internal sealed class RoundEraserCursor : IDisposable
{
    private IntPtr handle;
    public Cursor Cursor { get; private set; }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeIcon
    {
        public int IsIcon;
        public uint HotspotX, HotspotY;
        public IntPtr Mask, ColorBitmap;
    }

    [DllImport("user32.dll")]
    private static extern bool GetIconInfo(IntPtr icon, out NativeIcon info);

    [DllImport("user32.dll")]
    private static extern IntPtr CreateIconIndirect(ref NativeIcon info);

    [DllImport("user32.dll")]
    private static extern bool DestroyIcon(IntPtr icon);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(IntPtr bitmap);

    private RoundEraserCursor(IntPtr handle)
    {
        this.handle = handle;
        Cursor = new Cursor(handle);
    }

    public static RoundEraserCursor Create(int thickness)
    {
        const int padding = 4;
        int size = thickness + 2 * padding;
        using (var image = new Bitmap(size, size, PixelFormat.Format32bppArgb))
        {
            using (Graphics graphics = Graphics.FromImage(image))
            using (var outline = new Pen(Color.FromArgb(220, 0, 0, 0), 3))
            using (var ring = new Pen(Color.White, 1))
            {
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                graphics.DrawEllipse(outline, padding, padding, thickness, thickness);
                graphics.DrawEllipse(ring, padding, padding, thickness, thickness);
            }
            IntPtr icon = image.GetHicon();
            try
            {
                NativeIcon info;
                if (!GetIconInfo(icon, out info)) return null;
                try
                {
                    info.IsIcon = 0;
                    info.HotspotX = info.HotspotY = (uint)(size / 2);
                    IntPtr cursor = CreateIconIndirect(ref info);
                    if (cursor == IntPtr.Zero) return null;
                    try { return new RoundEraserCursor(cursor); }
                    catch { DestroyIcon(cursor); throw; }
                }
                finally
                {
                    DeleteObject(info.Mask);
                    DeleteObject(info.ColorBitmap);
                }
            }
            finally { DestroyIcon(icon); }
        }
    }

    public void Dispose()
    {
        if (handle == IntPtr.Zero) return;
        Cursor.Dispose();
        DestroyIcon(handle);
        handle = IntPtr.Zero;
    }
}
