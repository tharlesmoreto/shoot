using System;
using System.Drawing;
using System.Windows.Forms;

internal sealed partial class AreaSelector
{
    private sealed class ToolbarButton : Button
    {
        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(BackColor);
            var graphics = e.Graphics;
            var state = graphics.Save();
            graphics.TranslateTransform((Width - 16) / 2f, (Height - 16) / 2f);
            graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using (var pen = new Pen(ForeColor, 1.35f))
            using (var brush = new SolidBrush(ForeColor))
            {
                pen.StartCap = pen.EndCap = System.Drawing.Drawing2D.LineCap.Round;
                pen.LineJoin = System.Drawing.Drawing2D.LineJoin.Round;
                switch (Text)
                {
                    case "✥":
                        DrawPath(graphics, pen, 8, 2, 8, 14);
                        DrawPath(graphics, pen, 2, 8, 14, 8);
                        DrawPath(graphics, pen, 6, 4, 8, 2, 10, 4);
                        DrawPath(graphics, pen, 6, 12, 8, 14, 10, 12);
                        DrawPath(graphics, pen, 4, 6, 2, 8, 4, 10);
                        DrawPath(graphics, pen, 12, 6, 14, 8, 12, 10);
                        break;
                    case "✎":
                        DrawPath(graphics, pen, 2, 14, 3, 10, 11, 2, 14, 5, 6, 13, 2, 14);
                        DrawPath(graphics, pen, 9, 4, 12, 7);
                        break;
                    case "□":
                        graphics.DrawRectangle(pen, 2.5f, 3.5f, 11, 9);
                        break;
                    case "●":
                        graphics.DrawEllipse(pen, 2, 2, 12, 12);
                        using (var recording = new SolidBrush(Color.FromArgb(240, 92, 102)))
                            graphics.FillEllipse(recording, 5, 5, 6, 6);
                        break;
                    case "■":
                        graphics.FillRectangle(brush, 2.5f, 3.5f, 11, 9);
                        break;
                    case "╱":
                        DrawPath(graphics, pen, 2.5f, 13.5f, 13.5f, 2.5f);
                        break;
                    case "↗":
                        DrawPath(graphics, pen, 2.5f, 13.5f, 13.5f, 2.5f, 8.5f, 2.5f);
                        DrawPath(graphics, pen, 13.5f, 2.5f, 13.5f, 7.5f);
                        break;
                    case "▰":
                        DrawPath(graphics, pen, 2, 12, 3, 8, 11, 2, 14, 6, 6, 12, 2, 12);
                        DrawPath(graphics, pen, 3, 8, 6, 12);
                        DrawPath(graphics, pen, 2, 14.5f, 8, 14.5f);
                        break;
                    case "T":
                        DrawPath(graphics, pen, 3, 3, 13, 3);
                        DrawPath(graphics, pen, 8, 3, 8, 13);
                        DrawPath(graphics, pen, 6, 13, 10, 13);
                        break;
                    case "◇":
                        DrawPath(graphics, pen, 1.5f, 10, 8.5f, 2.5f, 14.5f, 8,
                            9, 14, 5.5f, 14, 1.5f, 10);
                        DrawPath(graphics, pen, 5, 6.3f, 10.8f, 12);
                        break;
                    case "↕":
                        DrawPath(graphics, pen, 8, 2, 8, 14);
                        DrawPath(graphics, pen, 5, 5, 8, 2, 11, 5);
                        DrawPath(graphics, pen, 5, 11, 8, 14, 11, 11);
                        break;
                    case "⧉":
                        DrawPath(graphics, pen, 3, 11, 2, 11, 2, 2, 10, 2, 10, 3);
                        graphics.DrawRectangle(pen, 5, 5, 9, 9);
                        break;
                    case "↓":
                        DrawPath(graphics, pen, 8, 2, 8, 10);
                        DrawPath(graphics, pen, 5, 7, 8, 10, 11, 7);
                        DrawPath(graphics, pen, 2, 10, 2, 14, 14, 14, 14, 10);
                        break;
                    case "📌":
                        graphics.TranslateTransform(8, 8);
                        graphics.RotateTransform(38);
                        graphics.TranslateTransform(-8, -8);
                        DrawPath(graphics, pen, 5, 2.5f, 11, 2.5f, 11, 4,
                            9.5f, 4, 9.5f, 7, 11.5f, 9, 11.5f, 10.5f,
                            4.5f, 10.5f, 4.5f, 9, 6.5f, 7, 6.5f, 4, 5, 4, 5, 2.5f);
                        DrawPath(graphics, pen, 8, 10.5f, 8, 15);
                        break;
                    case "×":
                        DrawPath(graphics, pen, 4, 4, 12, 12);
                        DrawPath(graphics, pen, 4, 12, 12, 4);
                        break;
                    case "↶":
                        DrawPath(graphics, pen, 5.5f, 2.5f, 2, 6, 5.5f, 9.5f);
                        graphics.DrawBezier(pen, 2, 6, 9, 6, 14, 4.5f, 14, 13);
                        break;
                    case "↷":
                        DrawPath(graphics, pen, 10.5f, 2.5f, 14, 6, 10.5f, 9.5f);
                        graphics.DrawBezier(pen, 14, 6, 7, 6, 2, 4.5f, 2, 13);
                        break;
                    default:
                        graphics.Restore(state);
                        TextRenderer.DrawText(graphics, Text, Font, ClientRectangle, ForeColor,
                            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                            TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                        return;
                }
            }
            graphics.Restore(state);
        }

