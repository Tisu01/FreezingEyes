using System.Drawing;

namespace FreezeEyes.Models;

public sealed class DetectionResult
{
    public bool Success { get; set; }

    public Rectangle Bounds { get; set; }

    public double Score { get; set; }
}