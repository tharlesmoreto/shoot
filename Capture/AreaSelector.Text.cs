using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

internal sealed partial class AreaSelector
{
    private TextNote TextAt(Point location)
    {
        for (int i = textNotes.Count - 1; i >= 0; i--)
        {
            TextNote note = textNotes[i];
            if (note.HasInk && new Rectangle(note.Location, note.Size).Contains(location)) return note;
        }
        return null;
    }

    private void OpenTextEditor(Point location, TextNote note = null)
    {
        textOrigin = location;
        editingNote = note;
        textEditor = new TextBox
        {
            // Keep native keyboard editing while painting the visible text directly on the capture.
            Bounds = new Rectangle(-20, -20, 1, 1), AutoSize = false,
            AccessibleName = AppLanguage.Get("Texto da marcação"), Font = annotationFont, BorderStyle = BorderStyle.None
        };
        if (note != null)
        {
            textEditor.Text = note.Value;
            textEditor.SelectionStart = note.Value.Length;
        }
        textEditor.TextChanged += delegate { RestartCaretBlink(); };
        textEditor.KeyUp += delegate { RestartCaretBlink(); };
        textEditor.LostFocus += delegate { FinishTextEditor(true); };
        Controls.Add(textEditor);
        textEditor.Focus();
        Cursor = Cursors.IBeam;
        RestartCaretBlink();
    }

    [DllImport("user32.dll")]
    private static extern uint GetCaretBlinkTime();

    private void RestartCaretBlink()
    {
        caretTimer.Stop();
        caretVisible = true;
        uint interval = GetCaretBlinkTime();
        if (interval > 0 && interval < Int32.MaxValue)
        {
            caretTimer.Interval = (int)interval;
            caretTimer.Start();
        }
        Invalidate(Selection);
    }

    private void DrawTextEditor(Graphics graphics)
    {
        if (textEditor == null) return;
        var state = graphics.Save();
        graphics.SetClip(Selection, System.Drawing.Drawing2D.CombineMode.Intersect);
        string value = textEditor.Text;
        Color editColor = editingNote == null ? markColor : editingNote.Color;
        using (var brush = new SolidBrush(editColor))
        using (var format = (StringFormat)StringFormat.GenericDefault.Clone())
        using (var caret = new Pen(editColor))
        {
            format.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces;
            int selectionStart = textEditor.SelectionStart;
            float left = textOrigin.X + (selectionStart == 0 ? 2 :
                graphics.MeasureString(value.Substring(0, selectionStart), annotationFont, PointF.Empty, format).Width);
            float top = textOrigin.Y + 2;
            float height = annotationFont.GetHeight(graphics);
            if (textEditor.SelectionLength > 0)
            {
                int end = selectionStart + textEditor.SelectionLength;
                float right = textOrigin.X +
                    graphics.MeasureString(value.Substring(0, end), annotationFont, PointF.Empty, format).Width;
                using (var selection = new SolidBrush(Color.FromArgb(105, AccentColor)))
                    graphics.FillRectangle(selection, left, top, Math.Max(1, right - left), height);
            }
            graphics.DrawString(value, annotationFont, brush, textOrigin, format);
            if (caretVisible && textEditor.SelectionLength == 0)
                graphics.DrawLine(caret, left, top, left, top + height);
        }
        graphics.Restore(state);
    }

    private void FinishTextEditor(bool saveText)
    {
        if (textEditor == null) return;
        TextBox editor = textEditor;
        TextNote existingNote = editingNote;
        textEditor = null;
        editingNote = null;
        caretTimer.Stop();
        string value = editor.Text;
        Controls.Remove(editor);
        editor.Dispose();
        if (saveText && !String.IsNullOrWhiteSpace(value))
        {
            using (Graphics graphics = Graphics.FromImage(screenshot))
            {
                Size size = Size.Ceiling(graphics.MeasureString(value, annotationFont));
                if (existingNote == null)
                {
                    var note = new TextNote { Location = textOrigin, Color = markColor, Value = value, Size = size };
                    textNotes.Add(note);
                    AddTextUndo(delegate { textNotes.Remove(note); }, delegate { textNotes.Add(note); });
                }
                else if (existingNote.Value != value)
                {
                    string previousValue = existingNote.Value;
                    Size previousSize = existingNote.Size;
                    SetNoteText(existingNote, value, size);
                    AddTextUndo(
                        delegate { SetNoteText(existingNote, previousValue, previousSize); },
                        delegate { SetNoteText(existingNote, value, size); });
                }
            }
        }
        Invalidate();
    }

    private static void SetNoteText(TextNote note, string value, Size size)
    {
        note.Value = value;
        note.Size = size;
        note.InkDirty = true;
    }

    private void AddTextUndo(Action undo, Action redo)
    {
        RecordAnnotation(new AnnotationUndo { RestoreText = undo, ReapplyText = redo });
    }

    private void MoveText(Point position)
    {
        movingText.Location = new Point(
            FitPosition(originalTextPosition.X + position.X - start.X, movingText.Size.Width, Selection.Left, Selection.Right),
            FitPosition(originalTextPosition.Y + position.Y - start.Y, movingText.Size.Height, Selection.Top, Selection.Bottom));
        Invalidate(Selection);
    }

    private void TrackTextDrag(Point position)
    {
        if (!textDragStarted)
        {
            Size threshold = SystemInformation.DragSize;
            var clickArea = new Rectangle(start.X - threshold.Width / 2, start.Y - threshold.Height / 2,
                threshold.Width, threshold.Height);
            if (clickArea.Contains(position)) return;
            textDragStarted = true;
            Cursor = Cursors.SizeAll;
        }
        MoveText(position);
    }

    private void FinishTextMove()
    {
        if (movingText == null) return;
        TextNote note = movingText;
        Point previous = originalTextPosition;
        movingText = null;
        textDragStarted = false;
        Cursor = Cursors.IBeam;
        Point current = note.Location;
        if (current != previous)
            AddTextUndo(delegate { note.Location = previous; }, delegate { note.Location = current; });
    }

    private void DrawTextNotes(Graphics graphics)
    {
        var state = graphics.Save();
        graphics.SetClip(Selection, System.Drawing.Drawing2D.CombineMode.Intersect);
        using (var previewErase = dragging && !moving && resizeX == 0 && resizeY == 0 &&
            activeTool == Tool.Eraser && stroke.Count > 0 ? CreateEraserPath() : null)
        {
            foreach (TextNote note in textNotes)
            {
                if (note == editingNote) continue;
                var noteState = graphics.Save();
                if (previewErase != null)
                    graphics.SetClip(previewErase, System.Drawing.Drawing2D.CombineMode.Exclude);
                foreach (Region erased in note.Erased)
                {
                    using (Region positioned = erased.Clone())
                    {
                        positioned.Translate(note.Location.X, note.Location.Y);
                        graphics.SetClip(positioned, System.Drawing.Drawing2D.CombineMode.Exclude);
                    }
                }
                using (var brush = new SolidBrush(note.Color))
                    graphics.DrawString(note.Value, annotationFont, brush, note.Location);
                graphics.Restore(noteState);
            }
        }
        graphics.Restore(state);
    }
}