        private static void DrawPath(Graphics graphics, Pen pen, params float[] coordinates)
        {
            var points = new PointF[coordinates.Length / 2];
            for (int i = 0; i < points.Length; i++)
                points[i] = new PointF(coordinates[i * 2], coordinates[i * 2 + 1]);
            graphics.DrawLines(pen, points);
        }
    }

    private sealed class ThicknessMenuRenderer : ToolStripRenderer
    {
        public Color Ink { get; set; }

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            e.Graphics.Clear(ToolbarColor);
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e) { }
        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e) { }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            var item = (ToolStripMenuItem)e.Item;
            Color fill = item.Checked ? Color.FromArgb(35, 59, 62) :
                item.Selected ? Color.FromArgb(39, 45, 56) : ToolbarColor;
            using (var brush = new SolidBrush(fill))
                e.Graphics.FillRectangle(brush, new Rectangle(Point.Empty, item.Size));
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            var item = (ToolStripMenuItem)e.Item;
            int center = item.Height / 2;
            var graphicsState = e.Graphics.Save();
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using (var pen = new Pen(Ink, Math.Max(1f, (int)item.Tag * 0.43f)))
            {
                pen.StartCap = pen.EndCap = System.Drawing.Drawing2D.LineCap.Round;
                e.Graphics.DrawLine(pen, 17, center, 62, center);
            }
            e.Graphics.Restore(graphicsState);
            TextRenderer.DrawText(e.Graphics, item.Text, item.Font,
                new Rectangle(78, 0, item.Width - 90, item.Height), item.Checked ? AccentColor : Color.White,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }
    }

    private void AddDrawingTool(Tool tool, string icon, string label)
    {
        Button button = AddAction(icon, label,
            delegate
            {
                if (activeTool == tool && IsFreehandTool) ChooseThickness();
                else SetDrawingTool(activeTool == tool ? Tool.None : tool);
            }, sideTools);
        toolButtons.Add(tool, button);
        UpdateToolButton(tool, button);
    }

    private Button AddAction(string icon, string label, Action action, FlowLayoutPanel panel = null)
    {
        var button = new ToolbarButton
        {
            Text = icon, AccessibleName = AppLanguage.Get(label), Size = new Size(27, 27), Margin = new Padding(1),
            Font = new Font("Segoe UI Symbol", 11), BackColor = ToolbarColor, ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat, UseVisualStyleBackColor = false
        };
        button.FlatAppearance.BorderSize = 0;
        button.FlatAppearance.MouseOverBackColor = ToolbarColor;
        button.FlatAppearance.MouseDownBackColor = ToolbarColor;
        button.MouseEnter += delegate
        {
            if (dragging) return;
            HideToolHint();
            hintButton = button;
            hintTimer.Start();
        };
        button.MouseLeave += delegate { if (hintButton == button) HideToolHint(); };
        button.MouseDown += delegate { HideToolHint(); };
        button.VisibleChanged += delegate { if (!button.Visible && hintButton == button) HideToolHint(); };
        button.Click += delegate { action(); };
        (panel ?? toolbar).Controls.Add(button);
        return button;
    }

    private void HideToolHint()
    {
        hintTimer.Stop();
        hintButton = null;
        if (!hintVisible) return;
        hintVisible = false;
        Invalidate();
    }

    private void DrawToolHint(Graphics graphics)
    {
        if (!hintVisible || hintButton == null || !hintButton.Visible || dragging) return;
        string text = hintButton.AccessibleName;
        Font hintFont = SystemFonts.StatusFont;
        Size size = TextRenderer.MeasureText(text, hintFont) + new Size(8, 4);
        Rectangle anchor = RectangleToClient(hintButton.RectangleToScreen(hintButton.ClientRectangle));
        Rectangle monitor = RectangleToClient(Screen.FromControl(hintButton).Bounds);
        const int gap = 7;
        int x;
        int y;
        if (hintButton.Parent == sideTools)
        {
            x = anchor.Right + gap;
            if (x + size.Width > monitor.Right) x = anchor.Left - gap - size.Width;
            y = anchor.Top + (anchor.Height - size.Height) / 2;
        }
        else
        {
            x = anchor.Left + (anchor.Width - size.Width) / 2;
            y = toolbar.Bottom + gap;
            if (y + size.Height > monitor.Bottom) y = toolbar.Top - gap - size.Height;
        }
        var bounds = new Rectangle(FitPosition(x, size.Width, monitor.Left, monitor.Right),
            FitPosition(y, size.Height, monitor.Top, monitor.Bottom), size.Width, size.Height);
        const int arc = 12;
        var state = graphics.Save();
        graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        using (var outline = new System.Drawing.Drawing2D.GraphicsPath())
        using (var background = new SolidBrush(Color.FromArgb(173, 187, 202)))
        {
            outline.AddArc(bounds.Left, bounds.Top, arc, arc, 180, 90);
            outline.AddArc(bounds.Right - arc, bounds.Top, arc, arc, 270, 90);
            outline.AddArc(bounds.Right - arc, bounds.Bottom - arc, arc, arc, 0, 90);
            outline.AddArc(bounds.Left, bounds.Bottom - arc, arc, arc, 90, 90);
            outline.CloseFigure();
            graphics.FillPath(background, outline);
        }
        graphics.Restore(state);
        TextRenderer.DrawText(graphics, text, hintFont, bounds, Color.FromArgb(33, 33, 33),
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
    }

    private void ChooseColor()
    {
        Color color;
        if (!PrintColors.Choose(this, out color)) return;
        markColor = color;
        colorButton.ForeColor = markColor;
        if (activeTool == Tool.None) SetDrawingTool(Tool.Outline);
    }

    private void SetDrawingTool(Tool tool)
    {
        if (tool == Tool.None && !CanAdjustSelection) return;
        activeTool = tool;
        if (tool == Tool.Eraser && eraserCursor == null) UpdateEraserCursor();
        Cursor = DrawingCursor;
        foreach (var entry in toolButtons)
            UpdateToolButton(entry.Key, entry.Value);
        UpdateThicknessButton();
        if (IsFreehandTool && sideTools.Visible) ChooseThickness();
        else if (thicknessMenu.Visible) thicknessMenu.Close();
    }

    private int StrokeThickness
    {
        get
        {
            if (activeTool == Tool.Eraser) return eraserThickness;
            return activeTool == Tool.Highlight ? highlightThickness : pencilThickness;
        }
    }

    private Cursor DrawingCursor
    {
        get
        {
            if (activeTool == Tool.None) return CanAdjustSelection ? Cursors.SizeAll : Cursors.Default;
            return activeTool == Tool.Eraser && eraserCursor != null ? eraserCursor.Cursor : Cursors.Cross;
        }
    }

    private void UpdateEraserCursor()
    {
        RoundEraserCursor replacement = RoundEraserCursor.Create(eraserThickness);
        if (replacement == null) return;
        RoundEraserCursor previous = eraserCursor;
        eraserCursor = replacement;
        Cursor = replacement.Cursor;
        if (previous != null) previous.Dispose();
    }

    private Color HighlightInk
    {
        get { return Color.FromArgb((highlightOpacity * 255 + 50) / 100, markColor); }
    }

    private void UpdateThicknessButton()
    {
        bool enabled = IsFreehandTool;
        // Leave the mouse target available for the tooltip when the tool cannot be used.
        thicknessButton.TabStop = enabled;
        thicknessButton.Text = enabled ? StrokeThickness.ToString() : "↕";
        thicknessButton.ForeColor = enabled ? Color.White : Color.FromArgb(130, 141, 155);
    }

    private void ChooseThickness()
    {
        if (!IsFreehandTool) return;
        bool highlighting = activeTool == Tool.Highlight;
        thicknessRenderer.Ink = highlighting ? HighlightInk : markColor;
        opacityHost.Available = highlighting;
        RefreshThicknessOptions();
        if (thicknessMenu.Visible) return;
        Size popupSize = thicknessMenu.GetPreferredSize(Size.Empty);
        Rectangle tools = sideTools.RectangleToScreen(sideTools.ClientRectangle);
        Rectangle actions = toolbar.RectangleToScreen(toolbar.ClientRectangle);
        Screen monitor = Screen.FromControl(thicknessButton);
        Rectangle available = monitor.WorkingArea;
        Rectangle button = thicknessButton.RectangleToScreen(thicknessButton.ClientRectangle);
        const int gap = 6;
        if (CoversMonitor(RectangleToClient(monitor.Bounds)))
        {
            // Open upward so the menu ends at the button and stays above the action bar.
            int right = tools.Left - gap;
            int anchorY = Math.Min(button.Bottom, available.Bottom);
            thicknessMenu.Show(new Point(right, anchorY), ToolStripDropDownDirection.AboveLeft);
            return;
        }

        int x = tools.Right + gap;
        if (x + popupSize.Width > available.Right)
            x = tools.Left - gap - popupSize.Width;
        x = FitPosition(x, popupSize.Width, available.Left, available.Right);

        int bottom = available.Bottom;
        int top = available.Top;
        int preferredY = button.Bottom - popupSize.Height;
        if (x < actions.Right && x + popupSize.Width > actions.Left)
        {
            if (actions.Bottom <= button.Top && available.Bottom - actions.Bottom - gap >= popupSize.Height)
                top = Math.Max(top, actions.Bottom + gap);
            else if (actions.Top - gap - available.Top >= popupSize.Height)
                bottom = Math.Min(bottom, actions.Top - gap);
        }
        int y = FitPosition(preferredY, popupSize.Height, top, bottom);
        thicknessMenu.Show(new Point(x, y));
    }

    private void ChangeThickness(object sender, EventArgs e)
    {
        int width = (int)((ToolStripMenuItem)sender).Tag;
        if (activeTool == Tool.Highlight) highlightThickness = width;
        else if (activeTool == Tool.Pencil) pencilThickness = width;
        else if (activeTool == Tool.Eraser)
        {
            eraserThickness = width;
            UpdateEraserCursor();
        }
        UpdateThicknessButton();
        RefreshThicknessOptions();
    }

    private void RefreshThicknessOptions()
    {
        foreach (ToolStripItem item in thicknessMenu.Items)
        {
            var option = item as ToolStripMenuItem;
            if (option != null) option.Checked = (int)option.Tag == StrokeThickness;
        }
    }

    private void UpdateToolButton(Tool tool, Button button)
    {
        bool available = tool != Tool.None || CanAdjustSelection;
        bool selected = available && tool == activeTool;
        Color background = selected ? Color.FromArgb(15, 18, 24) : ToolbarColor;
        button.BackColor = background;
        button.FlatAppearance.MouseOverBackColor = background;
        button.FlatAppearance.MouseDownBackColor = background;
        button.ForeColor = !available ? Color.FromArgb(130, 141, 155) : selected ? AccentColor : Color.White;
        button.TabStop = available;
        button.Invalidate();
    }

    private void ShowToolbar()
    {
        Point corner = new Point(Selection.Right - 1, Selection.Bottom - 1);
        Rectangle local = RectangleToClient(Screen.FromPoint(PointToScreen(corner)).Bounds);
        Size bottomSize = FitToolbar(toolbar, false);
        Size sideSize = FitToolbar(sideTools, true);
        const int gap = 3;

        if (CoversMonitor(local))
        {
            const int inset = 9;
            int right = Math.Min(Selection.Right, local.Right) - inset;
            int bottom = Math.Min(Selection.Bottom, local.Bottom) - inset;
            toolbar.Location = new Point(right - bottomSize.Width, bottom - bottomSize.Height);
            sideTools.Location = new Point(right - sideSize.Width, toolbar.Top - gap - sideSize.Height);
        }
        else if (Selection.Bottom + gap + bottomSize.Height > local.Bottom)
        {
            var topLeft = new Point(Selection.Left, Selection.Top);
            local = RectangleToClient(Screen.FromPoint(PointToScreen(topLeft)).Bounds);
            int actionsX = FitPosition(Selection.Left, bottomSize.Width, local.Left, local.Right);
            int actionsY = FitPosition(Selection.Top - gap - bottomSize.Height, bottomSize.Height,
                local.Top, local.Bottom);
            int toolsX = Selection.Left - gap - sideSize.Width;
            if (toolsX < local.Left) toolsX = Selection.Right + gap;
            toolbar.Location = new Point(actionsX, actionsY);
            sideTools.Location = new Point(
                FitPosition(toolsX, sideSize.Width, local.Left, local.Right),
                FitPosition(Selection.Top, sideSize.Height, actionsY + bottomSize.Height + gap, local.Bottom));
        }
        else
        {
            int toolsX = Selection.Right + gap;
            if (toolsX + sideSize.Width > local.Right) toolsX = Selection.Left - gap - sideSize.Width;
            toolbar.Location = new Point(
                FitPosition(Selection.Right - bottomSize.Width, bottomSize.Width, local.Left, local.Right),
                Selection.Bottom + gap);
            sideTools.Location = new Point(
                FitPosition(toolsX, sideSize.Width, local.Left, local.Right),
                FitPosition(Selection.Bottom - sideSize.Height, sideSize.Height, local.Top, local.Bottom));
        }
        toolbar.Visible = true;
        sideTools.Visible = true;
    }

    private bool CoversMonitor(Rectangle monitor)
    {
        const int edgeTolerance = 2;
        return Selection.Left <= monitor.Left + edgeTolerance &&
            Selection.Top <= monitor.Top + edgeTolerance &&
            Selection.Right >= monitor.Right - edgeTolerance &&
            Selection.Bottom >= monitor.Bottom - edgeTolerance;
    }

    private static int FitPosition(int position, int length, int minimum, int maximum)
    {
        return Math.Max(minimum, Math.Min(position, maximum - length));
    }

    private static Size FitToolbar(FlowLayoutPanel panel, bool vertical)
    {
        int along = 0;
        int across = 0;
        foreach (Control button in panel.Controls)
        {
            int width = button.Width + button.Margin.Horizontal;
            int height = button.Height + button.Margin.Vertical;
            along += vertical ? height : width;
            across = Math.Max(across, vertical ? width : height);
        }
        Size size = new Size((vertical ? across : along) + panel.Padding.Horizontal,
            (vertical ? along : across) + panel.Padding.Vertical);
        if (panel.Size == size && panel.Region != null) return size;

        panel.Size = size;
        RoundSelectionControl(panel);
        return size;
    }

    private static void RoundSelectionControl(Control control)
    {
        Size size = control.ClientSize;
        int arc = Math.Min(16, Math.Min(size.Width, size.Height));
        if (arc < 2) return;
        using (var path = ShootTheme.RoundedPath(new Rectangle(Point.Empty, size), arc))
            control.Region = new Region(path);
    }
}
