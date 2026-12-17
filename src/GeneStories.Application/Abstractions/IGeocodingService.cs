using GeneStories.Application.Models;

namespace GeneStories.Application.Abstractions;

/// <summary>
/// Looks up geographic coordinates for an address.
/// </summary>
public interface IGeocodingService
{
    Task<IReadOnlyList<GeocodeLocation>> LookupAsync(string address, int maxResults = 5, CancellationToken cancellationToken = default);
}
