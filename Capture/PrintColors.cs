using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

internal static class PrintColors
{
    private static readonly string PalettePath = ShootData.GetPath("cores.txt");
    private const int EmptySwatch = 0xFFFFFF;
    private static readonly int[] Swatches = new int[16];
    public static Color Current { get; private set; }

    static PrintColors()
    {
        Current = Color.Red;
        for (int i = 0; i < Swatches.Length; i++) Swatches[i] = EmptySwatch;
        try
        {
            string[] lines = File.ReadAllLines(PalettePath);
            int rgb;
            if (lines.Length > 0 && Int32.TryParse(lines[0], out rgb) && rgb >= 0 && rgb <= EmptySwatch)
                Current = Color.FromArgb(255, rgb & 255, (rgb >> 8) & 255, (rgb >> 16) & 255);
            for (int i = 0; i < Swatches.Length && i + 1 < lines.Length; i++)
                if (Int32.TryParse(lines[i + 1], out rgb) && rgb >= 0 && rgb <= EmptySwatch) Swatches[i] = rgb;
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    public static bool Choose(IWin32Window owner, out Color color)
    {
        color = Current;
        using (var dialog = new ShootColorDialog
        {
            Color = Current, FullOpen = false, AllowFullOpen = true, CustomColors = (int[])Swatches.Clone()
        })
        {
            if (dialog.ShowDialog(owner) != DialogResult.OK) return false;
            Current = color = dialog.Color;
            dialog.CustomColors.CopyTo(Swatches, 0);
        }

        // Windows stores custom swatches as COLORREF values, with red in the lowest byte.
        int selected = color.R | (color.G << 8) | (color.B << 16);
        if (Array.IndexOf(Swatches, selected) < 0)
        {
            int slot = Array.IndexOf(Swatches, EmptySwatch);
            if (slot < 0)
            {
                Array.Copy(Swatches, 1, Swatches, 0, Swatches.Length - 1);
                slot = Swatches.Length - 1;
            }
            Swatches[slot] = selected;
        }

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(PalettePath));
            var lines = new string[Swatches.Length + 1];
            lines[0] = selected.ToString();
            for (int i = 0; i < Swatches.Length; i++) lines[i + 1] = Swatches[i].ToString();
            File.WriteAllLines(PalettePath, lines);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        return true;
    }
}
