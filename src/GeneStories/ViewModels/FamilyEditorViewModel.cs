using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GeneStories.Domain;

namespace GeneStories.ViewModels;

public sealed partial class ChildLinkEditorViewModel : ObservableObject
{
    private readonly Action<ChildLinkEditorViewModel> _remove;

    public ChildLinkEditorViewModel(
        IReadOnlyList<PersonOption> personOptions,
        int? childId,
        ChildRelationship relationship,
        Action<ChildLinkEditorViewModel> remove)
    {
        PersonOptions = personOptions;
        _remove = remove;
        SelectedChild = personOptions.FirstOrDefault(option => option.Value?.Id == childId) ?? new PersonOption(null, "Select a person…");
        SelectedRelationship = OptionLists.RelationshipFor(relationship);
    }

    public IReadOnlyList<PersonOption> PersonOptions { get; }
    public IReadOnlyList<RelationshipOption> RelationshipOptions => OptionLists.Relationships;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ChildName))]
    [NotifyPropertyChangedFor(nameof(ChildInitials))]
    public partial PersonOption SelectedChild { get; set; }

    [ObservableProperty]
    public partial RelationshipOption SelectedRelationship { get; set; }

    public string ChildName => SelectedChild.Value?.FullName ?? "Not selected";
    public string ChildInitials => SelectedChild.Value?.Initials ?? "?";

    [RelayCommand]
    private void Remove() => _remove(this);
}

public partial class FamilyEditorViewModel : ObservableObject
{
    private readonly IReadOnlyList<PersonOption> _childPersonOptions;
    private readonly List<Place> _allPlaces;
    private readonly Func<Task<Place?>>? _createPlaceAsync;

    public FamilyEditorViewModel(
        Family? family,
        IReadOnlyList<Person> allPeople,
        IEnumerable<Place>? places = null,
        IEnumerable<FactType>? factTypes = null,
        Func<Task<Place?>>? createPlaceAsync = null)
    {
        Id = family?.Id;
        PersonOptions = OptionLists.BuildPersonOptions(allPeople);
        _childPersonOptions = OptionLists.BuildPersonOptions(allPeople, includeNone: false);
        _allPlaces = places?.ToList() ?? [];
        _createPlaceAsync = createPlaceAsync;

        SelectedPartner1 = PersonOptions.FirstOrDefault(option => option.Value?.Id == family?.Partner1Id) ?? PersonOption.None;
        SelectedPartner2 = PersonOptions.FirstOrDefault(option => option.Value?.Id == family?.Partner2Id) ?? PersonOption.None;
        Notes = family?.Notes ?? string.Empty;

        PlaceOptions = BuildPlaceOptions();
        SelectedMarriagePlace = PlaceOption.None;
        MarriageFactType = MarriageFactTypes.FindMarriage(factTypes ?? []);

        Children = new ObservableCollection<ChildLinkEditorViewModel>();
        if (family is not null)
        {
            foreach (var child in family.Children.OrderBy(child => child.SortOrder).ThenBy(child => child.Id))
            {
                AddChildRow(child.ChildId, child.Relationship);
            }
        }

        Children.CollectionChanged += (_, _) => RaiseChildrenValidation();
    }

    public int? Id { get; }
    public bool IsNew => Id is null;
    public string KindLabel => IsNew ? "New family" : "Family record";
    public List<PersonOption> PersonOptions { get; }
    public ObservableCollection<ChildLinkEditorViewModel> Children { get; }

    public FactType? MarriageFactType { get; }
    public bool ShowMarriageFields => IsNew;
    public bool CanAddPlace => ShowMarriageFields && _createPlaceAsync is not null;

    [ObservableProperty]
    public partial string MarriageDate { get; set; } = string.Empty;

    [ObservableProperty]
    public partial List<PlaceOption> PlaceOptions { get; set; } = new() { PlaceOption.None };

    [ObservableProperty]
    public partial PlaceOption SelectedMarriagePlace { get; set; } = PlaceOption.None;

    partial void OnSelectedMarriagePlaceChanged(PlaceOption value)
    {
        // AutoCompleteBox can set SelectedItem to null while the user is typing.
        if (value is null)
            SelectedMarriagePlace = PlaceOption.None;
    }

    [RelayCommand(CanExecute = nameof(CanAddPlace))]
    private async Task AddPlaceAsync()
    {
        if (_createPlaceAsync is null)
            return;

        var created = await _createPlaceAsync();
        if (created is null)
            return;

        UpsertPlace(created);
        PlaceOptions = BuildPlaceOptions();
        SelectedMarriagePlace = PlaceOptions.FirstOrDefault(option => option.Value?.Id == created.Id) ?? PlaceOption.None;
    }

    private void UpsertPlace(Place place)
    {
        var index = _allPlaces.FindIndex(existing => existing.Id == place.Id);
        if (index >= 0)
            _allPlaces[index] = place;
        else
            _allPlaces.Add(place);
    }

