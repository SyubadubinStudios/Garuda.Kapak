using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace GarudaKapak.Desktop;

public static class ArtCache
{
    private static readonly Dictionary<string, Bitmap?> Cache = new(StringComparer.OrdinalIgnoreCase);

    public static Bitmap? Get(string fileName)
    {
        if (Cache.TryGetValue(fileName, out var existing))
            return existing;

        Bitmap? bmp = null;
        try
        {
            var uri = new Uri($"avares://GarudaKapak.Desktop/Assets/Art/{fileName}");
            if (AssetLoader.Exists(uri))
            {
                using var stream = AssetLoader.Open(uri);
                bmp = new Bitmap(stream);
            }
        }
        catch
        {
            bmp = null;
        }

        Cache[fileName] = bmp;
        return bmp;
    }
}
