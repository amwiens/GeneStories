namespace GeneStories.Application.Abstractions;

/// <summary>
/// Reads public metadata from a website, such as the title shown on the page.
/// </summary>
public interface IWebsiteMetadataService
{
    Task<string> GetTitleAsync(Uri uri, CancellationToken cancellationToken = default);
}
