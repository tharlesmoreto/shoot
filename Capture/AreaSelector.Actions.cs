using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

internal sealed partial class AreaSelector
{
    private void CopySelection()
    {
        try
        {
            using (Bitmap image = SnapshotSelection())
                Clipboard.SetImage(image);
            DialogResult = DialogResult.OK;
        }
        catch (ExternalException)
        {
            MessageBox.Show(this, AppLanguage.Get("A área de transferência está ocupada. Tente copiar novamente."), "Shoot");
        }
    }

    private void PinSelection()
    {
        PinRequested = true;
        DialogResult = DialogResult.OK;
    }

    private void BeginRecording()
    {
        using (var dialog = new RecordingAudioDialog(DefaultRecordingAudio))
        {
            if (PrepareRecording != null) PrepareRecording(Selection);
            if (dialog.ShowDialog(this) != DialogResult.OK)
            {
                if (PrepareRecording != null) PrepareRecording(Rectangle.Empty);
                return;
            }
            RecordingAudio = dialog.Mode;
            RecordingRequested = true;
            DialogResult = DialogResult.OK;
        }
    }

    private void SaveSelection()
    {
        try
        {
            string path = PrintExport.ChoosePath(this);
            if (path == null) return;
            using (Bitmap image = SnapshotSelection())
                PrintExport.Save(image, path);
            DialogResult = DialogResult.OK;
        }
        catch (Exception error)
        {
            MessageBox.Show(this, error.Message, AppLanguage.Get("Falha ao salvar"));
        }
    }

    internal Bitmap SnapshotSelection()
    {
        FinishTextEditor(true);
        Bitmap image = screenshot.Clone(Selection, PixelFormat.Format32bppArgb);
        try
        {
            using (Graphics graphics = Graphics.FromImage(image))
            {
                graphics.TranslateTransform(-Selection.Left, -Selection.Top);
                DrawTextNotes(graphics);
            }
            return image;
        }
        catch
        {
            image.Dispose();
            throw;
        }
    }
}
