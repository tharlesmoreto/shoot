using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Threading;

internal static class ScreenRecorder
{
    internal static readonly TimeSpan MaximumDuration = TimeSpan.FromMinutes(1);
    private static readonly Size FullHd = new Size(1920, 1080);

    internal static void Record(string path, Rectangle area, CancellationToken stop, Stopwatch clock, RecordingAudioMode audioMode,
        int requestedFps = 0, int videoQuality = 1, int audioKbps = 192)
    {
        int automaticFps = (long)area.Width * area.Height <= (long)FullHd.Width * FullHd.Height ? 60 : 30;
        int fps = requestedFps == 0 ? automaticFps : requestedFps;
        long frameDuration = TimeSpan.TicksPerSecond / fps;
        int frameLimit = (int)MaximumDuration.TotalSeconds * fps;
        using (var audio = audioMode == RecordingAudioMode.None ? null : new RecordingAudio(audioMode, MaximumDuration))
        using (var capture = new Bitmap(area.Width, area.Height, PixelFormat.Format32bppRgb))
        using (var graphics = Graphics.FromImage(capture))
        using (var scaled = area.Size == FullHd ? null : new Bitmap(FullHd.Width, FullHd.Height, PixelFormat.Format32bppRgb))
        using (var output = scaled == null ? null : Graphics.FromImage(scaled))
        using (var edges = scaled == null ? null : new ImageAttributes())
        using (var writer = new Mp4Writer(path, FullHd, fps, audio != null, videoQuality, audioKbps))
        {
            Rectangle picture = FitIntoFullHd(area.Size);
            var source = new Rectangle(Point.Empty, area.Size);
            if (output != null)
            {
                output.Clear(Color.Black);
                output.CompositingMode = CompositingMode.SourceCopy;
                output.PixelOffsetMode = PixelOffsetMode.Half;
                output.InterpolationMode = RecordingInterpolation(area.Size, picture.Size);
                edges.SetWrapMode(WrapMode.TileFlipXY);
            }
            if (audio != null) audio.Start();
            clock.Start();
            int index = 0;
            long videoEnd = 0;
            do
            {
                graphics.CopyFromScreen(area.Location, Point.Empty, area.Size);
                DrawCursor(graphics, area);
                if (output != null)
                    output.DrawImage(capture, picture, source.X, source.Y, source.Width, source.Height, GraphicsUnit.Pixel, edges);
                writer.Write(scaled ?? capture, index * frameDuration, frameDuration);
                videoEnd = (index + 1) * frameDuration;
                if (audio != null) audio.WriteAvailable(writer, videoEnd);

                int next = Math.Min(frameLimit, Math.Max(index + 1,
                    (int)(clock.ElapsedTicks * fps / Stopwatch.Frequency)));
                long remaining = next * frameDuration - clock.Elapsed.Ticks;
                if (remaining > 0)
                    stop.WaitHandle.WaitOne(TimeSpan.FromTicks(remaining));
                index = next;
            } while (index < frameLimit && clock.Elapsed < MaximumDuration && !stop.IsCancellationRequested);
            if (audio != null) audio.WriteAvailable(writer, videoEnd, true);
            writer.Complete();
        }
    }

    private static InterpolationMode RecordingInterpolation(Size capture, Size output)
    {
        // Keep the original edge pixels when enlarging text. Downscaling still needs filtering.
        return output.Width >= capture.Width && output.Height >= capture.Height
            ? InterpolationMode.NearestNeighbor
            : InterpolationMode.HighQualityBicubic;
    }

    internal static Rectangle FitIntoFullHd(Size source)
    {
        double scale = Math.Min((double)FullHd.Width / source.Width, (double)FullHd.Height / source.Height);
        int width = Math.Max(1, (int)Math.Round(source.Width * scale));
        int height = Math.Max(1, (int)Math.Round(source.Height * scale));
        return new Rectangle((FullHd.Width - width) / 2, (FullHd.Height - height) / 2, width, height);
    }

    private static void DrawCursor(Graphics graphics, Rectangle area)
    {
        var cursor = new CursorInfo { Size = Marshal.SizeOf(typeof(CursorInfo)) };
        if (!GetCursorInfo(ref cursor) || (cursor.Flags & 1) == 0 || !area.Contains(cursor.Position)) return;
        IconInfo icon;
        if (!GetIconInfo(cursor.Handle, out icon)) return;
        try
        {
            IntPtr dc = graphics.GetHdc();
            try
            {
                IntersectClipRect(dc, 0, 0, area.Width, area.Height);
                DrawIconEx(dc, cursor.Position.X - area.Left - icon.HotspotX,
                    cursor.Position.Y - area.Top - icon.HotspotY, cursor.Handle, 0, 0, 0, IntPtr.Zero, 3);
            }
            finally { graphics.ReleaseHdc(dc); }
        }
        finally
        {
            if (icon.Mask != IntPtr.Zero) DeleteObject(icon.Mask);
            if (icon.Color != IntPtr.Zero) DeleteObject(icon.Color);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct CursorInfo
    {
        public int Size, Flags;
        public IntPtr Handle;
        public Point Position;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct IconInfo
    {
        public int IsIcon, HotspotX, HotspotY;
        public IntPtr Mask, Color;
    }

    [DllImport("user32.dll")] private static extern bool GetCursorInfo(ref CursorInfo info);
    [DllImport("user32.dll")] private static extern bool GetIconInfo(IntPtr cursor, out IconInfo info);
    [DllImport("user32.dll")] private static extern bool DrawIconEx(IntPtr dc, int x, int y, IntPtr icon,
        int width, int height, int step, IntPtr brush, int flags);
    [DllImport("gdi32.dll")] private static extern int IntersectClipRect(IntPtr dc, int left, int top, int right, int bottom);
    [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr handle);
}
