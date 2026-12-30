using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

internal sealed partial class AreaSelector : Form
{
    private enum Tool { None, Pencil, Outline, Cover, Arrow, Text, Highlight, Line, Eraser }

    private sealed class TextNote
    {
        public string Value;
        public Color Color;
        public Point Location;
        public Size Size;
        public bool HasInk = true;
        public bool InkDirty;
        public readonly List<Region> Erased = new List<Region>();
    }

    private sealed class AnnotationUndo
    {
        public Rectangle Area;
        public Bitmap Pixels;
        public Action RestoreText;
        public Action ReapplyText;
        public Action ReleaseUndoneText;
        public Rectangle? SelectionBefore;
        public Rectangle? SelectionAfter;
    }

    private readonly Bitmap screenshot;
    private Bitmap originalScreenshot;
    private static int eraserThickness = 20;
    private RoundEraserCursor eraserCursor;

    private readonly FlowLayoutPanel toolbar;
    private readonly FlowLayoutPanel sideTools;
    private readonly Button colorButton;
    private readonly Dictionary<Tool, Button> toolButtons = new Dictionary<Tool, Button>();
    private readonly Button thicknessButton;
    private readonly Button undoButton;
    private readonly Button redoButton;
    private readonly ContextMenuStrip thicknessMenu;
    private readonly ToolStripControlHost opacityHost;
    private readonly ThicknessMenuRenderer thicknessRenderer = new ThicknessMenuRenderer();
    private static int pencilThickness = 3;
    private static int highlightThickness = 13;
    private static int highlightOpacity = 41;
    private readonly List<Point> stroke = new List<Point>();
    private bool straightHighlight;
    private readonly Stack<AnnotationUndo> undoHistory = new Stack<AnnotationUndo>();
    private readonly Stack<AnnotationUndo> redoHistory = new Stack<AnnotationUndo>();
    private readonly System.Windows.Forms.Timer hintTimer = new System.Windows.Forms.Timer { Interval = 430 };
    private Button hintButton;
    private bool hintVisible;
    private static readonly Color ToolbarColor = Color.FromArgb(26, 29, 36);
    private static readonly Color AccentColor = Color.FromArgb(93, 238, 202);
    private Color markColor = PrintColors.Current;
    private Point start;
    private bool dragging;
    private bool selecting = true;
    private Tool activeTool;
    private Point dragEnd;
    private readonly List<TextNote> textNotes = new List<TextNote>();
    private TextBox textEditor;
    private TextNote editingNote;
    private readonly System.Windows.Forms.Timer caretTimer = new System.Windows.Forms.Timer();
    private bool caretVisible;
    private Point textOrigin;
    private TextNote movingText;
    private bool textDragStarted;
    private Point originalTextPosition;
    private readonly Font annotationFont = new Font("Segoe UI", 18, FontStyle.Regular, GraphicsUnit.Pixel);
    private bool moving;
    private bool hasAnnotations;
    private Rectangle rasterAnnotationBounds;
    private Rectangle dragArea;
    private Rectangle resizeOrigin;
    private int resizeX;
    private int resizeY;
    private Rectangle handleArea;
    private Point[] resizeHandles;
    private static readonly int[] HandleDirectionsX = { -1, 0, 1, -1, 1, -1, 0, 1 };
    private static readonly int[] HandleDirectionsY = { -1, -1, -1, 0, 0, 1, 1, 1 };
    public Rectangle Selection { get; private set; }
    public bool PinRequested { get; private set; }
    public bool RecordingRequested { get; private set; }
    public RecordingAudioMode RecordingAudio { get; private set; }
    public RecordingAudioMode DefaultRecordingAudio { get; set; }
    internal Action<Rectangle> PrepareRecording { get; set; }
    private bool CanAdjustSelection { get { return !hasAnnotations; } }

