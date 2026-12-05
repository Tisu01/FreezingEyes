using FreezeEyes.Models;

namespace FreezeEyes.Capture;

public sealed class HistoryManager
{
    private readonly List<CaptureHistoryItem>
        _items = new();

        public HistoryManager()
{
    Directory.CreateDirectory("Captures");

    foreach (string file in
        Directory.GetFiles(
            "Captures",
            "*.png"))
    {
        try
        {
            _items.Add(
                new CaptureHistoryItem
                {
                    Name =
                        Path.GetFileNameWithoutExtension(file),

                    Image =
                        new Bitmap(file),

                    CreatedAt =
                        File.GetCreationTime(file)
                });
        }
        catch
        {
        }
    }

    _items.Sort(
        (a, b) =>
            b.CreatedAt.CompareTo(
                a.CreatedAt));
}

    public IReadOnlyList<CaptureHistoryItem>
        Items => _items;

public void Add(
    Bitmap image)
{
    Directory.CreateDirectory(
        "Captures");

    string fileName =
        $"Capture_{DateTime.Now:yyyyMMdd_HHmmss}.png";

    string filePath =
        Path.Combine(
            "Captures",
            fileName);

    image.Save(filePath);

    _items.Insert(
        0,
        new CaptureHistoryItem
        {
            Name = fileName,

            Image =
                (Bitmap)image.Clone(),

            CreatedAt =
                DateTime.Now
        });
}

    public CaptureHistoryItem? Get(
        int index)
    {
        if (index < 0 ||
            index >= _items.Count)
        {
            return null;
        }

        return _items[index];
    }

public void Remove(
    CaptureHistoryItem item)
{
    item.Image?.Dispose();

    string file =
        Path.Combine(
            "Captures",
            item.Name);

    if (!file.EndsWith(".png"))
    {
        file += ".png";
    }

    if (File.Exists(file))
    {
        File.Delete(file);
    }

    _items.Remove(item);
}

    public void Clear()
    {
        foreach (var item in _items)
        {
            item.Image?.Dispose();
        }

        _items.Clear();
    }
}