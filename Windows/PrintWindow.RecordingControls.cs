using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

internal sealed partial class PrintWindow
{
    [DllImport("user32.dll")]
    private static extern bool SetWindowDisplayAffinity(IntPtr window, uint affinity);

    [DllImport("user32.dll")]
    private static extern bool GetWindowDisplayAffinity(IntPtr window, out uint affinity);

    private sealed class RecordingControl : Form
    {
        protected override bool ShowWithoutActivation { get { return true; } }
    }

    private static string RecordingTimeRemaining(TimeSpan elapsed)
    {
        double seconds = Math.Ceiling((ScreenRecorder.MaximumDuration - elapsed).TotalSeconds);
        return TimeSpan.FromSeconds(Math.Max(0, seconds)).ToString(@"mm\:ss");
    }

    private static void ExcludeRecordingControl(Form control)
    {
        const uint excludeFromCapture = 0x11;
        uint currentAffinity;
        if (SetWindowDisplayAffinity(control.Handle, excludeFromCapture) &&
            GetWindowDisplayAffinity(control.Handle, out currentAffinity) && currentAffinity == excludeFromCapture)
            return;

        // GDI captures without CAPTUREBLT omit layered windows.
        SetWindowDisplayAffinity(control.Handle, 0);
        control.Opacity = 0.99;
    }

    private sealed class RecordingClock : Label
    {
        private bool markerVisible;

        internal void UpdateDisplay(TimeSpan elapsed, bool recording)
        {
            Text = RecordingTimeRemaining(elapsed);
            bool visible = recording && elapsed < ScreenRecorder.MaximumDuration &&
                (elapsed.Ticks / (TimeSpan.TicksPerSecond / 2)) % 2 == 0;
            if (markerVisible == visible) return;
            markerVisible = visible;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (!markerVisible) return;
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using (var red = new SolidBrush(Color.FromArgb(240, 92, 102)))
                e.Graphics.FillEllipse(red, 9, (Height - 9) / 2, 9, 9);
        }
    }

    private static RecordingClock ConfigureRecordingControl(Form control, string stopText, Action stop)
    {
        control.Text = "Shoot";
        control.StartPosition = FormStartPosition.Manual;
        control.FormBorderStyle = FormBorderStyle.None;
        control.BackColor = ShootTheme.WindowBackground;
        control.ForeColor = ShootTheme.Accent;
        control.ShowInTaskbar = false;
        control.TopMost = true;
        control.ClientSize = new Size(232, 44);
        var counter = new RecordingClock
        {
            Text = RecordingTimeRemaining(TimeSpan.Zero), Bounds = new Rectangle(8, 7, 89, 30),
            Padding = new Padding(15, 0, 0, 0),
            TextAlign = ContentAlignment.MiddleCenter
        };
        control.Controls.Add(counter);
        var button = new Button
        {
            Text = stopText, Bounds = new Rectangle(102, 7, 122, 30), FlatStyle = FlatStyle.Flat,
            BackColor = ShootTheme.ControlBackground, ForeColor = ShootTheme.TextColor
        };
        button.FlatAppearance.BorderSize = 0;
        button.Click += delegate { stop(); };
        control.Controls.Add(button);
        return counter;
    }

    private static Rectangle FindRecordingControlPosition(Rectangle area, Size size)
    {
        const int gap = 4;
        Rectangle preferred = Screen.FromRectangle(area).WorkingArea;
        Rectangle attached = FitRecordingControl(area, size, preferred, gap);
        if (!attached.IsEmpty) return attached;
        foreach (Screen screen in Screen.AllScreens)
        {
            Rectangle work = screen.WorkingArea;
            if (work == preferred) continue;
            attached = FitRecordingControl(area, size, work, gap);
            if (!attached.IsEmpty) return attached;
        }
        // A full-screen capture has no space outside the recording bounds.
        return new Rectangle(Math.Max(preferred.Left, preferred.Right - size.Width - gap),
            Math.Max(preferred.Top, preferred.Bottom - size.Height - gap), size.Width, size.Height);
    }

    private static Rectangle FitRecordingControl(Rectangle area, Size size, Rectangle work, int gap)
    {
        if (work.Width < size.Width || work.Height < size.Height) return Rectangle.Empty;
        int x = Math.Max(work.Left, Math.Min(work.Right - size.Width, area.Right - size.Width));
        int y = Math.Max(work.Top, Math.Min(work.Bottom - size.Height, area.Bottom - size.Height));
        var points = new[]
        {
            new Point(x, area.Bottom + gap),
            new Point(area.Right + gap, y),
            new Point(area.Left - gap - size.Width, y),
            new Point(x, area.Top - gap - size.Height)
        };
        foreach (Point point in points)
        {
            var candidate = new Rectangle(point, size);
            if (work.Contains(candidate) && !candidate.IntersectsWith(area)) return candidate;
        }
        return Rectangle.Empty;
    }
}
