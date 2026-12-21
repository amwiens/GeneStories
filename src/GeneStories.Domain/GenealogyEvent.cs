using System.ComponentModel.DataAnnotations.Schema;

namespace GeneStories.Domain;

/// <summary>
/// A dated fact recorded against a person or a family. The event type points at a
/// <see cref="FactType"/> definition that describes the fields the event can use.
/// </summary>
public class GenealogyEvent
{
    public int Id { get; set; }

    /// <summary>
    /// Foreign key to FactTypes.Id.
    /// </summary>
    public int EventTypeId { get; set; }
    public FactType? EventType { get; set; }

    public FactRecordType OwnerType { get; set; } = FactRecordType.Person;
    public int OwnerId { get; set; }

    public int? PlaceId { get; set; }
    public Place? Place { get; set; }

    /// <summary>
    /// A place detail record whose OwnerPlaceId equals PlaceId.
    /// </summary>
    public int? PlaceDetailId { get; set; }
    public Place? PlaceDetail { get; set; }

    /// <summary>
    /// Free-text date, matching the other historical date fields in the archive.
    /// </summary>
    public string? Date { get; set; }

    public bool IsPrimary { get; set; }
    public bool IsPrivate { get; set; }

    /// <summary>
    /// Optional details/value for this event (shown when the fact type uses a value).
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// The rendered sentence for this event, using the fact type's template.
    /// </summary>
    public string? Sentence { get; set; }

    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    public DateTime ModifiedUtc { get; set; } = DateTime.UtcNow;

    [NotMapped]
    public string OwnerTypeLabel => OwnerType == FactRecordType.Family ? "Family" : "Person";

    [NotMapped]
    public bool HasDate => !string.IsNullOrWhiteSpace(Date);

    [NotMapped]
    public bool HasDescription => !string.IsNullOrWhiteSpace(Description);

    [NotMapped]
    public bool HasSentence => !string.IsNullOrWhiteSpace(Sentence);

    [NotMapped]
    public string CreatedLabel => CreatedUtc.ToString("d MMM yyyy");

    [NotMapped]
    public string ModifiedLabel => ModifiedUtc.ToString("d MMM yyyy");
}
