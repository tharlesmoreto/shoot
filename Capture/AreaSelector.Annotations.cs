using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

internal sealed partial class AreaSelector
{
    private void CommitAnnotation()
    {
        Rectangle changed = dragArea;
        switch (activeTool)
        {
            case Tool.Pencil:
            case Tool.Highlight:
            case Tool.Eraser:
                if (stroke.Count == 0) return;
                changed = new Rectangle(stroke[0], new Size(1, 1));
                foreach (Point point in StrokePoints())
                    changed = Rectangle.Union(changed, new Rectangle(point, new Size(1, 1)));
                int padding = (StrokeThickness + 1) / 2 + 2;
                changed.Inflate(padding, padding);
                break;
            case Tool.Line:
            case Tool.Arrow:
                if (start == dragEnd) return;
                changed = Rectangle.FromLTRB(Math.Min(start.X, dragEnd.X), Math.Min(start.Y, dragEnd.Y),
                    Math.Max(start.X, dragEnd.X) + 1, Math.Max(start.Y, dragEnd.Y) + 1);
                changed.Inflate(20, 20);
                break;
            case Tool.Outline:
            case Tool.Cover:
                if (changed.Width == 0 || changed.Height == 0) return;
                changed.Inflate(3, 3);
                break;
            default:
                return;
        }

        changed = Rectangle.Intersect(changed, Selection);
        if (changed.Width == 0 || changed.Height == 0) return;
        bool erasing = activeTool == Tool.Eraser;
        var entry = new AnnotationUndo { Area = changed };
        if (erasing) EraseTextAreas(entry);
        if (!erasing || originalScreenshot != null)
        {
            if (originalScreenshot == null) originalScreenshot = (Bitmap)screenshot.Clone();
            entry.Pixels = screenshot.Clone(changed, PixelFormat.Format32bppArgb);
            using (Graphics graphics = Graphics.FromImage(screenshot))
                DrawAnnotation(graphics);
        }
        if (entry.Pixels != null || entry.RestoreText != null) RecordAnnotation(entry);
    }

    private void EraseTextAreas(AnnotationUndo undo)
    {
        var masks = new List<KeyValuePair<TextNote, Region>>();
        using (var brushPath = CreateEraserPath())
        {
            foreach (TextNote note in textNotes)
            {
                Rectangle area = Rectangle.Intersect(undo.Area, new Rectangle(note.Location, note.Size));
                if (area.Width == 0 || area.Height == 0) continue;
                var mask = new Region(brushPath);
                mask.Intersect(area);
                mask.Translate(-note.Location.X, -note.Location.Y);
                note.Erased.Add(mask);
                note.InkDirty = true;
                masks.Add(new KeyValuePair<TextNote, Region>(note, mask));
            }
        }
        if (masks.Count == 0) return;
        undo.RestoreText = delegate
        {
            foreach (var entry in masks)
            {
                entry.Key.Erased.Remove(entry.Value);
                entry.Key.InkDirty = true;
            }
        };
        undo.ReapplyText = delegate
        {
            foreach (var entry in masks)
            {
                entry.Key.Erased.Add(entry.Value);
                entry.Key.InkDirty = true;
            }
        };
        undo.ReleaseUndoneText = delegate
        {
            foreach (var entry in masks) entry.Value.Dispose();
        };
    }

    private void RecordAnnotation(AnnotationUndo entry)
    {
        ClearRedoHistory();
        if (entry.Pixels != null)
            rasterAnnotationBounds = rasterAnnotationBounds.IsEmpty ? entry.Area : Rectangle.Union(rasterAnnotationBounds, entry.Area);
        undoHistory.Push(entry);
        UpdateHistoryButtons();
    }

