using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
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

    public FamilyEditorViewModel(Family? family, IReadOnlyList<Person> allPeople, IEnumerable<Place> places)
    {
        Id = family?.Id;
        PersonOptions = OptionLists.BuildPersonOptions(allPeople);
        _childPersonOptions = OptionLists.BuildPersonOptions(allPeople, includeNone: false);
        PlaceOptions = OptionLists.BuildPlaceOptions(places);

        SelectedPartner1 = PersonOptions.FirstOrDefault(option => option.Value?.Id == family?.Partner1Id) ?? PersonOption.None;
        SelectedPartner2 = PersonOptions.FirstOrDefault(option => option.Value?.Id == family?.Partner2Id) ?? PersonOption.None;
        MarriageDate = family?.MarriageDate ?? string.Empty;
        SelectedMarriagePlace = PlaceOptions.FirstOrDefault(option => option.Value?.Id == family?.MarriagePlaceId) ?? PlaceOption.None;
        Notes = family?.Notes ?? string.Empty;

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
    public List<PlaceOption> PlaceOptions { get; }
    public ObservableCollection<ChildLinkEditorViewModel> Children { get; }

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
    [NotifyPropertyChangedFor(nameof(MarriagePreview))]
    public partial string MarriageDate { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MarriagePreview))]
    public partial PlaceOption SelectedMarriagePlace { get; set; }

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

    public string MarriagePreview
    {
        get
        {
            var place = SelectedMarriagePlace.Value?.Name;
            if (string.IsNullOrWhiteSpace(MarriageDate) && string.IsNullOrWhiteSpace(place))
                return "Marriage not recorded";
            if (!string.IsNullOrWhiteSpace(MarriageDate) && !string.IsNullOrWhiteSpace(place))
                return $"Married {MarriageDate} · {place}";
            return !string.IsNullOrWhiteSpace(MarriageDate)
                ? $"Married {MarriageDate}"
                : $"Married in {place}";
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
        family.MarriageDate = string.IsNullOrWhiteSpace(MarriageDate) ? null : MarriageDate.Trim();
        family.MarriagePlaceId = SelectedMarriagePlace.Value?.Id;
        family.Notes = string.IsNullOrWhiteSpace(Notes) ? null : Notes.Trim();
        family.UpdatedUtc = DateTime.UtcNow;
    }

    public IReadOnlyList<(int ChildId, ChildRelationship Relationship)> BuildChildLinks() =>
        Children
            .Where(child => child.SelectedChild.Value is not null)
            .Select(child => (child.SelectedChild.Value!.Id, child.SelectedRelationship.Value))
            .ToList();
}
