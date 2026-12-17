namespace GeneStories.Application.Models;

public sealed record GeocodeLocation(double Latitude, double Longitude, string? FormattedAddress = null);
