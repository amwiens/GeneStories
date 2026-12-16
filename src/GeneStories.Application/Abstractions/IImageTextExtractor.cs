namespace GeneStories.Application.Abstractions;

/// <summary>
/// Extracts readable text from an image or PDF file.
/// </summary>
public interface IImageTextExtractor
{
    Task<string> ExtractTextAsync(string filePath, CancellationToken cancellationToken = default);
}
