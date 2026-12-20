using CommunityToolkit.Mvvm.ComponentModel;
using GeneStories.Domain;

namespace GeneStories.ViewModels;

/// <summary>
/// Edits the definition of a fact type that can be used on people or families.
/// </summary>
public partial class FactTypeEditorViewModel : ObservableObject
{
    public FactTypeEditorViewModel(FactType? factType)
    {
        Id = factType?.Id;
        SelectedRecordType = OptionLists.FactRecordTypeFor(factType?.RecordType ?? FactRecordType.Person);
        Name = factType?.Name ?? string.Empty;
        Abbreviation = factType?.Abbreviation ?? string.Empty;
        GedcomTag = factType?.GedcomTag ?? string.Empty;
        UsesValue = factType?.UsesValue ?? false;
        UsesDate = factType?.UsesDate ?? false;
        UsesPlace = factType?.UsesPlace ?? false;
        Sentence = factType?.Sentence ?? string.Empty;
    }

    public int? Id { get; }
    public bool IsNew => Id is null;
    public string KindLabel => IsNew ? "New fact type" : "Fact type";
    public IReadOnlyList<FactRecordTypeOption> RecordTypes => OptionLists.FactRecordTypes;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PreviewName))]
    [NotifyPropertyChangedFor(nameof(Initial))]
    [NotifyPropertyChangedFor(nameof(CanSave))]
    [NotifyPropertyChangedFor(nameof(ValidationMessage))]
    public partial string Name { get; set; }

    [ObservableProperty]
    public partial string Abbreviation { get; set; }

    [ObservableProperty]
    public partial string GedcomTag { get; set; }

    [ObservableProperty]
    public partial FactRecordTypeOption SelectedRecordType { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FieldSummary))]
    public partial bool UsesValue { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FieldSummary))]
    public partial bool UsesDate { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FieldSummary))]
    public partial bool UsesPlace { get; set; }

    [ObservableProperty]
    public partial string Sentence { get; set; }

    public string PreviewName => string.IsNullOrWhiteSpace(Name) ? "Unnamed fact type" : Name.Trim();

    public string Initial => string.IsNullOrWhiteSpace(Name)
        ? "?"
        : Name.Trim()[0].ToString().ToUpperInvariant();

    public string RecordTypeLabel => SelectedRecordType.Label;

    /// <summary>
    /// A readable preview of which fields the saved fact type will offer.
    /// </summary>
    public string FieldSummary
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

            return fields.Count == 0 ? "No fields enabled" : string.Join(" · ", fields);
        }
    }

    public bool CanSave => !string.IsNullOrWhiteSpace(Name);

    public string ValidationMessage => string.IsNullOrWhiteSpace(Name)
        ? "Give this fact type a name before saving."
        : string.Empty;

    /// <summary>
    /// Copies the edited values onto an entity ready for the repository.
    /// </summary>
    public void ApplyTo(FactType factType)
    {
        factType.RecordType = SelectedRecordType.Value;
        factType.Name = Name.Trim();
        factType.Abbreviation = Abbreviation.Trim();
        factType.GedcomTag = GedcomTag.Trim();
        factType.UsesValue = UsesValue;
        factType.UsesDate = UsesDate;
        factType.UsesPlace = UsesPlace;
        factType.Sentence = Sentence.Trim();
        factType.UpdatedUtc = DateTime.UtcNow;
    }
}
