using System.ComponentModel.DataAnnotations.Schema;

namespace GeneStories.Domain;

public class Family
{
    public int Id { get; set; }

    public int? Partner1Id { get; set; }
    public Person? Partner1 { get; set; }

    public int? Partner2Id { get; set; }
    public Person? Partner2 { get; set; }

    public string? MarriageDate { get; set; }
    public int? MarriagePlaceId { get; set; }
    public Place? MarriagePlace { get; set; }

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

    [NotMapped]
    public string MarriageLabel
    {
        get
        {
            if (string.IsNullOrWhiteSpace(MarriageDate) && MarriagePlace is null)
                return "Marriage not recorded";
            var place = MarriagePlace?.Name;
            if (!string.IsNullOrWhiteSpace(MarriageDate) && !string.IsNullOrWhiteSpace(place))
                return $"Married {MarriageDate} · {place}";
            return !string.IsNullOrWhiteSpace(MarriageDate)
                ? $"Married {MarriageDate}"
                : $"Married in {place}";
        }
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
