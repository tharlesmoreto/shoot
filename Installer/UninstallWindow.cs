using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

internal sealed class UninstallWindow : Form
{
    private readonly string folder;
    private readonly InstallerLanguage language;
    private readonly Label status;
    private readonly ProgressBar progressBar;
    private readonly Button remove;
    private readonly Button cancel;
    private bool working;

    internal UninstallWindow(string folder, InstallerLanguage language)
    {
        this.folder = folder;
        this.language = language;
        Text = language.Get("uninstallTitle");
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        BackColor = ShootTheme.WindowBackground;
        ForeColor = ShootTheme.TextColor;
        Font = new Font("Segoe UI", 10);
        AutoScaleMode = AutoScaleMode.Dpi;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterScreen;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(520, 230);

        var header = new Panel { Dock = DockStyle.Top, Height = 64, BackColor = ShootTheme.PanelBackground };
        header.Controls.Add(new Label
        {
            Bounds = new Rectangle(24, 19, 410, 28),
            Text = Text,
            Font = new Font(Font, FontStyle.Bold)
        });
        header.Controls.Add(new PictureBox
        {
            Bounds = new Rectangle(460, 14, 36, 36),
            Image = Icon == null ? null : Icon.ToBitmap(),
            SizeMode = PictureBoxSizeMode.Zoom
        });
        Controls.Add(header);

        status = new Label
        {
            Bounds = new Rectangle(24, 82, 472, 48),
            ForeColor = ShootTheme.MutedText,
            AccessibleName = Text,
            Text = language.Get("uninstallNotice")
        };
        Controls.Add(status);
        progressBar = new ProgressBar
        {
            Bounds = new Rectangle(24, 143, 472, 18),
            AccessibleName = Text,
            Visible = false
        };
        Controls.Add(progressBar);

        var footer = InstallerAppearance.MakeFooter(DockStyle.Bottom);
        cancel = InstallerAppearance.MakeButton(language.Get("cancel"), Close);
        remove = InstallerAppearance.MakeButton(language.Get("uninstallAction"), BeginRemoval, true);
        footer.Controls.Add(cancel);
        footer.Controls.Add(remove);
        Controls.Add(footer);
        AcceptButton = remove;
        CancelButton = cancel;
        ActiveControl = cancel;
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        InstallerAppearance.ApplyDarkCaption(Handle);
    }

    private bool ConfirmShootClosed()
    {
        if (!WindowsInstallation.IsShootRunning(folder)) return true;
        using (var warning = new Form
        {
            Text = "Shoot", Icon = Icon, ShowInTaskbar = false,
            StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog,
            MinimizeBox = false, MaximizeBox = false, ClientSize = new Size(445, 122),
            BackColor = ShootTheme.WindowBackground, ForeColor = ShootTheme.TextColor,
            Font = Font, AutoScaleMode = AutoScaleMode.Dpi
        })
        {
            warning.HandleCreated += delegate { InstallerAppearance.ApplyDarkCaption(warning.Handle); };
            warning.Controls.Add(new Label
            {
                Bounds = new Rectangle(20, 18, 405, 40),
                Text = language.Get("closeBeforeUninstall")
            });
            var footer = InstallerAppearance.MakeFooter(DockStyle.Bottom);
            Button next = InstallerAppearance.MakeButton(language.Get("continue"), delegate
            {
                if (!WindowsInstallation.IsShootRunning(folder)) warning.DialogResult = DialogResult.OK;
            }, true);
            footer.Controls.Add(next);
            warning.Controls.Add(footer);
            warning.AcceptButton = next;
            return warning.ShowDialog(this) == DialogResult.OK;
        }
    }

    private async void BeginRemoval()
    {
        if (working || !ConfirmShootClosed()) return;

        working = true;
        remove.Enabled = cancel.Enabled = false;
        progressBar.Value = 0;
        progressBar.Visible = true;
        status.Text = language.Get("uninstallFiles");
        var progress = new Progress<int>(value =>
        {
            progressBar.Value = value;
            status.Text = language.Get(value == 100 ? "uninstallDone" :
                value >= 75 ? "uninstallRegistry" : value >= 45 ? "uninstallShortcut" : "uninstallFiles");
        });

        bool completed = false;
        try
        {
            await Task.Run(() => WindowsInstallation.Remove(folder, progress));
            completed = true;
            status.Text = language.Get("uninstallDone");
            cancel.Text = language.Get("finish");
            remove.Visible = false;
            AcceptButton = cancel;
        }
        catch (ShootRunningException)
        {
            status.Text = language.Get("uninstallNotice");
            BeginInvoke((Action)BeginRemoval);
        }
        catch (Exception error)
        {
            if (!WindowsInstallation.IsRemovalError(error)) throw;
            status.Text = language.Get("uninstallError");
        }
        finally
        {
            working = false;
            cancel.Enabled = true;
            remove.Enabled = !completed;
            if (!completed) progressBar.Visible = false;
            else cancel.Focus();
        }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        if (working) e.Cancel = true;
    }
}