    private List<PlaceOption> BuildPlaceOptions()
    {
        var options = new List<PlaceOption> { PlaceOption.None };
        options.AddRange(_allPlaces
            .Where(place => place.Id > 0 && place.OwnerPlaceId is null)
            .OrderBy(place => place.Name, StringComparer.OrdinalIgnoreCase)
            .Select(place => new PlaceOption(place, place.Name)));
        return options;
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PreviewName))]
    [NotifyPropertyChangedFor(nameof(Initials))]
    [NotifyPropertyChangedFor(nameof(CanSave))]
    [NotifyPropertyChangedFor(nameof(ValidationMessage))]
    public partial PersonOption SelectedPartner1 { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PreviewName))]
    [NotifyPropertyChangedFor(nameof(Initials))]
    [NotifyPropertyChangedFor(nameof(CanSave))]
    [NotifyPropertyChangedFor(nameof(ValidationMessage))]
    public partial PersonOption SelectedPartner2 { get; set; }

    [ObservableProperty]
    public partial string Notes { get; set; }

    public string PreviewName
    {
        get
        {
            var left = SelectedPartner1.Value?.FullName ?? "Unknown partner";
            var right = SelectedPartner2.Value?.FullName ?? "Unknown partner";
            if (SelectedPartner1.Value is null && SelectedPartner2.Value is null)
                return "New family";
            if (SelectedPartner1.Value is null)
                return right;
            if (SelectedPartner2.Value is null)
                return left;
            return $"{left}  &  {right}";
        }
    }

    public string Initials
    {
        get
        {
            var left = SelectedPartner1.Value?.Initials ?? "?";
            var right = SelectedPartner2.Value?.Initials ?? "?";
            return $"{left}{right}";
        }
    }

    public string ChildrenSummary => Children.Count switch
    {
        0 => "No children added",
        1 => "1 child",
        _ => $"{Children.Count} children",
    };

    public bool CanSave
    {
        get
        {
            if (SelectedPartner1.Value is null && SelectedPartner2.Value is null)
                return false;
            if (SamePartners)
                return false;
            if (Children.Any(child => child.SelectedChild.Value is null))
                return false;
            return !DuplicateChildren;
        }
    }

    public string ValidationMessage
    {
        get
        {
            if (SelectedPartner1.Value is null && SelectedPartner2.Value is null)
                return "Choose at least one partner for this family.";
            if (SamePartners)
                return "The two partners must be different people.";
            if (Children.Any(child => child.SelectedChild.Value is null))
                return "Choose a person for each child, or remove the empty row.";
            if (DuplicateChildren)
                return "The same person is listed as a child more than once.";
            return string.Empty;
        }
    }

    [RelayCommand]
    private void AddChild()
    {
        AddChildRow(null, ChildRelationship.Biological);
    }

    private void AddChildRow(int? childId, ChildRelationship relationship)
    {
        var row = new ChildLinkEditorViewModel(_childPersonOptions, childId, relationship, RemoveChildRow);
        row.PropertyChanged += OnChildRowChanged;
        Children.Add(row);
    }

    private void RemoveChildRow(ChildLinkEditorViewModel row)
    {
        row.PropertyChanged -= OnChildRowChanged;
        Children.Remove(row);
    }

    private void OnChildRowChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(ChildLinkEditorViewModel.SelectedChild) or nameof(ChildLinkEditorViewModel.SelectedRelationship))
            RaiseChildrenValidation();
    }

    private void RaiseChildrenValidation()
    {
        OnPropertyChanged(nameof(ChildrenSummary));
        OnPropertyChanged(nameof(CanSave));
        OnPropertyChanged(nameof(ValidationMessage));
    }

    private bool SamePartners =>
        SelectedPartner1.Value is not null &&
        SelectedPartner2.Value is not null &&
        SelectedPartner1.Value.Id == SelectedPartner2.Value.Id;

    private bool DuplicateChildren
    {
        get
        {
            var ids = Children
                .Select(child => child.SelectedChild.Value?.Id)
                .Where(id => id.HasValue)
                .Select(id => id!.Value)
                .ToList();
            return ids.Count != ids.Distinct().Count();
        }
    }

    public void ApplyTo(Family family)
    {
        family.Partner1Id = SelectedPartner1.Value?.Id;
        family.Partner2Id = SelectedPartner2.Value?.Id;
        family.Notes = string.IsNullOrWhiteSpace(Notes) ? null : Notes.Trim();
        family.UpdatedUtc = DateTime.UtcNow;
    }

    public IReadOnlyList<(int ChildId, ChildRelationship Relationship)> BuildChildLinks() =>
        Children
            .Where(child => child.SelectedChild.Value is not null)
            .Select(child => (child.SelectedChild.Value!.Id, child.SelectedRelationship.Value))
            .ToList();

    /// <summary>
    /// Builds the primary Marriage event for a newly created family, or null when
    /// neither a date nor a place was entered (or no marriage fact type exists).
    /// </summary>
    public GenealogyEvent? BuildMarriageEvent(int familyId, DateTime timestamp)
    {
        if (!IsNew || MarriageFactType is null)
            return null;

        var normalizedDate = string.IsNullOrWhiteSpace(MarriageDate) ? null : MarriageDate.Trim();
        var placeId = SelectedMarriagePlace?.Value?.Id;
        if (normalizedDate is null && placeId is null)
            return null;

        return new GenealogyEvent
        {
            EventTypeId = MarriageFactType.Id,
            OwnerType = FactRecordType.Family,
            OwnerId = familyId,
            Date = normalizedDate,
            PlaceId = placeId,
            IsPrimary = true,
            IsPrivate = false,
            Sentence = MarriageFactType.Sentence,
            CreatedUtc = timestamp,
            ModifiedUtc = timestamp,
        };
    }
}
