using System.Drawing;
using System.Drawing.Drawing2D;
using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

internal sealed class RecordingOverlay : Form
{
    private readonly Rectangle opening;

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int width, int height, uint flags);

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

    internal static void DisableTransitions(Form form)
    {
        const int transitionsForcedDisabled = 3;
        int disabled = 1;
        DwmSetWindowAttribute(form.Handle, transitionsForcedDisabled, ref disabled, sizeof(int));
    }

    internal void ShowBehind(Form selector)
    {
        const uint keepBoundsAndFocus = 0x0001 | 0x0002 | 0x0010;
        DisableTransitions(this);
        SetWindowPos(Handle, selector.Handle, 0, 0, 0, 0, keepBoundsAndFocus);
        Show();
        SetWindowPos(Handle, selector.Handle, 0, 0, 0, 0, keepBoundsAndFocus);
        Update();
    }

    internal RecordingOverlay(Rectangle desktop, Rectangle area)
    {
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        TopMost = true;
        BackColor = Color.FromArgb(12, 20, 36);
        Opacity = 145.0 / 255.0;
        Bounds = desktop;
        opening = area;
        opening.Offset(-desktop.X, -desktop.Y);
        var shade = new Region(new Rectangle(Point.Empty, desktop.Size));
        shade.Exclude(opening);
        Region = shade;
    }

    protected override bool ShowWithoutActivation { get { return true; } }

    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams parameters = base.CreateParams;
            // Click through the shade and keep focus on the underlying app.
            parameters.ExStyle |= 0x20 | 0x80 | 0x08000000;
            return parameters;
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Rectangle border = Rectangle.Inflate(opening, 1, 1);
        using (var pen = new Pen(ShootTheme.Accent, 2) { DashStyle = DashStyle.Dot })
            e.Graphics.DrawRectangle(pen, border);
    }
}
