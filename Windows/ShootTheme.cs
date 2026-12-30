using System.Drawing;

internal static class ShootTheme
{
    internal const int CornerDiameter = 18;
    internal static readonly Color WindowBackground = Color.FromArgb(20, 23, 29);
    internal static readonly Color PanelBackground = Color.FromArgb(29, 34, 43);
    internal static readonly Color ControlBackground = Color.FromArgb(41, 48, 60);
    internal static readonly Color SelectedBackground = Color.FromArgb(39, 61, 65);
    internal static readonly Color TextColor = Color.FromArgb(235, 239, 246);
    internal static readonly Color MutedText = Color.FromArgb(173, 187, 202);
    internal static readonly Color Accent = Color.FromArgb(104, 229, 195);

    internal static System.Drawing.Drawing2D.GraphicsPath RoundedPath(Rectangle bounds, int diameter)
    {
        var path = new System.Drawing.Drawing2D.GraphicsPath();
        path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180, 90);
        path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270, 90);
        path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return path;
    }
}
