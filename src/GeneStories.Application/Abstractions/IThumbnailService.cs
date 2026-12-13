namespace GeneStories.Application.Abstractions;

/// <summary>
/// Produces a small preview image for an image file on disk.
/// Implemented by the presentation layer so the lower layers stay UI-free.
/// </summary>
public interface IThumbnailService
{
    byte[]? Create(string filePath);
}
