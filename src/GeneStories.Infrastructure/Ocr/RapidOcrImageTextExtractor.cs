using GeneStories.Application.Abstractions;
using RapidOcrNet;
using SkiaSharp;

namespace GeneStories.Infrastructure.Ocr;

/// <summary>
/// Uses RapidOCR ONNX models to extract text from images.
/// </summary>
public sealed class RapidOcrImageTextExtractor : IImageTextExtractor, IDisposable
{
    private readonly object _gate = new();
    private RapidOcr? _ocr;
    private bool _disposed;

    public Task<string> ExtractTextAsync(string imagePath, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(imagePath);
        if (!File.Exists(imagePath))
            throw new FileNotFoundException("The selected image file could not be found.", imagePath);

        cancellationToken.ThrowIfCancellationRequested();

        return Task.Run(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            var ocr = GetOrCreateOcr();

            // RapidOcrNet's Detect is synchronous; we run it off the UI thread.
            OcrResult result;
            lock (_gate)
            {
                cancellationToken.ThrowIfCancellationRequested();
                using var bitmap = SKBitmap.Decode(imagePath)
                    ?? throw new InvalidOperationException("The selected file could not be read as an image.");
                result = ocr.Detect(bitmap, RapidOcrOptions.Default);
            }

            cancellationToken.ThrowIfCancellationRequested();
            return (result.StrRes ?? string.Empty).Trim();
        }, cancellationToken);
    }

    private RapidOcr GetOrCreateOcr()
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_ocr is not null)
                return _ocr;

            var ocr = new RapidOcr();
            ocr.InitModels();
            _ocr = ocr;
            return _ocr;
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            _disposed = true;
            _ocr?.Dispose();
            _ocr = null;
        }
    }
}
