using System.ComponentModel.DataAnnotations.Schema;

namespace GeneStories.Domain;

/// <summary>
/// Defines a kind of event that can be recorded against a person or a family.
/// Fact types are archive-level configuration: they describe which fields an
/// event offers rather than holding any event data themselves.
/// </summary>
public class FactType
{
    public int Id { get; set; }

    public FactRecordType RecordType { get; set; } = FactRecordType.Person;

    public string Name { get; set; } = string.Empty;
    public string Abbreviation { get; set; } = string.Empty;
    public string GedcomTag { get; set; } = string.Empty;

    public bool UsesValue { get; set; }
    public bool UsesDate { get; set; }
    public bool UsesPlace { get; set; }

    public string Sentence { get; set; } = string.Empty;

    /// <summary>
    /// Built-in fact types ship with the app and cannot be deleted. The flag itself
    /// is assigned on creation and is not exposed in the editor.
    /// </summary>
    public bool IsBuiltIn { get; set; }

    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedUtc { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Events that use this definition.
    /// </summary>
    public ICollection<GenealogyEvent> Events { get; set; } = new List<GenealogyEvent>();

    [NotMapped]
    public string RecordTypeLabel => RecordType == FactRecordType.Family ? "Family" : "Person";

    [NotMapped]
    public string Initial => string.IsNullOrWhiteSpace(Name)
        ? "?"
        : Name.Trim()[0].ToString().ToUpperInvariant();

    /// <summary>
    /// A short summary of the optional fields this fact type enables.
    /// </summary>
    [NotMapped]
    public string FieldsLabel
    {
        get
        {
            var fields = new List<string>();
            if (UsesValue)
                fields.Add("Value");
            if (UsesDate)
                fields.Add("Date");
            if (UsesPlace)
                fields.Add("Place");

            return fields.Count == 0 ? "No fields" : string.Join(" · ", fields);
        }
    }

    [NotMapped]
    public bool HasFields => UsesValue || UsesDate || UsesPlace;

    [NotMapped]
    public bool HasSentence => !string.IsNullOrWhiteSpace(Sentence);

    [NotMapped]
    public string CreatedLabel => CreatedUtc.ToString("d MMM yyyy");

    [NotMapped]
    public string UpdatedLabel => UpdatedUtc.ToString("d MMM yyyy");
}
