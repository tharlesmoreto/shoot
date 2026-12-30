using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;

internal sealed class PinnedPrint : Form
{
    private const int ShadowMargin = 12;
    private readonly Bitmap sourceImage;
    private readonly ContextMenuStrip menu;
    private Point dragOffset;
    private Size imageSize;
    private double zoom;
    private readonly double minZoom;
    private readonly double maxZoom;

    public PinnedPrint(Bitmap image, Rectangle available, float scale)
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        Cursor = Cursors.SizeAll;
        Text = AppLanguage.Get("Print fixado");
        sourceImage = image;
        int longestSide = Math.Max(image.Width, image.Height);
        minZoom = Math.Min(scale, 48.0 / longestSide);
        maxZoom = Math.Max(scale, Math.Min(available.Width * 1.5 / image.Width,
            available.Height * 1.5 / image.Height));
        zoom = scale;
        int width = Math.Max(1, (int)(image.Width * scale));
        int height = Math.Max(1, (int)(image.Height * scale));
        imageSize = new Size(width, height);
        Size outerSize = new Size(width + 2 * ShadowMargin, height + 2 * ShadowMargin);
        Bounds = new Rectangle(available.Left + (available.Width - outerSize.Width) / 2,
            available.Top + (available.Height - outerSize.Height) / 2, outerSize.Width, outerSize.Height);

        menu = new ContextMenuStrip();
        menu.Items.Add(AppLanguage.Get("Desafixar"), null, delegate { Close(); });
        ContextMenuStrip = menu;
    }

    private void DrawSurface(Bitmap surface, Size size)
    {
        var content = new Rectangle(new Point(ShadowMargin, ShadowMargin), size);
        using (Graphics graphics = Graphics.FromImage(surface))
        {
            graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            for (int radius = 8; radius >= 1; radius--)
            {
                Rectangle shadow = Rectangle.Inflate(content, radius, radius);
                shadow.Offset(0, 3);
                using (var brush = new SolidBrush(Color.FromArgb(5 + (8 - radius) * 2, Color.Black)))
                using (var shape = ShootTheme.RoundedPath(shadow, radius * 2))
                {
                    graphics.FillPath(brush, shape);
                }
            }
            graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
            graphics.DrawImage(sourceImage, content, new Rectangle(Point.Empty, sourceImage.Size), GraphicsUnit.Pixel);
        }
    }

    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams parameters = base.CreateParams;
            parameters.ExStyle |= 0x00080000 | 0x00000080;
            return parameters;
        }
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        if (!RenderPrint(Location, imageSize))
        {
            MessageBox.Show(Owner, AppLanguage.Get("Não foi possível exibir o print fixado."), "Shoot");
            Close();
        }
    }

    private bool RenderPrint(Point position, Size imageDimensions)
    {
        using (var surface = new Bitmap(imageDimensions.Width + 2 * ShadowMargin,
            imageDimensions.Height + 2 * ShadowMargin, PixelFormat.Format32bppPArgb))
        {
            DrawSurface(surface, imageDimensions);
            return LayeredSurface.Present(Handle, surface, position);
        }
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        var content = new Rectangle(new Point(ShadowMargin, ShadowMargin), imageSize);
        if (!content.Contains(e.Location) || Capture) return;
        double nextZoom = Math.Max(minZoom, Math.Min(maxZoom,
            zoom * Math.Pow(1.15, (double)e.Delta / SystemInformation.MouseWheelScrollDelta)));
        if (nextZoom == zoom) return;

        var nextSize = new Size(Math.Max(1, (int)Math.Round(sourceImage.Width * nextZoom)),
            Math.Max(1, (int)Math.Round(sourceImage.Height * nextZoom)));
        double anchorX = (double)(e.X - ShadowMargin) / imageSize.Width;
        double anchorY = (double)(e.Y - ShadowMargin) / imageSize.Height;
        Point pointer = PointToScreen(e.Location);
        var position = new Point(pointer.X - ShadowMargin - (int)Math.Round(anchorX * nextSize.Width),
            pointer.Y - ShadowMargin - (int)Math.Round(anchorY * nextSize.Height));
        if (nextSize != imageSize && !RenderPrint(position, nextSize)) return;
        imageSize = nextSize;
        zoom = nextZoom;
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        if (e.Clicks == 2)
        {
            Close();
            return;
        }
        dragOffset = e.Location;
        Capture = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (Capture && e.Button == MouseButtons.Left)
            Location = new Point(Cursor.Position.X - dragOffset.X, Cursor.Position.Y - dragOffset.Y);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button == MouseButtons.Left) Capture = false;
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData != Keys.Escape) return base.ProcessCmdKey(ref msg, keyData);
        Close();
        return true;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            sourceImage.Dispose();
            menu.Dispose();
        }
        base.Dispose(disposing);
    }
}
