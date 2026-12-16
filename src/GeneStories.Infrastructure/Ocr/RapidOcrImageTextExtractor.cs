using GeneStories.Application.Abstractions;
using PDFtoImage;
using RapidOcrNet;
using SkiaSharp;

namespace GeneStories.Infrastructure.Ocr;

/// <summary>
/// Uses RapidOCR ONNX models to extract text from images and PDF pages.
/// </summary>
public sealed class RapidOcrImageTextExtractor : IImageTextExtractor, IDisposable
{
    private static readonly HashSet<string> PdfExtensions = new(StringComparer.OrdinalIgnoreCase) { ".pdf" };

    private readonly object _gate = new();
    private RapidOcr? _ocr;
    private bool _disposed;

    public Task<string> ExtractTextAsync(string filePath, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        if (!File.Exists(filePath))
            throw new FileNotFoundException("The selected file could not be found.", filePath);

        cancellationToken.ThrowIfCancellationRequested();

        return Task.Run(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            var ocr = GetOrCreateOcr();

            return IsPdf(filePath)
                ? ExtractFromPdf(ocr, filePath, cancellationToken)
                : ExtractFromImage(ocr, filePath, cancellationToken);
        }, cancellationToken);
    }

    private string ExtractFromImage(RapidOcr ocr, string imagePath, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            cancellationToken.ThrowIfCancellationRequested();
            using var bitmap = SKBitmap.Decode(imagePath)
                ?? throw new InvalidOperationException("The selected file could not be read as an image.");
            return DetectText(ocr, bitmap, cancellationToken);
        }
    }

    private string ExtractFromPdf(RapidOcr ocr, string pdfPath, CancellationToken cancellationToken)
    {
        ValidatePdf(pdfPath, cancellationToken);

        var parts = new List<string>();

#pragma warning disable CA1416 // PDFtoImage is supported on the app's target platforms.
        try
        {
            using (var stream = File.OpenRead(pdfPath))
            {
                if (stream.CanSeek)
                    stream.Position = 0;

                byte[] bytes = new byte[stream.Length];
                stream.ReadExactly(bytes);
                var base64 = Convert.ToBase64String(bytes);
                foreach (var bitmap in Conversion.ToImages(base64))
                {
                    using (bitmap)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        string text;
                        lock (_gate)
                        {
                            cancellationToken.ThrowIfCancellationRequested();
                            text = DetectText(ocr, bitmap, cancellationToken);
                        }

                        if (!string.IsNullOrWhiteSpace(text))
                            parts.Add(text);
                    }
                }
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException and not InvalidOperationException)
        {
            throw new InvalidOperationException(
                $"The PDF file '{Path.GetFileName(pdfPath)}' could not be converted for OCR. The file may be damaged, password-protected, or use unsupported PDF features. ({ex.Message})",
                ex);
        }
#pragma warning restore CA1416

        return string.Join(Environment.NewLine + Environment.NewLine, parts);
    }

    private static string DetectText(RapidOcr ocr, SKBitmap bitmap, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var result = ocr.Detect(bitmap, RapidOcrOptions.Default);
        cancellationToken.ThrowIfCancellationRequested();
        return (result.StrRes ?? string.Empty).Trim();
    }

    private static bool IsPdf(string path)
        => PdfExtensions.Contains(Path.GetExtension(path));

    private static void ValidatePdf(string pdfPath, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var fileInfo = new FileInfo(pdfPath);
        if (!fileInfo.Exists)
            throw new FileNotFoundException("The selected file could not be found.", pdfPath);

        if (fileInfo.Length == 0)
            throw new InvalidOperationException("The selected PDF file is empty.");

        Span<byte> buffer = stackalloc byte[1024];
        using var stream = File.OpenRead(pdfPath);
        var read = stream.Read(buffer);
        if (read < 5 || !ContainsPdfSignature(buffer[..read]))
            throw new InvalidOperationException("The selected file is not a valid PDF document.");
    }

    private static bool ContainsPdfSignature(ReadOnlySpan<byte> bytes)
        => bytes.IndexOf("%PDF-"u8) >= 0;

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
