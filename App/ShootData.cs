using System;
using System.IO;

internal static class ShootData
{
    // Keep the original directory so existing installations retain their preferences and colors.
    public static string GetPath(string fileName)
    {
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "MeuPrint", fileName);
    }
}
