using System.ComponentModel.DataAnnotations.Schema;

namespace GeneStories.Domain;

public class Family
{
    public int Id { get; set; }

    public int? Partner1Id { get; set; }
    public Person? Partner1 { get; set; }

    public int? Partner2Id { get; set; }
    public Person? Partner2 { get; set; }

    public string? Notes { get; set; }

    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedUtc { get; set; } = DateTime.UtcNow;

    public ICollection<FamilyChild> Children { get; set; } = new List<FamilyChild>();

    [NotMapped]
    public string DisplayName
    {
        get
        {
            var left = Partner1?.FullName ?? "Unknown partner";
            var right = Partner2?.FullName ?? "Unknown partner";
            return $"{left}  &  {right}";
        }
    }

    [NotMapped]
    public string ChildrenLabel => Children.Count switch
    {
        0 => "No children recorded",
        1 => "1 child",
        _ => $"{Children.Count} children",
    };

    /// <summary>
    /// Marriage details are taken from the family's Marriage event, not stored on the family row.
    /// </summary>
    [NotMapped]
    public string MarriageLabel { get; set; } = "Marriage not recorded";

    public static string FormatMarriageLabel(string? date, string? place)
    {
        var trimmedDate = string.IsNullOrWhiteSpace(date) ? null : date.Trim();
        var trimmedPlace = string.IsNullOrWhiteSpace(place) ? null : place.Trim();
        if (trimmedDate is null && trimmedPlace is null)
            return "Marriage not recorded";
        if (trimmedDate is not null && trimmedPlace is not null)
            return $"Married {trimmedDate} · {trimmedPlace}";
        return trimmedDate is not null
            ? $"Married {trimmedDate}"
            : $"Married in {trimmedPlace}";
    }

    /// <summary>
    /// Thumbnail image data for the family's primary attached photograph.
    /// The presentation layer converts this byte array to a bitmap.
    /// </summary>
    [NotMapped]
    public byte[]? PrimaryMediaThumbnail { get; set; }

    [NotMapped]
    public bool HasPrimaryMediaThumbnail => PrimaryMediaThumbnail is { Length: > 0 };

    [NotMapped]
    public string Initials
    {
        get
        {
            var a = Partner1?.Initials ?? "?";
            var b = Partner2?.Initials ?? "?";
            return $"{a}{b}";
        }
    }
}
