using Avalonia;
using Avalonia.Media.Imaging;
using GeneStories.Application.Abstractions;

namespace GeneStories.Services;

/// <summary>
/// Avalonia-backed thumbnail helper. Creation implements the application
/// abstraction, while loading is used directly by the presentation layer.
/// </summary>
public sealed class MediaThumbnailService : IThumbnailService
{
    public const int MaximumSize = 200;

    public byte[]? Create(string filePath)
    {
        if (!File.Exists(filePath))
            return null;

        try
        {
            using var source = new Bitmap(filePath);
            var width = source.PixelSize.Width;
            var height = source.PixelSize.Height;
            if (width <= 0 || height <= 0)
                return null;

            var scale = Math.Min(1d, Math.Min(MaximumSize / (double)width, MaximumSize / (double)height));
            var targetWidth = Math.Max(1, (int)Math.Round(width * scale));
            var targetHeight = Math.Max(1, (int)Math.Round(height * scale));

            using var thumbnail = scale >= 1d
                ? source
                : source.CreateScaledBitmap(new PixelSize(targetWidth, targetHeight));

            using var stream = new MemoryStream();
            thumbnail.Save(stream, PngBitmapEncoderOptions.Default);
            return stream.ToArray();
        }
        catch
        {
            return null;
        }
    }

    public static Bitmap? Load(byte[]? thumbnail)
    {
        if (thumbnail is null || thumbnail.Length == 0)
            return null;

        try
        {
            return new Bitmap(new MemoryStream(thumbnail));
        }
        catch
        {
            return null;
        }
    }
}