    private void UpdateHistoryButtons()
    {
        hasAnnotations = originalScreenshot != null && !rasterAnnotationBounds.IsEmpty &&
            HasDifferentPixels(screenshot, originalScreenshot, rasterAnnotationBounds);
        if (!hasAnnotations) rasterAnnotationBounds = Rectangle.Empty;
        foreach (TextNote note in textNotes)
        {
            if (note.InkDirty)
            {
                note.HasInk = HasTextInk(note);
                note.InkDirty = false;
            }
            hasAnnotations |= note.HasInk;
        }
        Color unavailable = Color.FromArgb(130, 141, 155);
        undoButton.ForeColor = undoHistory.Count > 0 ? Color.White : unavailable;
        redoButton.ForeColor = redoHistory.Count > 0 ? Color.White : unavailable;
        undoButton.TabStop = undoHistory.Count > 0;
        redoButton.TabStop = redoHistory.Count > 0;
        UpdateToolButton(Tool.None, toolButtons[Tool.None]);
    }

    private bool HasTextInk(TextNote note)
    {
        if (note.Erased.Count == 0) return true;
        using (var ink = new Bitmap(note.Size.Width, note.Size.Height, PixelFormat.Format32bppArgb))
        {
            using (Graphics graphics = Graphics.FromImage(ink))
            using (var brush = new SolidBrush(note.Color))
            {
                foreach (Region erased in note.Erased)
                    graphics.SetClip(erased, System.Drawing.Drawing2D.CombineMode.Exclude);
                graphics.DrawString(note.Value, annotationFont, brush, Point.Empty);
            }
            return HasDifferentPixels(ink, null, new Rectangle(Point.Empty, ink.Size));
        }
    }

