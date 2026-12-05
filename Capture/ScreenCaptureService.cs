using System.Drawing;

namespace FreezeEyes.Capture;

public sealed class ScreenCaptureService
{
    public Bitmap CropRegion(
    Bitmap source,
    Rectangle rect)
{
    Bitmap result =
        new Bitmap(
            rect.Width,
            rect.Height);

    using Graphics g =
        Graphics.FromImage(
            result);

    g.DrawImage(
        source,
        new Rectangle(
            0,
            0,
            rect.Width,
            rect.Height),
        rect,
        GraphicsUnit.Pixel);

    return result;
}
public Bitmap CaptureScreen()
{
    Rectangle bounds =
        SystemInformation.VirtualScreen;

    Bitmap bitmap =
        new Bitmap(
            bounds.Width,
            bounds.Height);

    using Graphics g =
        Graphics.FromImage(bitmap);

    g.CopyFromScreen(
        bounds.Left,
        bounds.Top,
        0,
        0,
        bounds.Size);

    return bitmap;
}

    public Bitmap CaptureRegion(
        Rectangle region)
    {
        Bitmap bitmap =
            new Bitmap(
                region.Width,
                region.Height);

        using Graphics g =
            Graphics.FromImage(bitmap);

        g.CopyFromScreen(
            region.Location,
            Point.Empty,
            region.Size);

        return bitmap;
    }
}
