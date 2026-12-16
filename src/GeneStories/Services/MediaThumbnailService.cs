using Avalonia;
using Avalonia.Media.Imaging;
using GeneStories.Application.Abstractions;
using PDFtoImage;
using SkiaSharp;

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
            return IsPdf(filePath)
                ? CreatePdfThumbnail(filePath)
                : CreateImageThumbnail(filePath);
        }
        catch
        {
            return null;
        }
    }

    private static byte[]? CreateImageThumbnail(string filePath)
    {
        using var source = new Bitmap(filePath);
        return EncodeScaledThumbnail(source);
    }

    private static byte[]? CreatePdfThumbnail(string filePath)
    {
        ValidatePdf(filePath);

#pragma warning disable CA1416 // PDFtoImage is supported on the app's target platforms.
        using var stream = File.OpenRead(filePath);
        if (stream.CanSeek)
            stream.Position = 0;

        byte[] bytes = new byte[stream.Length];
        stream.ReadExactly(bytes);
        var base64 = Convert.ToBase64String(bytes);
        using var pdfBitmap = Conversion.ToImage(base64);
#pragma warning restore CA1416

        using var data = pdfBitmap.Encode(SKEncodedImageFormat.Png, 100);
        if (data is null)
            return null;

        using var source = new Bitmap(data.AsStream());
        return EncodeScaledThumbnail(source);
    }

    private static byte[]? EncodeScaledThumbnail(Bitmap source)
    {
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

    private static bool IsPdf(string path)
        => string.Equals(Path.GetExtension(path), ".pdf", StringComparison.OrdinalIgnoreCase);

    private static void ValidatePdf(string pdfPath)
    {
        var fileInfo = new FileInfo(pdfPath);
        if (!fileInfo.Exists || fileInfo.Length == 0)
            throw new InvalidOperationException("The selected PDF file is missing or empty.");

        Span<byte> buffer = stackalloc byte[1024];
        using var stream = File.OpenRead(pdfPath);
        var read = stream.Read(buffer);
        if (read < 5 || buffer[..read].IndexOf("%PDF-"u8) < 0)
            throw new InvalidOperationException("The selected file is not a valid PDF document.");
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
