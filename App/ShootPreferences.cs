using System;
using System.Drawing;
using System.IO;

internal sealed class ShootPreferences
{
    public bool RememberArea;
    public Rectangle LastSelection;
    public bool UsePrintScreen = true;
    public bool PreferJpeg;
    public int JpegQuality = 100;
    public int Language;
    public int VideoFrameRate;
    public int VideoQuality = 1;
    public int RecordingAudioSource;
    public int RecordingAudioQuality = 2;

    public static ShootPreferences Load(string path)
    {
        var preferences = new ShootPreferences();
        try
        {
            string[] values = File.ReadAllLines(path);
            preferences.RememberArea = values.Length > 0 && values[0] == "1";
            int x, y, width, height;
            if (values.Length >= 5 && Int32.TryParse(values[1], out x) && Int32.TryParse(values[2], out y) &&
                Int32.TryParse(values[3], out width) && Int32.TryParse(values[4], out height))
                preferences.LastSelection = new Rectangle(x, y, width, height);
            if (values.Length > 5) preferences.UsePrintScreen = values[5] == "1";
            if (values.Length > 6) preferences.PreferJpeg = values[6] == "JPEG";
            int quality;
            if (values.Length > 7 && Int32.TryParse(values[7], out quality) && quality >= 1 && quality <= 100)
                preferences.JpegQuality = quality;
            int language;
            if (values.Length > 8 && Int32.TryParse(values[8], out language) && language >= 0 && language <= 2)
                preferences.Language = language;
            preferences.VideoFrameRate = ReadChoice(values, 9, 3, preferences.VideoFrameRate);
            preferences.VideoQuality = ReadChoice(values, 10, 3, preferences.VideoQuality);
            preferences.RecordingAudioSource = ReadChoice(values, 11, 4, preferences.RecordingAudioSource);
            preferences.RecordingAudioQuality = ReadChoice(values, 12, 3, preferences.RecordingAudioQuality);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        return preferences;
    }

    private static int ReadChoice(string[] values, int position, int count, int defaultValue)
    {
        int index;
        return values.Length > position && Int32.TryParse(values[position], out index) && index >= 0 && index < count
            ? index : defaultValue;
    }

    public void Save(string path)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllLines(path, new[]
            {
                RememberArea ? "1" : "0",
                LastSelection.X.ToString(), LastSelection.Y.ToString(),
                LastSelection.Width.ToString(), LastSelection.Height.ToString(),
                UsePrintScreen ? "1" : "0", PreferJpeg ? "JPEG" : "PNG",
                JpegQuality.ToString(), Language.ToString(),
                VideoFrameRate.ToString(), VideoQuality.ToString(),
                RecordingAudioSource.ToString(), RecordingAudioQuality.ToString()
            });
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}
