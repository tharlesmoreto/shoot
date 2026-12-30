using System;
using System.Drawing;
using System.Windows.Forms;

internal sealed class ChoiceSelector : Button
{
    private sealed class SelectorOptions : Control
    {
        private readonly string[] choices;
        private readonly Action<int> choose;
        private int hovered = -1;
        private int keyboardRow;
        public int Selected { get; set; }

        public SelectorOptions(string[] choices, Action<int> choose)
        {
            this.choices = choices;
            this.choose = choose;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable, true);
            TabStop = true;
            AccessibleRole = AccessibleRole.List;
            AccessibleDescription = String.Join(", ", choices);
        }

        public void ResetFocus(int selected)
        {
            Selected = keyboardRow = selected;
            hovered = -1;
            Invalidate();
        }

        private int RowAt(Point point)
        {
            return ClientRectangle.Contains(point) ? Math.Min(choices.Length - 1, point.Y * choices.Length / Height) : -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int row = RowAt(e.Location);
            if (hovered == row) return;
            hovered = row;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            hovered = -1;
            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            int row = RowAt(e.Location);
            if (e.Button == MouseButtons.Left && row >= 0) choose(row);
        }

        protected override bool IsInputKey(Keys keyData)
        {
            return keyData == Keys.Up || keyData == Keys.Down || keyData == Keys.Home ||
                keyData == Keys.End || keyData == Keys.Enter || keyData == Keys.Space || base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            switch (e.KeyCode)
            {
                case Keys.Up: keyboardRow = Math.Max(0, keyboardRow - 1); break;
                case Keys.Down: keyboardRow = Math.Min(choices.Length - 1, keyboardRow + 1); break;
                case Keys.Home: keyboardRow = 0; break;
                case Keys.End: keyboardRow = choices.Length - 1; break;
                case Keys.Enter:
                case Keys.Space: choose(keyboardRow); break;
                default: base.OnKeyDown(e); return;
            }
            e.Handled = true;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(ShootTheme.ControlBackground);
            if (Width < 21 || Height < 21) return;
            const TextFormatFlags flags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
                TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using (var edge = RoundedSelector(new Rectangle(1, 1, Width - 3, Height - 3)))
            using (var outline = new Pen(Color.FromArgb(105, 158, 150)))
            using (var selectedFill = new SolidBrush(ShootTheme.SelectedBackground))
            using (var focusedFill = new SolidBrush(Color.FromArgb(49, 57, 70)))
            {
                var state = e.Graphics.Save();
                e.Graphics.SetClip(edge);
                for (int i = 0; i < choices.Length; i++)
                {
                    int top = i * Height / choices.Length;
                    int height = (i + 1) * Height / choices.Length - top;
                    if (i == Selected || i == hovered || (Focused && i == keyboardRow))
                        e.Graphics.FillRectangle(i == Selected ? selectedFill : focusedFill, 0, top, Width, height);
                    TextRenderer.DrawText(e.Graphics, choices[i], Font,
                        new Rectangle(15, top, Math.Max(0, Width - 30), height),
                        i == Selected ? ShootTheme.Accent : ShootTheme.TextColor, flags);
                }
                e.Graphics.Restore(state);
                e.Graphics.DrawPath(outline, edge);
            }
        }
    }

    private readonly ToolStripDropDown options = new ToolStripDropDown();
    private readonly SelectorOptions optionRows;
    private readonly ToolStripControlHost optionHost;
    private readonly string[] formats;
    private int selectedIndex;
    public event EventHandler SelectedIndexChanged;

    public ChoiceSelector(params string[] choices)
    {
        formats = choices.Length > 0 ? choices : new[] { "PNG", "JPEG" };
        Height = 35;
        BackColor = ShootTheme.ControlBackground;
        ForeColor = ShootTheme.TextColor;
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        AccessibleName = "Formato padrão ao salvar";
        options.AutoSize = false;
        options.Padding = Padding.Empty;
        options.BackColor = ShootTheme.ControlBackground;
        options.Renderer = new FormatMenuRenderer();
        options.DropShadowEnabled = false;
        options.Opened += delegate { RoundOptions(); optionRows.Focus(); Invalidate(); };
        options.Closing += delegate(object sender, ToolStripDropDownClosingEventArgs e)
        {
            // Let the selector handle its own click before the popup dismisses itself.
            if (e.CloseReason == ToolStripDropDownCloseReason.AppClicked &&
                Visible && ClientRectangle.Contains(PointToClient(Cursor.Position)))
                e.Cancel = true;
        };
        options.Closed += delegate { Invalidate(); };
        options.SizeChanged += delegate { RoundOptions(); };
        optionRows = new SelectorOptions(formats, delegate(int index)
        {
            SelectedIndex = index;
            options.Close();
            Focus();
        });
        optionHost = new ToolStripControlHost(optionRows) { AutoSize = false, Margin = Padding.Empty,
            Padding = Padding.Empty };
        options.Items.Add(optionHost);
        Text = formats[0];
    }

    public int SelectedIndex
    {
        get { return selectedIndex; }
        set
        {
            if (selectedIndex == value) return;
            selectedIndex = value;
            Text = formats[value];
            if (SelectedIndexChanged != null) SelectedIndexChanged(this, EventArgs.Empty);
            Invalidate();
        }
    }

    internal void SetOptionLabels(params string[] labels)
    {
        if (labels.Length != formats.Length) throw new ArgumentException("Option count must stay the same.");
        Array.Copy(labels, formats, labels.Length);
        Text = formats[selectedIndex];
        optionRows.AccessibleDescription = String.Join(", ", formats);
        optionRows.Invalidate();
    }

    protected override void OnClick(EventArgs e)
    {
        base.OnClick(e);
        if (options.Visible)
        {
            options.Close();
            Focus();
            return;
        }
        optionRows.Font = Font;
        optionRows.AccessibleName = AccessibleName;
        optionRows.ResetFocus(selectedIndex);
        SizeOptionsMenu();
        options.Show(PointToScreen(new Point(0, Height + 6)), ToolStripDropDownDirection.BelowRight);
    }

    private void SizeOptionsMenu()
    {
        var menuSize = new Size(Width, Math.Max(39, Font.Height + 19) * formats.Length);
        options.MinimumSize = Size.Empty;
        options.MaximumSize = Size.Empty;
        options.Size = menuSize;
        options.MinimumSize = options.MaximumSize = menuSize;
        optionHost.Size = menuSize;
        optionRows.Size = optionHost.Size;
        RoundOptions();
    }

    private void RoundOptions()
    {
        if (options.Width < 20 || options.Height < 20) return;
        using (var shape = RoundedSelector(new Rectangle(Point.Empty, options.Size)))
            options.Region = new Region(shape);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(Parent == null ? ShootTheme.PanelBackground : Parent.BackColor);
        if (Width < 16 || Height < 16) return;
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        using (var shape = RoundedSelector(new Rectangle(0, 0, Width - 1, Height - 1)))
        using (var fill = new SolidBrush(ShootTheme.ControlBackground))
        using (var outline = new Pen(options.Visible || Focused ? ShootTheme.Accent : Color.FromArgb(78, 112, 112)))
        {
            e.Graphics.FillPath(fill, shape);
            e.Graphics.DrawPath(outline, shape);
        }
        TextRenderer.DrawText(e.Graphics, Text, Font,
            new Rectangle(12, 0, Math.Max(0, Width - 42), Height), ForeColor,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        int x = Width - 17;
        int y = Height / 2;
        int direction = options.Visible ? -1 : 1;
        using (var pen = new Pen(ShootTheme.Accent, 1.5f))
            e.Graphics.DrawLines(pen, new[] { new Point(x - 4, y - 2 * direction),
                new Point(x, y + 2 * direction), new Point(x + 4, y - 2 * direction) });
    }

    private static System.Drawing.Drawing2D.GraphicsPath RoundedSelector(Rectangle bounds)
    {
        return ShootTheme.RoundedPath(bounds, ShootTheme.CornerDiameter);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) options.Dispose();
        base.Dispose(disposing);
    }

    private sealed class FormatMenuRenderer : ToolStripRenderer
    {
        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            e.Graphics.Clear(ShootTheme.ControlBackground);
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e) { }
    }
}
