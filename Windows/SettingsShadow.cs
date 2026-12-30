using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

internal sealed class SettingsShadow : Form
{
    private const int MarginSize = 10;
    private Size renderedSize;

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y,
        int width, int height, uint flags);

    public SettingsShadow()
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
    }

    protected override bool ShowWithoutActivation { get { return true; } }

    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams parameters = base.CreateParams;
            parameters.ExStyle |= 0x00080000 | 0x00000080 | 0x08000000 | 0x00000020;
            return parameters;
        }
    }

    public void Follow(IntPtr window, Rectangle bounds)
    {
        Rectangle outer = Rectangle.Inflate(bounds, MarginSize, MarginSize);
        if (renderedSize != outer.Size)
        {
            using (var bitmap = new Bitmap(outer.Width, outer.Height, PixelFormat.Format32bppPArgb))
            using (Graphics graphics = Graphics.FromImage(bitmap))
            {
                graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                var body = new Rectangle(MarginSize, MarginSize + 2, bounds.Width, bounds.Height);
                for (int radius = 7; radius >= 1; radius--)
                {
                    Rectangle edge = Rectangle.Inflate(body, radius, radius);
                    using (var color = new SolidBrush(Color.FromArgb(3 + (7 - radius), Color.Black)))
                    using (var path = ShootTheme.RoundedPath(edge, ShootTheme.CornerDiameter + radius * 2))
                    {
                        graphics.FillPath(color, path);
                    }
                }
                if (!LayeredSurface.Present(Handle, bitmap, outer.Location)) return;
            }
            renderedSize = outer.Size;
        }
        if (!Visible) Show();
        const uint noSize = 0x0001;
        const uint noActivate = 0x0010;
        SetWindowPos(Handle, window, outer.Left, outer.Top, 0, 0, noSize | noActivate);
    }
}
