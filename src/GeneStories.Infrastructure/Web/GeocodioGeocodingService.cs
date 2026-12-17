using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using GeneStories.Application.Abstractions;
using GeneStories.Application.Models;

namespace GeneStories.Infrastructure.Web;

/// <summary>
/// Looks up coordinates for an address using the Geocodio geocoding API.
/// </summary>
public sealed class GeocodioGeocodingService : IGeocodingService
{
    private static readonly HttpClient Client = CreateClient();
    private static readonly Uri Endpoint = new("https://api.geocod.io/v2.2/geocode");

    private readonly ISettingsStore _settings;

    public GeocodioGeocodingService(ISettingsStore settings)
    {
        _settings = settings;
    }

    public async Task<IReadOnlyList<GeocodeLocation>> LookupAsync(string address, int maxResults = 5, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(address);
        if (maxResults < 1)
            maxResults = 1;

        var apiKey = _settings.Current.GeocodioApiKey?.Trim();
        if (string.IsNullOrWhiteSpace(apiKey))
            throw new InvalidOperationException("Add a Geocodio API key in Settings before looking up coordinates.");

        var query = string.Create(CultureInfo.InvariantCulture,
            $"q={Uri.EscapeDataString(address.Trim())}&api_key={Uri.EscapeDataString(apiKey)}&limit={maxResults}");
        var requestUri = new UriBuilder(Endpoint) { Query = query }.Uri;

        using var response = await Client.GetAsync(requestUri, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException(BuildErrorMessage(response.StatusCode, body));

        using var document = JsonDocument.Parse(body);
        if (!document.RootElement.TryGetProperty("results", out var results) || results.ValueKind != JsonValueKind.Array)
            return Array.Empty<GeocodeLocation>();

        var locations = new List<GeocodeLocation>();
        foreach (var result in results.EnumerateArray())
        {
            if (!TryReadLocation(result, out var latitude, out var longitude))
                continue;

            var formattedAddress = TryReadString(result, "formatted_address");
            var accuracy = TryReadAccuracy(result);
            var label = BuildLabel(formattedAddress, latitude, longitude, accuracy);
            locations.Add(new GeocodeLocation(latitude, longitude, label));

            if (locations.Count >= maxResults)
                break;
        }

        return locations;
    }

    private static string BuildLabel(string? formattedAddress, double latitude, double longitude, string? accuracy)
    {
        var coordinates = string.Create(CultureInfo.InvariantCulture, $"{latitude:0.######}, {longitude:0.######}");
        if (!string.IsNullOrWhiteSpace(formattedAddress) && !string.IsNullOrWhiteSpace(accuracy))
            return $"{formattedAddress} ({accuracy}) [{coordinates}]";
        if (!string.IsNullOrWhiteSpace(formattedAddress))
            return $"{formattedAddress} [{coordinates}]";
        return coordinates;
    }

    private static string? TryReadAccuracy(JsonElement result)
    {
        if (!result.TryGetProperty("accuracy", out var accuracy))
            return null;

        return accuracy.ValueKind switch
        {
            JsonValueKind.Number => accuracy.TryGetDouble(out var value)
                ? value.ToString("0.##", CultureInfo.InvariantCulture)
                : null,
            JsonValueKind.String => accuracy.GetString(),
            _ => null,
        };
    }

    private static bool TryReadLocation(JsonElement result, out double latitude, out double longitude)
    {
        latitude = 0;
        longitude = 0;

        if (!result.TryGetProperty("location", out var location) || location.ValueKind != JsonValueKind.Object)
            return false;

        return TryReadDouble(location, "lat", out latitude)
            && TryReadDouble(location, "lng", out longitude)
            && latitude is >= -90 and <= 90
            && longitude is >= -180 and <= 180;
    }

    private static bool TryReadDouble(JsonElement element, string propertyName, out double value)
    {
        value = 0;
        if (!element.TryGetProperty(propertyName, out var property))
            return false;

        return property.ValueKind switch
        {
            JsonValueKind.Number => property.TryGetDouble(out value),
            JsonValueKind.String => double.TryParse(property.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out value),
            _ => false,
        };
    }

    private static string? TryReadString(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out var property) || property.ValueKind != JsonValueKind.String)
            return null;

        var value = property.GetString();
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static string BuildErrorMessage(HttpStatusCode statusCode, string body)
    {
        var detail = TryReadError(body);
        if (!string.IsNullOrWhiteSpace(detail))
            return $"Geocodio could not look up that address: {detail}";

        return statusCode switch
        {
            HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden =>
                "Geocodio rejected the request. Check your API key in Settings.",
            HttpStatusCode.TooManyRequests =>
                "Geocodio rate limit reached. Wait a moment and try again.",
            _ => $"Geocodio lookup failed ({(int)statusCode} {statusCode}).",
        };
    }

    private static string? TryReadError(string body)
    {
        if (string.IsNullOrWhiteSpace(body))
            return null;

        try
        {
            using var document = JsonDocument.Parse(body);
            if (document.RootElement.ValueKind == JsonValueKind.Object &&
                document.RootElement.TryGetProperty("error", out var error))
            {
                if (error.ValueKind == JsonValueKind.String)
                    return error.GetString();
                if (error.ValueKind == JsonValueKind.Object && TryReadString(error, "message") is { } message)
                    return message;
            }
        }
        catch (JsonException)
        {
            // Ignore non-JSON error bodies.
        }

        return null;
    }

    private static HttpClient CreateClient()
    {
        var handler = new HttpClientHandler
        {
            AutomaticDecompression = DecompressionMethods.All,
        };

        var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(30) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("GeneStories/1.0");
        client.DefaultRequestHeaders.Accept.ParseAdd("application/json");
        return client;
    }
}