    public AreaSelector(Bitmap screenshot, Rectangle bounds, Rectangle initial)
    {
        this.screenshot = screenshot;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        Bounds = bounds;
        ShowInTaskbar = false;
        TopMost = true;
        DoubleBuffered = true;
        Cursor = Cursors.Cross;
        KeyPreview = true;

        hintTimer.Tick += delegate
        {
            hintTimer.Stop();
            if (hintButton == null || dragging || !hintButton.Visible ||
                !hintButton.RectangleToScreen(hintButton.ClientRectangle).Contains(Cursor.Position)) return;
            hintVisible = true;
            Invalidate();
        };

        caretTimer.Tick += delegate
        {
            caretVisible = !caretVisible;
            Invalidate(Selection);
        };

        toolbar = new FlowLayoutPanel
        {
            WrapContents = false, Visible = false, Cursor = Cursors.Default,
            BackColor = ToolbarColor, Padding = new Padding(4)
        };
        sideTools = new FlowLayoutPanel
        {
            WrapContents = false, Visible = false, Cursor = Cursors.Default,
            FlowDirection = FlowDirection.TopDown, BackColor = ToolbarColor, Padding = new Padding(4)
        };
        AddDrawingTool(Tool.None, "✥", "Mover");
        toolButtons[Tool.None].ForeColor = AccentColor;
        AddDrawingTool(Tool.Pencil, "✎", "Lápis");
        AddDrawingTool(Tool.Outline, "□", "Retângulo de contorno");
        AddDrawingTool(Tool.Cover, "■", "Retângulo preenchido");
        AddDrawingTool(Tool.Line, "╱", "Linha reta");
        AddDrawingTool(Tool.Arrow, "↗", "Seta");
        AddDrawingTool(Tool.Highlight, "▰", "Marca-texto");
        AddDrawingTool(Tool.Text, "T", "Adicionar texto");
        AddDrawingTool(Tool.Eraser, "◇", "Borracha");
        colorButton = AddAction("■", "Escolher cor", ChooseColor, sideTools);
        colorButton.ForeColor = markColor;
        thicknessButton = AddAction("↕", "Espessura", ChooseThickness, sideTools);
        AddAction("●", "Gravar tela", BeginRecording, sideTools);
        thicknessMenu = new ContextMenuStrip { BackColor = ToolbarColor, ForeColor = Color.White,
            Renderer = thicknessRenderer, ShowImageMargin = false, ShowCheckMargin = false,
            Padding = new Padding(4), DropShadowEnabled = false };
        thicknessMenu.SizeChanged += delegate { RoundSelectionControl(thicknessMenu); };
        thicknessMenu.Closing += delegate(object sender, ToolStripDropDownClosingEventArgs e)
        {
            if (e.CloseReason == ToolStripDropDownCloseReason.ItemClicked) e.Cancel = true;
        };
        foreach (int width in new[] { 2, 3, 5, 8, 13, 18, 20, 24, 32 })
        {
            var item = new ToolStripMenuItem(width + " px")
            {
                Tag = width, AutoSize = false, Size = new Size(136, 28), Margin = Padding.Empty
            };
            item.Click += ChangeThickness;
            thicknessMenu.Items.Add(item);
        }
        var opacityPanel = new Panel { BackColor = ToolbarColor, Size = new Size(136, 54) };
        var opacityLabel = new Label
        {
            Text = AppLanguage.Get("Opacidade"), ForeColor = Color.White, AutoSize = true, Location = new Point(8, 6)
        };
        var opacityValue = new Label
        {
            Text = highlightOpacity + "%", ForeColor = AccentColor, TextAlign = ContentAlignment.MiddleRight,
            Bounds = new Rectangle(81, 4, 47, 20)
        };
        var opacitySlider = new QualitySlider
        {
            Minimum = 5, Maximum = 100, Value = highlightOpacity, TickStyle = TickStyle.None,
            AutoSize = false, Bounds = new Rectangle(5, 24, 126, 26), BackColor = ToolbarColor,
            AccessibleName = AppLanguage.Get("Opacidade do marca-texto"), SmallChange = 1, LargeChange = 10
        };
        opacitySlider.ValueChanged += delegate
        {
            highlightOpacity = opacitySlider.Value;
            opacityValue.Text = highlightOpacity + "%";
            thicknessRenderer.Ink = HighlightInk;
            thicknessMenu.Invalidate();
        };
        opacityPanel.Controls.Add(opacityLabel);
        opacityPanel.Controls.Add(opacityValue);
        opacityPanel.Controls.Add(opacitySlider);
        opacityHost = new ToolStripControlHost(opacityPanel)
        {
            AutoSize = false, Size = opacityPanel.Size, Padding = Padding.Empty, Margin = Padding.Empty
        };
        thicknessMenu.Items.Add(opacityHost);
        opacityHost.Visible = false;
        RoundSelectionControl(thicknessMenu);
        UpdateThicknessButton();
        undoButton = AddAction("↶", "Desfazer (Ctrl+Z)", delegate { ApplyAnnotationHistory(false); });
        redoButton = AddAction("↷", "Refazer (Ctrl+Y)", delegate { ApplyAnnotationHistory(true); });
        UpdateHistoryButtons();
        AddAction("⧉", "Copiar (Ctrl+C)", CopySelection);
        AddAction("↓", "Baixar (Ctrl+S)", SaveSelection);
        AddAction("📌", "Fixar na tela (Ctrl+F)", PinSelection);

        AddAction("×", "Cancelar (Esc)", delegate { DialogResult = DialogResult.Cancel; });
        Controls.Add(toolbar);
        Controls.Add(sideTools);
        Rectangle overlap = Rectangle.Intersect(initial, bounds);
        if (overlap.Width > 0 && overlap.Height > 0)
        {
            overlap.Offset(-bounds.X, -bounds.Y);
            Selection = overlap;
            selecting = false;
            Cursor = Cursors.SizeAll;
        }
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        if (!selecting) ShowToolbar();
        Activate();
        Focus();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            hintTimer.Dispose();
            if (originalScreenshot != null) originalScreenshot.Dispose();
            if (eraserCursor != null)
            {
                Cursor = Cursors.Default;
                eraserCursor.Dispose();
                eraserCursor = null;
            }
            thicknessMenu.Dispose();
            annotationFont.Dispose();
            caretTimer.Dispose();
            ClearRedoHistory();
            while (undoHistory.Count > 0)
            {
                Bitmap previous = undoHistory.Pop().Pixels;
                if (previous != null) previous.Dispose();
            }
            foreach (TextNote note in textNotes)
                foreach (Region erased in note.Erased) erased.Dispose();
        }
        base.Dispose(disposing);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Rectangle repaint = Rectangle.Intersect(e.ClipRectangle, ClientRectangle);
        if (repaint.IsEmpty) return;
        e.Graphics.DrawImage(originalScreenshot ?? screenshot, repaint, repaint, GraphicsUnit.Pixel);
        using (var shade = new SolidBrush(Color.FromArgb(145, 12, 20, 36)))
            e.Graphics.FillRectangle(shade, repaint);
        Rectangle visibleArea = selecting ? dragArea : Selection;
        if (visibleArea.Width > 0 && visibleArea.Height > 0)
        {
            Rectangle visibleRepaint = Rectangle.Intersect(visibleArea, repaint);
            if (!visibleRepaint.IsEmpty)
                e.Graphics.DrawImage(screenshot, visibleRepaint, visibleRepaint, GraphicsUnit.Pixel);
            using (var border = new Pen(AccentColor, 2) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dot })
                e.Graphics.DrawRectangle(border, visibleArea);
            string dimensions = String.Format("{0} × {1} px", visibleArea.Width, visibleArea.Height);
            Size label = TextRenderer.MeasureText(dimensions, Font);
            Rectangle badge = new Rectangle(
                Math.Max(0, Math.Min(visibleArea.Left, ClientSize.Width - label.Width - 8)),
                Math.Max(0, visibleArea.Top - label.Height - 8), label.Width + 8, label.Height + 4);
            using (var background = new SolidBrush(ToolbarColor))
                e.Graphics.FillRectangle(background, badge);
            TextRenderer.DrawText(e.Graphics, dimensions, Font, badge, Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            if (!selecting && CanAdjustSelection)
            {
                using (var handle = new SolidBrush(AccentColor))
                    foreach (Point point in ResizeHandles(Selection))
                        e.Graphics.FillRectangle(handle, point.X - 3, point.Y - 3, 7, 7);
            }
        }
        if (!selecting && dragging && !moving && resizeX == 0 && resizeY == 0)
        {
            if (movingText == null) DrawAnnotation(e.Graphics);
        }
        if (!selecting)
        {
            DrawTextNotes(e.Graphics);
            DrawTextEditor(e.Graphics);
        }
        if (selecting && !dragging)
        {
            Point center = PointToClient(Screen.FromPoint(Cursor.Position).Bounds.Location);
            var hint = new Rectangle(center.X + 24, center.Y + 24, 425, 40);
            e.Graphics.FillRectangle(Brushes.Navy, hint);
            TextRenderer.DrawText(e.Graphics, AppLanguage.Get("Arraste para selecionar · Esc para cancelar"), Font, hint,
                Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
        DrawToolHint(e.Graphics);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;
        FinishTextEditor(true);
        if (!selecting && activeTool != Tool.Eraser && e.Clicks == 2 && Selection.Contains(e.Location))
        {
            TextNote note = TextAt(e.Location);
            if (note != null)
            {
                OpenTextEditor(note.Location, note);
                return;
            }
        }
        if (!selecting)
        {
            FindResizeHandle(e.Location, out resizeX, out resizeY);
            if (resizeX == 0 && resizeY == 0)
            {
                if (!Selection.Contains(e.Location)) return;
                bool moveWithAlt = (ModifierKeys & Keys.Alt) != 0;
                if (moveWithAlt && !CanAdjustSelection) return;
                if (activeTool != Tool.Eraser && !moveWithAlt)
                    movingText = TextAt(e.Location);
                if (movingText != null)
                {
                    originalTextPosition = movingText.Location;
                    textDragStarted = false;
                    Cursor = Cursors.IBeam;
                }
                else
                {
                    if (activeTool == Tool.None && !CanAdjustSelection) return;
                    moving = activeTool == Tool.None || moveWithAlt;
                }
            }
            resizeOrigin = Selection;
        }
        start = e.Location;
        dragEnd = start;
        straightHighlight = activeTool == Tool.Highlight && (ModifierKeys & Keys.Shift) != 0;
        stroke.Clear();
        if (!selecting && !moving && IsFreehandTool) stroke.Add(start);
        dragArea = Rectangle.Empty;
        dragging = true;
        HideToolHint();
        Capture = true;
        if (moving || resizeX != 0 || resizeY != 0)
        {
            if (moving) Cursor = Cursors.SizeAll;
            toolbar.Hide();
            sideTools.Hide();
        }
        Invalidate();
    }

    protected override void OnMouseCaptureChanged(EventArgs e)
    {
        base.OnMouseCaptureChanged(e);
        if (Capture || !dragging || Disposing || IsDisposed) return;
        dragging = false;
        FinishTextMove();
        if (moving || resizeX != 0 || resizeY != 0)
        {
            RecordSelectionChange();
            moving = false;
            resizeX = resizeY = 0;
            ShowToolbar();
        }
        Invalidate();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (dragging)
        {
            if (movingText != null) TrackTextDrag(e.Location);
            else if (moving) MoveSelection(e.Location);
            else if (resizeX != 0 || resizeY != 0) ResizeSelection(e.Location);
            else UpdateDrag(e.Location);
        }
        else if (!selecting)
        {
            int x, y;
            FindResizeHandle(e.Location, out x, out y);
            if (x != 0 && y != 0) Cursor = x == y ? Cursors.SizeNWSE : Cursors.SizeNESW;
            else if (x != 0) Cursor = Cursors.SizeWE;
            else if (y != 0) Cursor = Cursors.SizeNS;
            else if (Selection.Contains(e.Location))
            {
                if ((ModifierKeys & Keys.Alt) != 0) Cursor = CanAdjustSelection ? Cursors.SizeAll : Cursors.Default;
                else if (activeTool != Tool.Eraser &&
                    (textEditor != null || TextAt(e.Location) != null || activeTool == Tool.Text))
                    Cursor = Cursors.IBeam;
                else Cursor = DrawingCursor;
            }
            else Cursor = Cursors.Default;
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        UpdateHighlightShift(e.Shift);
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        base.OnKeyUp(e);
        UpdateHighlightShift(e.Shift);
    }

    private void UpdateHighlightShift(bool held)
    {
        if (!dragging || activeTool != Tool.Highlight || straightHighlight == held) return;
        straightHighlight = held;
        Invalidate(Selection);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (!dragging || e.Button != MouseButtons.Left) return;
        if (movingText != null)
        {
            if (textDragStarted) MoveText(e.Location);
            FinishTextMove();
            dragging = Capture = false;
            Cursor = Cursors.IBeam;
            return;
        }
        if (moving || resizeX != 0 || resizeY != 0)
        {
            if (moving)
            {
                MoveSelection(e.Location);
            }
            else ResizeSelection(e.Location);
            RecordSelectionChange();
            moving = false;
            resizeX = resizeY = 0;
            dragging = Capture = false;
            ShowToolbar();
            Invalidate();
            return;
        }
        UpdateDrag(e.Location);
        dragging = Capture = false;
        if (selecting)
        {
            if (dragArea.Width == 0 || dragArea.Height == 0) return;
            Selection = dragArea;
            selecting = false;
            Cursor = Cursors.Default;
            ShowToolbar();
        }
        else
        {
            if (activeTool == Tool.Text) OpenTextEditor(start);
            else CommitAnnotation();
        }
        Invalidate();
    }

    private Point[] ResizeHandles(Rectangle area)
    {
        if (resizeHandles != null && handleArea == area) return resizeHandles;
        handleArea = area;
        int middleX = area.Left + area.Width / 2;
        int middleY = area.Top + area.Height / 2;
        resizeHandles = new[]
        {
            new Point(area.Left, area.Top), new Point(middleX, area.Top), new Point(area.Right, area.Top),
            new Point(area.Left, middleY), new Point(area.Right, middleY),
            new Point(area.Left, area.Bottom), new Point(middleX, area.Bottom), new Point(area.Right, area.Bottom)
        };
        return resizeHandles;
    }

    private void FindResizeHandle(Point position, out int x, out int y)
    {
        x = y = 0;
        if (!CanAdjustSelection) return;
        Point[] handles = ResizeHandles(Selection);
        int closest = 65;
        for (int i = 0; i < handles.Length; i++)
        {
            int dx = handles[i].X - position.X;
            int dy = handles[i].Y - position.Y;
            int distance = dx * dx + dy * dy;
            if (distance >= closest) continue;
            closest = distance;
            x = HandleDirectionsX[i];
            y = HandleDirectionsY[i];
        }
    }

    private void ResizeSelection(Point position)
    {
        if (!CanAdjustSelection) return;
        int dx = position.X - start.X;
        int dy = position.Y - start.Y;
        int left = resizeOrigin.Left;
        int right = resizeOrigin.Right;
        int top = resizeOrigin.Top;
        int bottom = resizeOrigin.Bottom;
        if (resizeX < 0) left = Math.Max(0, Math.Min(right - 1, left + dx));
        if (resizeX > 0) right = Math.Min(screenshot.Width, Math.Max(left + 1, right + dx));
        if (resizeY < 0) top = Math.Max(0, Math.Min(bottom - 1, top + dy));
        if (resizeY > 0) bottom = Math.Min(screenshot.Height, Math.Max(top + 1, bottom + dy));
        Selection = Rectangle.FromLTRB(left, top, right, bottom);
        Invalidate();
    }

    private void MoveSelection(Point position)
    {
        if (!CanAdjustSelection) return;
        int left = resizeOrigin.Left + position.X - start.X;
        int top = resizeOrigin.Top + position.Y - start.Y;
        left = Math.Max(0, Math.Min(screenshot.Width - resizeOrigin.Width, left));
        top = Math.Max(0, Math.Min(screenshot.Height - resizeOrigin.Height, top));
        Selection = new Rectangle(new Point(left, top), resizeOrigin.Size);
        Invalidate();
    }

    private void RecordSelectionChange()
    {
        if (resizeOrigin == Selection || (undoHistory.Count == 0 && redoHistory.Count == 0)) return;
        // Restore the previous selection before undo can bring erased annotations back.
        RecordAnnotation(new AnnotationUndo { SelectionBefore = resizeOrigin, SelectionAfter = Selection });
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (textEditor != null)
        {
            if (keyData == Keys.Enter || keyData == Keys.Escape)
            {
                FinishTextEditor(keyData == Keys.Enter);
                return true;
            }
            if (keyData == (Keys.Control | Keys.Z) || keyData == (Keys.Control | Keys.Y) || keyData == (Keys.Control | Keys.C))
                return base.ProcessCmdKey(ref msg, keyData);
        }
        if (keyData == (Keys.Control | Keys.C) && !selecting && !dragging)
        {
            CopySelection();
            return true;
        }
        if (keyData == (Keys.Control | Keys.S) && !selecting && !dragging)
        {
            SaveSelection();
            return true;
        }
        if (keyData == (Keys.Control | Keys.F) && !selecting && !dragging)
        {
            PinSelection();
            return true;
        }
        if (keyData == (Keys.Control | Keys.Z) || keyData == (Keys.Control | Keys.Y))
        {
            ApplyAnnotationHistory(keyData == (Keys.Control | Keys.Y));
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    protected override bool ProcessDialogKey(Keys keyData)
    {
        if (keyData != Keys.Escape) return base.ProcessDialogKey(keyData);
        if (textEditor != null) FinishTextEditor(false);
        else DialogResult = DialogResult.Cancel;
        return true;
    }

    private void UpdateSelection(Point end)
    {
        Rectangle area = Rectangle.FromLTRB(
            Math.Min(start.X, end.X), Math.Min(start.Y, end.Y),
            Math.Max(start.X, end.X), Math.Max(start.Y, end.Y));
        Rectangle limit = selecting ? new Rectangle(Point.Empty, screenshot.Size) : Selection;
        dragArea = Rectangle.Intersect(area, limit);
        if (selecting) Invalidate();
        else Invalidate(Selection);
    }
}
