using System;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;

internal sealed class InstallerWindow : Form
{
    private static readonly Color Background = ShootTheme.WindowBackground;
    private static readonly Color Surface = ShootTheme.PanelBackground;
    private static readonly Color Field = ShootTheme.ControlBackground;
    private static readonly Color Foreground = ShootTheme.TextColor;
    private static readonly Color Muted = ShootTheme.MutedText;
    private static readonly Color Accent = ShootTheme.Accent;
    private readonly WizardState wizard;
    private readonly TableLayoutPanel layout;
    private readonly Panel header;
    private readonly Bitmap brandIcon;
    private readonly Panel body;
    private readonly FlowLayoutPanel footer;
    private string destination;
    private string message = "";
    private ProgressBar progressBar;
    private Label progressLabel;
    private TextBox folderInput;
    private LicenseWheelFilter licenseWheel;
    public string Destination { get { return destination; } }
    public bool LaunchRequested { get; private set; }

    public InstallerWindow(WizardState wizard, string destination)
    {
        this.wizard = wizard;
        this.destination = destination;
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        brandIcon = (Icon ?? SystemIcons.Application).ToBitmap();
        BackColor = Background;
        ForeColor = Foreground;
        Font = new Font("Segoe UI", 10);
        AutoScaleMode = AutoScaleMode.Dpi;
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        bool compact = wizard.Step == InstallerStep.Language;
        int wizardHeight = wizard.Step == InstallerStep.License ? 416 : 456;
        ClientSize = compact ? new Size(400, 167) : new Size(654, wizardHeight);
        layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, compact ? 0 : 76));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 53));
        header = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty, BackColor = Surface };
        body = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty, BackColor = Background };
        footer = InstallerAppearance.MakeFooter(DockStyle.Fill);
        header.Paint += delegate(object sender, PaintEventArgs e)
        {
            using (var pen = new Pen(Field)) e.Graphics.DrawLine(pen, 0, header.Height - 1, header.Width, header.Height - 1);
        };
        footer.Paint += delegate(object sender, PaintEventArgs e)
        {
            using (var pen = new Pen(Field)) e.Graphics.DrawLine(pen, 0, 0, footer.Width, 0);
        };
        layout.Controls.Add(header, 0, 0);
        layout.Controls.Add(body, 0, 1);
        layout.Controls.Add(footer, 0, 2);
        Controls.Add(layout);
        Render();
    }

    private string T(string key) { return wizard.Language.Get(key); }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        InstallerAppearance.ApplyDarkCaption(Handle);
    }

    private void Render()
    {
        layout.SuspendLayout();
        try
        {
            AcceptButton = CancelButton = null;
            Clear(header);
            Clear(body);
            Clear(footer);
            Text = T(wizard.Step == InstallerStep.Language ? "chooseLanguage" : "title");
            layout.ResumeLayout(true);
            switch (wizard.Step)
            {
                case InstallerStep.Language: DrawLanguage(); break;
                case InstallerStep.License:
                    DrawHeader("agreement", "licenseHint");
                    DrawLicense();
                    break;
                default:
                    if (wizard.Phase == InstallPhase.Completed) DrawHeader("finished", "finishHint");
                    else if (wizard.Phase == InstallPhase.Working) DrawHeader("installing", "installingHint");
                    else DrawHeader("install", "installHint");
                    DrawInstallation();
                    break;
            }
        }
        finally { layout.ResumeLayout(true); }
    }

    private static void Clear(Control panel)
    {
        while (panel.Controls.Count > 0) panel.Controls[0].Dispose();
    }

    private void DrawLanguage()
    {
        AddBrand(body, new Rectangle(23, 25, 36, 36));
        Label hint = AddLabel(body, T("languageHint"), 76, 29, body.Width - 97, 26, Foreground);
        AddForward("ok", Advance);
        Button cancel = AddCancel();
        var choice = new ChoiceSelector(Array.ConvertAll(InstallerLanguage.Supported, language => language.Name))
        {
            Bounds = new Rectangle(76, 65, body.Width - 97, 35), AccessibleName = T("language")
        };
        choice.SelectedIndex = Array.IndexOf(InstallerLanguage.Supported, wizard.Language);
        choice.SelectedIndexChanged += delegate
        {
            if (choice.SelectedIndex < 0) return;
            wizard.ChooseLanguage(InstallerLanguage.Supported[choice.SelectedIndex]);
            Text = T("chooseLanguage");
            hint.Text = T("languageHint");
            ((Button)AcceptButton).Text = T("ok");
            cancel.Text = T("cancel");
            choice.AccessibleName = T("language");
        };
        body.Controls.Add(choice);
        ActiveControl = choice;
    }

    private void DrawLicense()
    {
        var terms = new RichTextBox { ReadOnly = true, DetectUrls = false, BackColor = Field, ForeColor = Foreground,
            BorderStyle = BorderStyle.None, ScrollBars = RichTextBoxScrollBars.Vertical, Text = Installation.ReadLicense(wizard.Language),
            Bounds = new Rectangle(29, 16, body.Width - 58, body.Height - 74),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom,
            AccessibleName = T("agreement") };
        body.Controls.Add(terms);
        licenseWheel = new LicenseWheelFilter(terms);
        ActiveControl = terms;
        var acceptance = new ShootCheckBox { Text = T("accept"), Checked = wizard.LicenseChecked,
            Bounds = new Rectangle(29, body.Height - 51, body.Width - 58, 43),
            Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom };
        body.Controls.Add(acceptance);
        Button next = AddForward("continue", Advance);
        next.Enabled = acceptance.Checked;
        acceptance.CheckedChanged += delegate { wizard.SetLicenseChecked(acceptance.Checked); next.Enabled = acceptance.Checked; };
        AddCancel();
        AddBack();
    }

    private void DrawInstallation()
    {
        if (wizard.Phase == InstallPhase.Completed)
        {
            AddLabel(body, T("destination"), 29, 23, 575, 22, Muted);
            AddLabel(body, destination, 29, 54, 575, 45, Foreground);
            body.Controls.Add(new ProgressBar { Bounds = new Rectangle(29, 103, body.Width - 58, 19),
                Maximum = 100, Value = 100, AccessibleName = T("finished") });
            var launch = new ShootCheckBox { Text = T("launch"), Checked = true, AutoSize = true,
                Location = new Point(29, 144) };
            body.Controls.Add(launch);
            AddForward("finish", delegate
            {
                LaunchRequested = launch.Checked;
                Close();
            });
            return;
        }

        if (wizard.Phase == InstallPhase.Working)
        {
            progressLabel = AddLabel(body, T("preparing"), 29, 23, 570, 24, Foreground);
            AddLabel(body, destination, 29, 49, 570, 25, Muted);
            progressBar = new ProgressBar { Bounds = new Rectangle(29, 84, body.Width - 58, 19), Maximum = 100,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
            body.Controls.Add(progressBar);
            AddCancel().Enabled = false;
            return;
        }

        AddLabel(body, T("destination"), 29, 23, 570, 24, Muted);
        folderInput = new TextBox { Text = destination, AccessibleName = T("destination"),
            BackColor = Field, ForeColor = Foreground, BorderStyle = BorderStyle.FixedSingle,
            Bounds = new Rectangle(29, 57, body.Width - 187, 30),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
        folderInput.TextChanged += delegate { destination = folderInput.Text; };
        body.Controls.Add(folderInput);
        Button browse = InstallerAppearance.MakeButton(T("browse"), BrowseForFolder);
        browse.Bounds = new Rectangle(body.Width - 148, 52, 119, 35);
        browse.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        body.Controls.Add(browse);
        AddLabel(body, message, 29, 96, body.Width - 58, 43, Accent);
        AddForward("installAction", BeginInstallation);
        AddCancel();
        AddBack();
    }

    private void BrowseForFolder()
    {
        string initial;
        try { initial = Installation.NormalizeDirectory(destination); }
        catch (ArgumentException) { initial = Installation.DefaultDirectory; }
        catch (NotSupportedException) { initial = Installation.DefaultDirectory; }
        catch (PathTooLongException) { initial = Installation.DefaultDirectory; }
        while (!String.IsNullOrEmpty(initial) && !Directory.Exists(initial))
            initial = Path.GetDirectoryName(initial);
        string selected = NativeFileDialog.Pick(this,
            initial ?? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), T("destination"));
        if (selected != null) folderInput.Text = selected;
    }

    private void BeginInstallation()
    {
        try { destination = Installation.NormalizeDirectory(destination); }
        catch (ArgumentException) { message = T("invalidFolder"); Render(); return; }
        catch (NotSupportedException) { message = T("invalidFolder"); Render(); return; }
        catch (PathTooLongException) { message = T("invalidFolder"); Render(); return; }

        if (WindowsInstallation.IsShootRunning(destination, true))
        {
            message = T("closeBeforeInstall");
            Render();
            return;
        }

        wizard.BeginInstallation();
        message = "";
        Render();
        var progress = new InstallProgress(value => PostToWindow(delegate
        {
            if (wizard.Phase != InstallPhase.Working || IsDisposed) return;
            progressBar.Value = value;
            progressLabel.Text = value.ToString("0") + "%   " + T(value >= 75 ? "recording" : value >= 50 ? "copying" : "preparing");
        }));
        Task.Run(delegate
        {
            string error = null;
            try { Installation.Run(wizard, destination, progress); }
            catch (InstallationConflictException) { error = "conflict"; }
            catch (ShootRunningException) { error = "closeBeforeInstall"; }
            catch (IOException) { error = "failure"; }
            catch (UnauthorizedAccessException) { error = "failure"; }
            catch (System.Security.SecurityException) { error = "failure"; }
            PostToWindow(delegate
            {
                wizard.FinishInstallation(error == null);
                message = error == null ? "" : T(error);
                Render();
            });
        });
    }

    private void PostToWindow(MethodInvoker action)
    {
        if (!IsHandleCreated || IsDisposed) return;
        try { BeginInvoke(action); }
        catch (InvalidOperationException) { }
    }

    private sealed class InstallProgress : IProgress<int>
    {
        private readonly Action<int> report;
        public InstallProgress(Action<int> report) { this.report = report; }
        public void Report(int value) { report(value); }
    }

    private void Advance()
    {
        wizard.Advance();
        DialogResult = DialogResult.OK;
    }

    private void AddBack()
    {
        footer.Controls.Add(InstallerAppearance.MakeButton(T("back"), delegate
        {
            wizard.Back();
            DialogResult = DialogResult.OK;
        }));
    }

    private Button AddCancel()
    {
        Button button = InstallerAppearance.MakeButton(T("cancel"), Close);
        footer.Controls.Add(button);
        footer.Controls.SetChildIndex(button, 0);
        CancelButton = button;
        return button;
    }

    private Button AddForward(string key, Action action)
    {
        Button button = InstallerAppearance.MakeButton(T(key), action, true);
        footer.Controls.Add(button);
        AcceptButton = button;
        return button;
    }

    private void DrawHeader(string title, string subtitle)
    {
        Label label = AddLabel(header, T(title), 29, 13, header.Width - 110, 25, Foreground);
        Font headingFont = new Font(Font.FontFamily, 12, FontStyle.Bold);
        label.Font = headingFont;
        label.Disposed += delegate { headingFont.Dispose(); };
        AddLabel(header, T(subtitle), 29, 42, header.Width - 110, 27, Muted);
        AddBrand(header, new Rectangle(header.Width - 67, 14, 43, 43));
    }

    private void AddBrand(Control panel, Rectangle bounds)
    {
        panel.Controls.Add(new PictureBox { Image = brandIcon, Bounds = bounds, SizeMode = PictureBoxSizeMode.Zoom });
    }

    private static Label AddLabel(Control parent, string text, int x, int y, int width, int height, Color color)
    {
        var label = new Label { Text = text, Bounds = new Rectangle(x, y, width, height), ForeColor = color };
        parent.Controls.Add(label);
        return label;
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        if (wizard.Phase == InstallPhase.Working && e.CloseReason == CloseReason.UserClosing) e.Cancel = true;
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        if (licenseWheel != null) Application.AddMessageFilter(licenseWheel);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && licenseWheel != null)
        {
            Application.RemoveMessageFilter(licenseWheel);
            licenseWheel = null;
        }
        base.Dispose(disposing);
        if (disposing) brandIcon.Dispose();
    }
}
