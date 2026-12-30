using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

internal sealed class ShootCheckBox : CheckBox
{
    public ShootCheckBox()
    {
        FlatStyle = FlatStyle.Flat;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer, true);
    }

    protected override void OnCheckedChanged(EventArgs e)
    {
        Invalidate();
        base.OnCheckedChanged(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics graphics = e.Graphics;
        // Paint the complete background before drawing over the checkbox's buffer.
        using (var background = new SolidBrush(BackColor))
            graphics.FillRectangle(background, ClientRectangle);

        float scale = graphics.DpiX / 96f;
        int size = (int)Math.Round(12 * scale);
        int top = (Height - size) / 2;
        int textLeft = (int)Math.Round(18 * scale);
        var label = new Rectangle(textLeft, 0, Math.Max(0, Width - textLeft), Height);
        Color textColor = Enabled ? ForeColor : ShootTheme.MutedText;

        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using (var outline = ShootTheme.RoundedPath(new Rectangle(1, top, size - 1, size - 1),
            Math.Max(2, (int)Math.Round(3 * scale))))
        using (var fill = new SolidBrush(Checked ? ShootTheme.Accent : ShootTheme.ControlBackground))
        using (var border = new Pen(Checked ? ShootTheme.Accent : ShootTheme.MutedText))
        {
            graphics.FillPath(fill, outline);
            graphics.DrawPath(border, outline);
        }

        if (Checked)
        {
            using (var tick = new Pen(ShootTheme.WindowBackground, 1.6f * scale))
            {
                tick.StartCap = tick.EndCap = LineCap.Round;
                tick.LineJoin = LineJoin.Round;
                graphics.DrawLines(tick, new[]
                {
                    new PointF(1 + size * .23f, top + size * .48f),
                    new PointF(1 + size * .40f, top + size * .67f),
                    new PointF(1 + size * .72f, top + size * .30f)
                });
            }
        }

        var flags = AutoSize ? TextFormatFlags.SingleLine : TextFormatFlags.WordBreak;
        flags |= TextFormatFlags.NoPadding;
        if (!ShowKeyboardCues) flags |= TextFormatFlags.HidePrefix;
        Size textSize = TextRenderer.MeasureText(graphics, Text, Font, label.Size, flags);
        label.Y = Math.Max(0, (Height - textSize.Height) / 2);
        label.Height -= label.Y;
        TextRenderer.DrawText(graphics, Text, Font, label, textColor, flags);
        if (Focused && ShowFocusCues)
        {
            label.Size = new Size(Math.Min(label.Width, textSize.Width), Math.Min(label.Height, textSize.Height));
            ControlPaint.DrawFocusRectangle(graphics, label, textColor, BackColor);
        }
    }
}
