using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

internal static class InstallerAppearance
{
    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int length);

    internal static void ApplyDarkCaption(IntPtr handle)
    {
        int enabled = 1;
        if (DwmSetWindowAttribute(handle, 20, ref enabled, sizeof(int)) != 0)
            DwmSetWindowAttribute(handle, 19, ref enabled, sizeof(int));
    }

    internal static FlowLayoutPanel MakeFooter(DockStyle dock)
    {
        return new FlowLayoutPanel
        {
            Dock = dock, Height = 53, Margin = Padding.Empty,
            BackColor = ShootTheme.PanelBackground, Padding = new Padding(10, 9, 10, 0),
            FlowDirection = FlowDirection.RightToLeft, WrapContents = false
        };
    }

    internal static Button MakeButton(string text, Action action, bool primary = false)
    {
        var button = new Button
        {
            Text = text, AutoSize = true, MinimumSize = new Size(98, 33),
            Padding = new Padding(9, 1, 9, 1), Margin = new Padding(6, 0, 0, 0), FlatStyle = FlatStyle.Flat,
            BackColor = primary ? ShootTheme.Accent : ShootTheme.ControlBackground,
            ForeColor = primary ? ShootTheme.WindowBackground : ShootTheme.TextColor
        };
        button.FlatAppearance.BorderSize = 0;
        button.Click += delegate { action(); };
        return button;
    }
}
