using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

internal sealed partial class PrintWindow
{
    private CancellationTokenSource recordingStop;

    private async Task RecordScreenAsync(Rectangle area, RecordingAudioMode audioMode, RecordingOverlay overlay)
    {
        string temporary = Path.Combine(Path.GetTempPath(), "Shoot-" + Guid.NewGuid().ToString("N") + ".mp4");
        string stopText = AppLanguage.Get("Parar gravação");
        bool completed = false;
        try
        {
            using (var stop = new CancellationTokenSource())
            using (var control = new RecordingControl())
            using (var timer = new System.Windows.Forms.Timer { Interval = 100 })
            using (var menu = new ToolStripMenuItem(stopText))
            {
                recordingStop = stop;
                menu.Click += delegate { stop.Cancel(); };
                trayMenu.Items.Add(menu);
                trayIcon.Text = "Shoot · " + stopText;
                try
                {
                    RecordingClock counter = ConfigureRecordingControl(control, stopText, () => stop.Cancel());
                    Rectangle position = FindRecordingControlPosition(area, control.Size);
                    control.Location = position.Location;
                    if (position.IntersectsWith(area)) ExcludeRecordingControl(control);
                    control.Show();
                    var watch = new Stopwatch();
                    timer.Tick += delegate
                    {
                        TimeSpan elapsed = watch.Elapsed;
                        counter.UpdateDisplay(elapsed, watch.IsRunning && !stop.IsCancellationRequested);
                    };
                    timer.Start();
                    if (DwmFlush() != 0) await Task.Delay(32);
                    int fps = videoFrameRate.SelectedIndex * 30;
                    int quality = videoQuality.SelectedIndex;
                    int audioKbps = 128 + recordingAudioQuality.SelectedIndex * 32;
                    await Task.Run(() => ScreenRecorder.Record(temporary, area, stop.Token, watch, audioMode, fps, quality, audioKbps));
                    if (!stop.IsCancellationRequested)
                    {
                        counter.UpdateDisplay(ScreenRecorder.MaximumDuration, false);
                        control.Refresh();
                    }
                    completed = true;
                }
                finally
                {
                    timer.Stop();
                    control.Hide();
                    if (overlay != null) overlay.Hide();
                    recordingStop = null;
                    trayMenu.Items.Remove(menu);
                    trayIcon.Text = "Shoot";
                }
            }

            string name = "Shoot-" + DateTime.Now.ToString("yyyy-MM-dd-HHmmss");
            using (var saveOwner = CreateRecordingSaveOwner(area))
            {
                saveOwner.Show();
                while (true)
                {
                    string destination = NativeFileDialog.SaveVideo(saveOwner, name);
                    if (destination != null)
                    {
                        File.Copy(temporary, destination, true);
                        break;
                    }
                    if (ConfirmDiscardRecording(saveOwner))
                        break;
                }
            }
            completed = false;
        }
        catch (Exception error)
        {
            string details = AppLanguage.Get("Falha na gravação. ") + error.Message;
            if (completed) details += Environment.NewLine + temporary;
            MessageBox.Show(this, details, "Shoot", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            if (!completed)
            {
                try { File.Delete(temporary); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }
    }

    private static bool ConfirmDiscardRecording(Form owner)
    {
        using (var dialog = new Form
        {
            Text = "Shoot", Icon = AppIcon, StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog, TopMost = true, ShowInTaskbar = false,
            MinimizeBox = false, MaximizeBox = false, AutoScaleMode = AutoScaleMode.Dpi,
            BackColor = ShootTheme.WindowBackground, ForeColor = ShootTheme.TextColor,
            ClientSize = new Size(368, 115)
        })
        {
            int dark = 1;
            if (DwmSetWindowAttribute(dialog.Handle, 20, ref dark, sizeof(int)) != 0)
                DwmSetWindowAttribute(dialog.Handle, 19, ref dark, sizeof(int));
            dialog.Controls.Add(new Label
            {
                Text = AppLanguage.Get("Descartar a gravação?"),
                Bounds = new Rectangle(20, 16, 328, 34), TextAlign = ContentAlignment.MiddleLeft
            });
            var discard = new Button
            {
                Text = AppLanguage.Get("Descartar"), DialogResult = DialogResult.Yes,
                Bounds = new Rectangle(100, 65, 110, 32), FlatStyle = FlatStyle.Flat,
                BackColor = ShootTheme.ControlBackground, ForeColor = ShootTheme.TextColor
            };
            var save = new Button
            {
                Text = AppLanguage.Get("Voltar a salvar"), DialogResult = DialogResult.Cancel,
                Bounds = new Rectangle(218, 65, 130, 32), FlatStyle = FlatStyle.Flat,
                BackColor = ShootTheme.Accent, ForeColor = ShootTheme.WindowBackground
            };
            discard.FlatAppearance.BorderSize = save.FlatAppearance.BorderSize = 0;
            dialog.Controls.Add(discard);
            dialog.Controls.Add(save);
            dialog.AcceptButton = save;
            dialog.CancelButton = save;
            dialog.ActiveControl = save;
            return dialog.ShowDialog(owner) == DialogResult.Yes;
        }
    }

    private static Form CreateRecordingSaveOwner(Rectangle area)
    {
        Rectangle screen = Screen.FromRectangle(area).WorkingArea;
        return new Form
        {
            StartPosition = FormStartPosition.Manual, FormBorderStyle = FormBorderStyle.None,
            ShowInTaskbar = false, TopMost = true, Opacity = 0,
            Bounds = new Rectangle(screen.Left + screen.Width / 2, screen.Top + screen.Height / 2, 1, 1)
        };
    }

}
