namespace GeneStories.Application.Abstractions;

/// <summary>
/// Extracts text from an image file.
/// </summary>
public interface IImageTextExtractor
{
    Task<string> ExtractTextAsync(string imagePath, CancellationToken cancellationToken = default);
}
