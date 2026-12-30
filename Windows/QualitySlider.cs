using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

internal sealed class QualitySlider : TrackBar
{
    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect { public int Left, Top, Right, Bottom; }

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr window, int message, IntPtr parameter, out NativeRect rectangle);

    public QualitySlider()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(BackColor);
        NativeRect channel, thumb;
        SendMessage(Handle, 0x041A, IntPtr.Zero, out channel);
        SendMessage(Handle, 0x0419, IntPtr.Zero, out thumb);
        int y = ClientSize.Height / 2;
        int center = (thumb.Left + thumb.Right) / 2;
        using (var track = new Pen(ShootTheme.MutedText, 3))
        using (var progress = new Pen(ShootTheme.Accent, 3))
        using (var handle = new SolidBrush(ShootTheme.Accent))
        {
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            e.Graphics.DrawLine(track, channel.Left, y, channel.Right, y);
            e.Graphics.DrawLine(progress, channel.Left, y, Math.Min(center, channel.Right), y);
            e.Graphics.FillEllipse(handle, center - 5, y - 5, 10, 10);
        }
    }

    protected override void OnValueChanged(EventArgs e)
    {
        base.OnValueChanged(e);
        Invalidate();
    }
}
