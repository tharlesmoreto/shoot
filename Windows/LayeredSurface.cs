using System;
using System.Drawing;
using System.Runtime.InteropServices;

internal static class LayeredSurface
{
    [StructLayout(LayoutKind.Sequential)]
    private struct BlendFunction
    {
        public byte Operation, Flags, Opacity, AlphaFormat;
    }

    [DllImport("gdi32.dll")]
    private static extern IntPtr CreateCompatibleDC(IntPtr device);

    [DllImport("gdi32.dll")]
    private static extern IntPtr SelectObject(IntPtr device, IntPtr bitmap);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(IntPtr handle);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteDC(IntPtr device);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UpdateLayeredWindow(IntPtr window, IntPtr destination,
        ref Point position, ref Size size, IntPtr source, ref Point origin,
        int colorKey, ref BlendFunction blend, int flags);

    internal static bool Present(IntPtr window, Bitmap surface, Point position)
    {
        IntPtr device = CreateCompatibleDC(IntPtr.Zero);
        if (device == IntPtr.Zero) return false;
        IntPtr bitmap = IntPtr.Zero;
        IntPtr previous = IntPtr.Zero;
        try
        {
            bitmap = surface.GetHbitmap(Color.FromArgb(0, 0, 0, 0));
            previous = SelectObject(device, bitmap);
            if (previous == IntPtr.Zero) return false;
            Point origin = Point.Empty;
            Size size = surface.Size;
            var blend = new BlendFunction { Opacity = 255, AlphaFormat = 1 };
            const int alphaBlend = 2;
            return UpdateLayeredWindow(window, IntPtr.Zero, ref position, ref size, device, ref origin, 0, ref blend, alphaBlend);
        }
        finally
        {
            if (previous != IntPtr.Zero) SelectObject(device, previous);
            if (bitmap != IntPtr.Zero) DeleteObject(bitmap);
            DeleteDC(device);
        }
    }
}
