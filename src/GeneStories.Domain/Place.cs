using System.ComponentModel.DataAnnotations.Schema;

namespace GeneStories.Domain;

public class Place
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;
    public PlaceType Type { get; set; } = PlaceType.City;
    public int? OwnerPlaceId { get; set; }
    public Place? OwnerPlace { get; set; }
    public ICollection<Place> Details { get; set; } = new List<Place>();
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public string? Address { get; set; }
    public string? Notes { get; set; }

    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedUtc { get; set; } = DateTime.UtcNow;

    [NotMapped]
    public string DisplayLocation => OwnerPlace?.Name ?? TypeLabel;

    [NotMapped]
    public string TypeLabel => Type.ToString();

    [NotMapped]
    public bool HasCoordinates => Latitude.HasValue && Longitude.HasValue;

    [NotMapped]
    public string CoordinatesLabel => HasCoordinates
        ? $"{Latitude!.Value:0.0000}° {(Latitude.Value >= 0 ? "N" : "S")}  ·  {Math.Abs(Longitude!.Value):0.0000}° {(Longitude.Value >= 0 ? "E" : "W")}"
        : "No coordinates";

    [NotMapped]
    public string Initial => string.IsNullOrWhiteSpace(Name) ? "?" : Name.Trim()[0].ToString().ToUpperInvariant();

    /// <summary>
    /// Thumbnail image data for the place's primary attached photograph.
    /// The presentation layer converts this byte array to a bitmap.
    /// </summary>
    [NotMapped]
    public byte[]? PrimaryMediaThumbnail { get; set; }

    [NotMapped]
    public bool HasPrimaryMediaThumbnail => PrimaryMediaThumbnail is { Length: > 0 };
}
