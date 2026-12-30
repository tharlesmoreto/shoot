using System.Reflection;

[assembly: AssemblyVersion(ReleaseVersion.WindowsNumber)]
[assembly: AssemblyFileVersion(ReleaseVersion.WindowsNumber)]
[assembly: AssemblyInformationalVersion(ReleaseVersion.Number)]

internal static class ReleaseVersion
{
    public const string Number = "1.0";
    public const string WindowsNumber = Number + ".0.0";
}
