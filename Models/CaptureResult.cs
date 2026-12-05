using System.Drawing;

namespace FreezeEyes.Models;

public sealed class CaptureResult
{
    public Bitmap? Image { get; set; }

    public bool IsSuccess => Image != null;
}