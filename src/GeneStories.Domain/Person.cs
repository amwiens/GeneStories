using System.ComponentModel.DataAnnotations.Schema;

namespace GeneStories.Domain;

public class Person
{
    public int Id { get; set; }

    public string GivenName { get; set; } = string.Empty;
    public string Surname { get; set; } = string.Empty;
    public string? Nickname { get; set; }
    public Sex Sex { get; set; } = Sex.Unknown;

    // Vital details live in GenealogyEvent rows. These helpers are populated by
    // the repository for display only and are not stored in the People table.
    [NotMapped]
    public string? BirthDate { get; set; }

    [NotMapped]
    public int? BirthPlaceId { get; set; }

    [NotMapped]
    public Place? BirthPlace { get; set; }

    [NotMapped]
    public string? DeathDate { get; set; }

    [NotMapped]
    public int? DeathPlaceId { get; set; }

    [NotMapped]
    public Place? DeathPlace { get; set; }

    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedUtc { get; set; } = DateTime.UtcNow;

    public ICollection<Family> FamiliesAsPartner1 { get; set; } = new List<Family>();
    public ICollection<Family> FamiliesAsPartner2 { get; set; } = new List<Family>();
    public ICollection<FamilyChild> ChildLinks { get; set; } = new List<FamilyChild>();

    [NotMapped]
    public string FullName
    {
        get
        {
            var name = string.Join(" ", new[] { GivenName, Surname }
                .Where(part => !string.IsNullOrWhiteSpace(part))
                .Select(part => part.Trim()));
            return string.IsNullOrWhiteSpace(name) ? "Unnamed person" : name;
        }
    }

    [NotMapped]
    public string Initials
    {
        get
        {
            var first = string.IsNullOrWhiteSpace(GivenName) ? '?' : GivenName.Trim()[0];
            var last = string.IsNullOrWhiteSpace(Surname) ? '\0' : Surname.Trim()[0];
            return last == '\0' ? first.ToString().ToUpperInvariant() : $"{first}{last}".ToUpperInvariant();
        }
    }

    [NotMapped]
    public string Lifespan
    {
        get
        {
            var hasBirth = !string.IsNullOrWhiteSpace(BirthDate);
            var hasDeath = !string.IsNullOrWhiteSpace(DeathDate);
            if (hasBirth && hasDeath)
                return $"{BirthDate} – {DeathDate}";
            if (hasBirth)
                return $"b. {BirthDate}";
            if (hasDeath)
                return $"d. {DeathDate}";
            return "Dates unknown";
        }
    }

    [NotMapped]
    public string SummaryLine
    {
        get
        {
            var place = BirthPlace?.Name;
            return !string.IsNullOrWhiteSpace(place)
                ? $"Born in {place}"
                : Lifespan;
        }
    }

    /// <summary>
    /// Thumbnail image data for the person's primary attached photograph.
    /// The presentation layer converts this byte array to a bitmap.
    /// </summary>
    [NotMapped]
    public byte[]? PrimaryMediaThumbnail { get; set; }

    [NotMapped]
    public bool HasPrimaryMediaThumbnail => PrimaryMediaThumbnail is { Length: > 0 };

    [NotMapped]
    public bool IsLiving => string.IsNullOrWhiteSpace(DeathDate);

    [NotMapped]
    public string SexLabel => Sex switch
    {
        Sex.Female => "Female",
        Sex.Male => "Male",
        Sex.NonBinary => "Non-binary",
        Sex.Other => "Other",
        _ => "Unknown",
    };
}
