using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

internal sealed partial class PrintWindow : Form
{
    private static readonly Icon AppIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? SystemIcons.Application;
    private static readonly Size SettingsClientSize = new Size(540, 200);

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

    [DllImport("dwmapi.dll")]
    private static extern int DwmFlush();

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr handle, int id, uint modifiers, uint key);

    [DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(IntPtr handle, int id);

    private const int CaptureHotKey = 1;
    private bool hotKeyRegistered;
    private bool capturing;
    private bool settingsRequested;
    private bool exitRequested;
    private SettingsShadow windowShadow;
    private bool nativeShadowDisabled;
    private readonly NotifyIcon trayIcon;
    private readonly ContextMenuStrip trayMenu;
    private readonly TableLayoutPanel settingsLayout;
    private readonly Panel titleBar;
    private readonly Panel settingsPages;
    private Panel activeSettingsPage;
    private readonly CheckBox rememberArea;
    private readonly CheckBox mainCapture;
    private readonly CheckBox startWithWindows;
    private readonly ChoiceSelector exportFormat;
    private readonly ChoiceSelector videoFrameRate, videoQuality, recordingAudioSource, recordingAudioQuality;
    private readonly ChoiceSelector languageSelector;
    private readonly Dictionary<Control, string> settingsTranslations = new Dictionary<Control, string>();
    private readonly TrackBar exportQuality;
    private Rectangle lastSelection;
    private static readonly string SettingsPath = ShootData.GetPath("configuracoes.txt");
    private bool updatingStartupOption;
    [DllImport("user32.dll")]
    private static extern bool ReleaseCapture();

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr window, int message, IntPtr parameter, IntPtr data);

    private Panel BuildTitleBar()
    {
        var bar = new Panel { Dock = DockStyle.Fill, Height = 32, Margin = Padding.Empty,
            BackColor = Color.FromArgb(32, 32, 32) };
        Bitmap titleImage = AppIcon.ToBitmap();
        var appIcon = new PictureBox { Image = titleImage, SizeMode = PictureBoxSizeMode.Zoom,
            Bounds = new Rectangle(9, 8, 16, 16) };
        appIcon.Disposed += delegate { titleImage.Dispose(); };
        var name = new Label { Text = "Shoot", AutoSize = true, Location = new Point(31, 7) };
        MouseEventHandler drag = delegate(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            if (e.Clicks == 2) ToggleMaximized();
            else
            {
                ReleaseCapture();
                SendMessage(Handle, 0x00A1, new IntPtr(2), IntPtr.Zero);
            }
        };
        bar.MouseDown += drag;
        name.MouseDown += drag;
        appIcon.MouseDown += drag;
        bar.Controls.Add(name);
        bar.Controls.Add(appIcon);
        bar.Controls.Add(TitleButton("−", "Minimizar", delegate { WindowState = FormWindowState.Minimized; }));
        bar.Controls.Add(TitleButton("□", "Maximizar", ToggleMaximized));
        bar.Controls.Add(TitleButton("×", "Fechar", Close));
        return bar;
    }

    private static Button TitleButton(string glyph, string name, Action click)
    {
        var button = new Button { Text = glyph, AccessibleName = AppLanguage.Get(name), Tag = name, Width = 44, Dock = DockStyle.Right,
            FlatStyle = FlatStyle.Flat, ForeColor = ShootTheme.TextColor, BackColor = Color.FromArgb(32, 32, 32),
            Font = new Font("Segoe UI", 13), TabStop = false };
        button.FlatAppearance.BorderSize = 0;
        button.FlatAppearance.MouseOverBackColor = ShootTheme.ControlBackground;
        button.Click += delegate { click(); };
        return button;
    }

    private void ToggleMaximized()
    {
        if (WindowState == FormWindowState.Maximized)
        {
            WindowState = FormWindowState.Normal;
            FitSettingsHeight();
        }
        else
        {
            MaximizedBounds = Screen.FromControl(this).WorkingArea;
            WindowState = FormWindowState.Maximized;
        }
    }

    private void OpenSettings()
    {
        if (capturing)
        {
            settingsRequested = true;
            return;
        }
        Show();
        if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
        Activate();
        FitSettingsHeight();
    }

    public void StartInTray()
    {
        ConfigurePrintScreen();
    }

    public void PrepareWindowHandle()
    {
        if (!IsHandleCreated) CreateHandle();
    }

    public void RequestSettings()
    {
        try { BeginInvoke((MethodInvoker)OpenSettings); }
        catch (InvalidOperationException) { }
    }

    private void LoadStartupOption()
    {
        try
        {
            string startupCommand = StartupRegistration.ReadCommand();
            startWithWindows.Checked = startupCommand != null;
            if (StartupRegistration.NeedsRepair(startupCommand, Application.ExecutablePath))
                StartupRegistration.SetEnabled(true, Application.ExecutablePath);
        }
        catch (UnauthorizedAccessException) { startWithWindows.Enabled = false; }
        catch (System.Security.SecurityException) { startWithWindows.Enabled = false; }
        catch (IOException) { startWithWindows.Enabled = false; }
    }

    private void UpdateStartupOption()
    {
        if (updatingStartupOption) return;
        try
        {
            StartupRegistration.SetEnabled(startWithWindows.Checked, Application.ExecutablePath);
        }
        catch (UnauthorizedAccessException) { RestoreStartupOption(); }
        catch (System.Security.SecurityException) { RestoreStartupOption(); }
        catch (IOException) { RestoreStartupOption(); }
    }

    private void RestoreStartupOption()
    {
        updatingStartupOption = true;
        startWithWindows.Checked = !startWithWindows.Checked;
        updatingStartupOption = false;
        MessageBox.Show(this, AppLanguage.Get("Não foi possível alterar a inicialização com o Windows."), "Shoot");
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        if (!exitRequested && e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            Hide();
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            if (trayIcon != null) trayIcon.Dispose();
            if (trayMenu != null) trayMenu.Dispose();
            if (windowShadow != null) windowShadow.Dispose();
        }
        base.Dispose(disposing);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        int enabled = 1;
        if (DwmSetWindowAttribute(Handle, 20, ref enabled, sizeof(int)) != 0)
            DwmSetWindowAttribute(Handle, 19, ref enabled, sizeof(int));
        // Suppress the DWM border while retaining the native title bar.
        const int borderColorAttribute = 34;
        int noBorderColor = unchecked((int)0xFFFFFFFE);
        DwmSetWindowAttribute(Handle, borderColorAttribute, ref noBorderColor, sizeof(int));
        const int nonClientRenderingPolicy = 2;
        int disabled = 1;
        nativeShadowDisabled = DwmSetWindowAttribute(Handle, nonClientRenderingPolicy, ref disabled, sizeof(int)) == 0;
    }

    private void UpdateWindowShadow()
    {
        if (windowShadow == null || windowShadow.IsDisposed) return;
        if (!nativeShadowDisabled || !Visible || !IsHandleCreated || WindowState != FormWindowState.Normal || Opacity == 0)
        {
            windowShadow.Hide();
            return;
        }
        windowShadow.Follow(Handle, Bounds);
    }

    private void UpdateWindowCorners()
    {
        if (WindowState != FormWindowState.Normal)
        {
            if (Region != null) Region = null;
            return;
        }
        if (Width < ShootTheme.CornerDiameter || Height < ShootTheme.CornerDiameter) return;
        using (var path = ShootTheme.RoundedPath(new Rectangle(Point.Empty, Size), ShootTheme.CornerDiameter))
            Region = new Region(path);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        ConfigurePrintScreen();
        FitSettingsHeight();
    }

    private void ConfigurePrintScreen()
    {
        if (!mainCapture.Checked)
        {
            if (hotKeyRegistered) UnregisterHotKey(Handle, CaptureHotKey);
            hotKeyRegistered = false;
            return;
        }
        if (!hotKeyRegistered)
            hotKeyRegistered = RegisterHotKey(Handle, CaptureHotKey, 0x4000, (uint)Keys.PrintScreen);
    }

    protected override void WndProc(ref Message message)
    {
        if (message.Msg == 0x0312 && message.WParam.ToInt32() == CaptureHotKey)
        {
            BeginCapture(true);
            return;
        }
        base.WndProc(ref message);
    }

    protected override void OnHandleDestroyed(EventArgs e)
    {
        if (hotKeyRegistered)
        {
            UnregisterHotKey(Handle, CaptureHotKey);
            hotKeyRegistered = false;
        }
        base.OnHandleDestroyed(e);
    }

    private async void BeginCapture(bool selectArea)
    {
        if (capturing) return;
        capturing = true;
        bool restoreSettings = Visible && WindowState != FormWindowState.Minimized;
        bool completed = false;
        Bitmap toPin = null;
        Rectangle recordingArea = Rectangle.Empty;
        RecordingOverlay recordingOverlay = null;
        RecordingAudioMode recordingAudio = RecordingAudioMode.None;
        try
        {
            bool menuVisible = trayMenu.Visible;
            bool needsDesktopRefresh = restoreSettings || menuVisible;
            if (menuVisible) trayMenu.Close();
            if (Visible) Hide();

            // Release the hotkey/menu message without a fixed delay in the tray.
            await System.Threading.Tasks.Task.Yield();
            if (IsDisposed || exitRequested) return;
            if (needsDesktopRefresh && DwmFlush() != 0)
                await System.Threading.Tasks.Task.Delay(32);
            if (IsDisposed || exitRequested) return;
            Rectangle bounds = SystemInformation.VirtualScreen;
            using (var screenshot = new Bitmap(bounds.Width, bounds.Height, PixelFormat.Format32bppArgb))
            {
                using (Graphics graphics = Graphics.FromImage(screenshot))
                    graphics.CopyFromScreen(bounds.Location, Point.Empty, bounds.Size);

                Rectangle initial = selectArea
                    ? (rememberArea.Checked ? lastSelection : Rectangle.Empty)
                    : bounds;
                using (var selector = new AreaSelector(screenshot, bounds, initial)
                { DefaultRecordingAudio = (RecordingAudioMode)recordingAudioSource.SelectedIndex })
                {
                    selector.PrepareRecording = selection =>
                    {
                        if (selection.IsEmpty)
                        {
                            if (recordingOverlay != null) recordingOverlay.Dispose();
                            recordingOverlay = null;
                            return;
                        }
                        RecordingOverlay.DisableTransitions(selector);
                        selection.Offset(bounds.Location);
                        if (selection.Contains(bounds)) return;
                        recordingOverlay = new RecordingOverlay(bounds, selection);
                        recordingOverlay.ShowBehind(selector);
                    };
                    if (selector.ShowDialog() != DialogResult.OK) return;
                    completed = true;
                    Rectangle area = selector.Selection;
                    if (selectArea)
                    {
                        lastSelection = area;
                        lastSelection.Offset(bounds.Location);
                        if (rememberArea.Checked) SavePreferences();
                    }
                    if (selector.PinRequested)
                        toPin = selector.SnapshotSelection();
                    if (selector.RecordingRequested)
                    {
                        recordingArea = area;
                        recordingArea.Offset(bounds.Location);
                        recordingAudio = selector.RecordingAudio;
                    }
                }
            }
            if (!recordingArea.IsEmpty) await RecordScreenAsync(recordingArea, recordingAudio, recordingOverlay);
            if (toPin != null)
            {
                Bitmap image = toPin;
                toPin = null;
                PinCapture(image);
            }
        }
        catch (Exception error)
        {
            MessageBox.Show(AppLanguage.Get("Falha na captura. ") + error.Message, "Shoot");
        }
        finally
        {
            if (recordingOverlay != null) recordingOverlay.Dispose();
            if (toPin != null) toPin.Dispose();
            capturing = false;
            if (!IsDisposed && !exitRequested && (settingsRequested || (!completed && restoreSettings)))
            {
                settingsRequested = false;
                OpenSettings();
            }
        }
    }

    private void PinCapture(Bitmap image)
    {
        PinnedPrint pinned = null;
        try
        {
            Rectangle available = Screen.FromPoint(Cursor.Position).WorkingArea;
            float scale = Math.Min(1, Math.Min(available.Width * 0.65f / image.Width,
                available.Height * 0.65f / image.Height));
            pinned = new PinnedPrint(image, available, scale);
            pinned.Show();
        }
        catch
        {
            if (pinned == null) image.Dispose();
            else pinned.Dispose();
            throw;
        }
    }
}
