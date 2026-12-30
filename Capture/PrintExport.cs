using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;

internal static class PrintExport
{
    public static bool PreferJpeg;
    public static int JpegQuality = 100;

    public static string ChoosePath(IWin32Window owner)
    {
        return NativeFileDialog.Save(owner, "Shoot-" + DateTime.Now.ToString("yyyy-MM-dd-HHmmss"),
            AppLanguage.Get("Imagem PNG (*.png)|*.png|Imagem JPEG (*.jpg)|*.jpg"), PreferJpeg);
    }

    public static void Save(Bitmap image, string fileName)
    {
        string extension = Path.GetExtension(fileName);
        if (String.Equals(extension, ".jpg", StringComparison.OrdinalIgnoreCase) ||
            String.Equals(extension, ".jpeg", StringComparison.OrdinalIgnoreCase))
        {
            ImageCodecInfo jpeg = Array.Find(ImageCodecInfo.GetImageEncoders(),
                codec => codec.FormatID == ImageFormat.Jpeg.Guid);
            using (var settings = new EncoderParameters(1))
            {
                settings.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, (long)JpegQuality);
                image.Save(fileName, jpeg, settings);
            }
        }
        else image.Save(fileName, ImageFormat.Png);
    }
}
