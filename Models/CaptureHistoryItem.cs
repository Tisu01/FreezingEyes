namespace FreezeEyes.Models;

public sealed class CaptureHistoryItem
{
    public Guid Id { get; init; }
        = Guid.NewGuid();

    public string Name { get; set; }
        = string.Empty;

    public string FilePath { get; set; }
        = string.Empty;

    public Bitmap? Image { get; set; }

    public DateTime CreatedAt { get; set; }
        = DateTime.Now;
}