using System;

internal enum InstallerStep { Language, License, Installation }
internal enum InstallPhase { Ready, Working, Completed }

internal sealed class WizardState
{
    public const string LicenseEdition = "2026-12";
    public InstallerStep Step { get; private set; }
    public InstallPhase Phase { get; private set; }
    public InstallerLanguage Language { get; private set; }
    public bool LicenseChecked { get; private set; }
    public DateTime? AcceptedAtUtc { get; private set; }

    public WizardState()
    {
        Language = InstallerLanguage.Supported[0];
    }

    public void ChooseLanguage(InstallerLanguage language)
    {
        if (Step != InstallerStep.Language || language == null) throw new InvalidOperationException();
        Language = language;
    }

    public void SetLicenseChecked(bool value)
    {
        if (Step != InstallerStep.License) throw new InvalidOperationException();
        LicenseChecked = value;
    }

    public void Advance()
    {
        if (Step == InstallerStep.Language)
        {
            Step = InstallerStep.License;
            return;
        }
        if (Step != InstallerStep.License || !LicenseChecked) throw new InvalidOperationException();
        AcceptedAtUtc = DateTime.UtcNow;
        Step = InstallerStep.Installation;
    }

    public void Back()
    {
        if (Phase != InstallPhase.Ready || Step == InstallerStep.Language) throw new InvalidOperationException();
        Step = Step == InstallerStep.Installation ? InstallerStep.License : InstallerStep.Language;
        AcceptedAtUtc = null;
        LicenseChecked = false;
    }

    public void BeginInstallation()
    {
        if (Step != InstallerStep.Installation || !LicenseChecked || !AcceptedAtUtc.HasValue ||
            Phase != InstallPhase.Ready) throw new InvalidOperationException();
        Phase = InstallPhase.Working;
    }

    public void FinishInstallation(bool succeeded)
    {
        if (Phase != InstallPhase.Working) throw new InvalidOperationException();
        Phase = succeeded ? InstallPhase.Completed : InstallPhase.Ready;
    }
}