    private static bool HasDifferentPixels(Bitmap image, Bitmap baseline, Rectangle area)
    {
        BitmapData actual = image.LockBits(area, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        BitmapData original = null;
        try
        {
            int[] row = new int[area.Width];
            int[] expected = null;
            if (baseline != null)
            {
                original = baseline.LockBits(area, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                expected = new int[area.Width];
            }
            for (int y = 0; y < area.Height; y++)
            {
                Marshal.Copy(IntPtr.Add(actual.Scan0, y * actual.Stride), row, 0, row.Length);
                if (original != null)
                    Marshal.Copy(IntPtr.Add(original.Scan0, y * original.Stride), expected, 0, expected.Length);
                for (int x = 0; x < row.Length; x++)
                    if (expected == null ? (row[x] & unchecked((int)0xff000000)) != 0 : row[x] != expected[x])
                        return true;
            }
            return false;
        }
        finally
        {
            if (original != null) baseline.UnlockBits(original);
            image.UnlockBits(actual);
        }
    }

    private void ClearRedoHistory()
    {
        while (redoHistory.Count > 0)
        {
            AnnotationUndo entry = redoHistory.Pop();
            if (entry.Pixels != null) entry.Pixels.Dispose();
            if (entry.ReleaseUndoneText != null) entry.ReleaseUndoneText();
        }
    }

    private void ApplyAnnotationHistory(bool redo)
    {
        Stack<AnnotationUndo> source = redo ? redoHistory : undoHistory;
        Stack<AnnotationUndo> destination = redo ? undoHistory : redoHistory;
        if (dragging || source.Count == 0) return;
        AnnotationUndo previous = source.Pop();
        Rectangle? selection = redo ? previous.SelectionAfter : previous.SelectionBefore;
        if (selection.HasValue)
        {
            Selection = selection.Value;
            ShowToolbar();
        }
        Action updateText = redo ? previous.ReapplyText : previous.RestoreText;
        if (updateText != null) updateText();
        if (previous.Pixels != null)
        {
            Bitmap current = screenshot.Clone(previous.Area, PixelFormat.Format32bppArgb);
            Bitmap replacement = previous.Pixels;
            using (replacement)
            using (Graphics graphics = Graphics.FromImage(screenshot))
            {
                graphics.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceCopy;
                graphics.DrawImageUnscaled(replacement, previous.Area.Location);
            }
            previous.Pixels = current;
            rasterAnnotationBounds = rasterAnnotationBounds.IsEmpty ? previous.Area : Rectangle.Union(rasterAnnotationBounds, previous.Area);
        }
        destination.Push(previous);
        UpdateHistoryButtons();
        Invalidate();
    }

    private void UpdateDrag(Point end)
    {
        dragEnd = end;
        UpdateHighlightShift((ModifierKeys & Keys.Shift) != 0);
        if (!selecting && IsFreehandTool &&
            stroke.Count > 0 && stroke[stroke.Count - 1] != end)
            stroke.Add(end);
        UpdateSelection(end);
    }

    private bool IsFreehandTool
    {
        get { return activeTool == Tool.Pencil || activeTool == Tool.Highlight || activeTool == Tool.Eraser; }
    }

    private Point[] StrokePoints()
    {
        if (activeTool == Tool.Highlight && straightHighlight && start != dragEnd)
            return new[] { start, dragEnd };
        return stroke.ToArray();
    }

    private void DrawAnnotation(Graphics graphics)
    {
        var state = graphics.Save();
        try
        {
            graphics.SetClip(Selection, System.Drawing.Drawing2D.CombineMode.Intersect);
            if (activeTool == Tool.Eraser)
            {
                DrawErasedArea(graphics);
                return;
            }
            if (activeTool == Tool.Cover)
            {
                using (var brush = new SolidBrush(markColor))
                    graphics.FillRectangle(brush, dragArea);
                return;
            }

            graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            if (activeTool == Tool.Pencil || activeTool == Tool.Highlight)
            {
                int width = StrokeThickness;
                Color ink = activeTool == Tool.Highlight ? HighlightInk : markColor;
                Point[] points = StrokePoints();
                if (points.Length > 1)
                    using (var pen = new Pen(ink, width))
                    {
                        pen.StartCap = pen.EndCap = System.Drawing.Drawing2D.LineCap.Round;
                        pen.LineJoin = System.Drawing.Drawing2D.LineJoin.Round;
                        graphics.DrawLines(pen, points);
                    }
                else if (points.Length == 1)
                    using (var brush = new SolidBrush(ink))
                        graphics.FillEllipse(brush, start.X - width / 2f, start.Y - width / 2f, width, width);
                return;
            }
            using (var pen = new Pen(markColor, 3))
            {
                switch (activeTool)
                {
                    case Tool.Outline:
                        if (dragArea.Width > 0 && dragArea.Height > 0)
                            graphics.DrawRectangle(pen, dragArea);
                        break;
                    case Tool.Arrow:
                        if (start == dragEnd) break;
                        using (var cap = new System.Drawing.Drawing2D.AdjustableArrowCap(4, 5))
                        {
                            pen.CustomEndCap = cap;
                            graphics.DrawLine(pen, start, dragEnd);
                        }
                        break;
                    case Tool.Line:
                        graphics.DrawLine(pen, start, dragEnd);
                        break;
                }
            }
        }
        finally
        {
            graphics.Restore(state);
        }
    }

    private void DrawErasedArea(Graphics graphics)
    {
        if (originalScreenshot == null || stroke.Count == 0) return;
        using (var path = CreateEraserPath())
            graphics.SetClip(path, System.Drawing.Drawing2D.CombineMode.Intersect);
        graphics.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceCopy;
        graphics.DrawImageUnscaled(originalScreenshot, Point.Empty);
    }

    private System.Drawing.Drawing2D.GraphicsPath CreateEraserPath()
    {
        var path = new System.Drawing.Drawing2D.GraphicsPath();
        if (stroke.Count == 1)
        {
            float radius = eraserThickness / 2f;
            path.AddEllipse(start.X - radius, start.Y - radius, eraserThickness, eraserThickness);
        }
        else
        {
            path.AddLines(stroke.ToArray());
            using (var brush = new Pen(Color.Black, eraserThickness))
            {
                brush.StartCap = brush.EndCap = System.Drawing.Drawing2D.LineCap.Round;
                brush.LineJoin = System.Drawing.Drawing2D.LineJoin.Round;
                path.Widen(brush);
            }
        }
        return path;
    }
}
