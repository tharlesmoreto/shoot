using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

internal sealed class RecordingAudioDialog : Form
{
    private readonly ChoiceSelector audio;

    internal RecordingAudioMode Mode { get { return (RecordingAudioMode)audio.SelectedIndex; } }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(System.IntPtr window, int attribute, ref int value, int size);

    internal static string[] ModeLabels()
    {
        return new[] { AppLanguage.Get("Sem áudio"), AppLanguage.Get("Áudio do computador"),
            AppLanguage.Get("Microfone"), AppLanguage.Get("Computador + microfone") };
    }

    internal RecordingAudioDialog(RecordingAudioMode initial)
    {
        Text = AppLanguage.Get("Gravar tela");
        BackColor = ShootTheme.WindowBackground;
        ForeColor = ShootTheme.TextColor;
        Font = SystemFonts.MessageBoxFont;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        MinimizeBox = MaximizeBox = false;
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(330, 146);

        string label = AppLanguage.Get("Áudio da gravação");
        Controls.Add(new Label { Text = label, Bounds = new Rectangle(20, 16, 290, 22) });
        audio = new ChoiceSelector(ModeLabels())
        {
            Bounds = new Rectangle(20, 41, 290, 34), SelectedIndex = (int)initial, AccessibleName = label
        };
        Controls.Add(audio);

        var start = new Button
        {
            Text = AppLanguage.Get("Iniciar gravação"), Bounds = new Rectangle(96, 96, 126, 32),
            DialogResult = DialogResult.OK, BackColor = ShootTheme.Accent, ForeColor = ShootTheme.WindowBackground,
            FlatStyle = FlatStyle.Flat
        };
        var cancel = new Button
        {
            Text = AppLanguage.Get("Cancelar"), Bounds = new Rectangle(230, 96, 80, 32),
            DialogResult = DialogResult.Cancel, BackColor = ShootTheme.ControlBackground, ForeColor = ShootTheme.TextColor,
            FlatStyle = FlatStyle.Flat
        };
        start.FlatAppearance.BorderSize = cancel.FlatAppearance.BorderSize = 0;
        Controls.Add(start);
        Controls.Add(cancel);
        AcceptButton = start;
        CancelButton = cancel;
    }

    protected override void OnHandleCreated(System.EventArgs e)
    {
        base.OnHandleCreated(e);
        RecordingOverlay.DisableTransitions(this);
        int dark = 1;
        if (DwmSetWindowAttribute(Handle, 20, ref dark, sizeof(int)) != 0)
            DwmSetWindowAttribute(Handle, 19, ref dark, sizeof(int));
    }
}
