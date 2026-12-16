using GeneStories.Application.Models;

namespace GeneStories.Application.Abstractions;

/// <summary>
/// Reads public metadata from a website, such as the title and main content.
/// </summary>
public interface IWebsiteMetadataService
{
    Task<WebsitePageMetadata> GetPageMetadataAsync(Uri uri, CancellationToken cancellationToken = default);
}
