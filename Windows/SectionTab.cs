using System.Drawing;
using System.Windows.Forms;

internal sealed class SectionTab : Button
{
    public bool IsSelected { get; set; }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(IsSelected ? ShootTheme.PanelBackground : ShootTheme.WindowBackground);
        using (var border = new Pen(ShootTheme.ControlBackground))
        {
            int right = Width - 1;
            int bottom = Height - 1;
            e.Graphics.DrawLines(border, new[]
            {
                new Point(0, bottom), new Point(0, 0), new Point(right, 0), new Point(right, bottom)
            });
            if (!IsSelected) e.Graphics.DrawLine(border, 0, bottom, right, bottom);
        }
        TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, IsSelected ? ShootTheme.TextColor : ShootTheme.MutedText,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        if (Focused && ShowFocusCues)
            ControlPaint.DrawFocusRectangle(e.Graphics, Rectangle.Inflate(ClientRectangle, -4, -4));
    }
}
