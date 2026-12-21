using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GeneStories.Domain;

namespace GeneStories.ViewModels;

public sealed class EventTypeOption
{
    public EventTypeOption(FactType value, string label)
    {
        Value = value;
        Label = label;
    }

    public FactType Value { get; }
    public string Label { get; }
    public override string ToString() => Label;
}

/// <summary>
/// Edits a person or family event. Fields shown depend on the selected fact type.
/// </summary>
public partial class EventEditorViewModel : ObservableObject
{
    private readonly List<Place> _allPlaces;
    private readonly Func<Task<Place?>>? _createPlaceAsync;
    private readonly Func<Place, Task<Place?>>? _createPlaceDetailAsync;

    public EventEditorViewModel(
        GenealogyEvent? existing,
        FactRecordType ownerType,
        int ownerId,
        IEnumerable<FactType> factTypes,
        IEnumerable<Place> places,
        Func<Task<Place?>>? createPlaceAsync = null,
        Func<Place, Task<Place?>>? createPlaceDetailAsync = null)
    {
        Id = existing?.Id;
        OwnerType = ownerType;
        OwnerId = ownerId;
        _allPlaces = places.ToList();
        _createPlaceAsync = createPlaceAsync;
        _createPlaceDetailAsync = createPlaceDetailAsync;

        var matchingTypes = factTypes
            .Where(factType => factType.RecordType == ownerType)
            .OrderBy(factType => factType.Name)
            .ToList();

        var options = matchingTypes
            .Select(factType => new EventTypeOption(factType, factType.Name))
            .ToList();

        if (options.Count == 0)
            options.Add(new EventTypeOption(new FactType { Id = 0, Name = "No event types", RecordType = ownerType }, "No event types"));

        EventTypeOptions = options;

        var selectedType = EventTypeOptions.FirstOrDefault(option => option.Value.Id == existing?.EventTypeId)
            ?? EventTypeOptions[0];
        SelectedEventType = selectedType;

        Date = existing?.Date ?? string.Empty;
        Description = existing?.Description ?? string.Empty;
        IsPrimary = existing?.IsPrimary ?? false;
        IsPrivate = existing?.IsPrivate ?? false;
        CreatedUtc = existing?.CreatedUtc ?? DateTime.UtcNow;

        PlaceOptions = BuildPlaceOptions(null);
        SelectedPlace = PlaceOptions.FirstOrDefault(option => option.Value?.Id == existing?.PlaceId) ?? PlaceOption.None;

        RefreshPlaceDetailOptions(existing?.PlaceDetailId);
        UpdateFieldVisibility();
    }

    public int? Id { get; }
    public bool IsNew => Id is null;
    public FactRecordType OwnerType { get; }
    public int OwnerId { get; }
    public DateTime CreatedUtc { get; }

    public string KindLabel => IsNew ? "New event" : "Edit event";
    public IReadOnlyList<EventTypeOption> EventTypeOptions { get; }

    [ObservableProperty]
    public partial List<PlaceOption> PlaceOptions { get; set; } = new() { PlaceOption.None };

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SelectedFactType))]
    [NotifyPropertyChangedFor(nameof(ShowDescription))]
    [NotifyPropertyChangedFor(nameof(ShowDate))]
    [NotifyPropertyChangedFor(nameof(ShowPlace))]
    [NotifyPropertyChangedFor(nameof(CanSave))]
    [NotifyPropertyChangedFor(nameof(ValidationMessage))]
    public partial EventTypeOption SelectedEventType { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowDate))]
    public partial string Date { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowDescription))]
    public partial string Description { get; set; }

    [ObservableProperty]
    public partial bool IsPrimary { get; set; }

    [ObservableProperty]
    public partial bool IsPrivate { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowPlace))]
    [NotifyPropertyChangedFor(nameof(CanAddPlaceDetail))]
    [NotifyCanExecuteChangedFor(nameof(AddPlaceDetailCommand))]
    public partial PlaceOption SelectedPlace { get; set; } = PlaceOption.None;

    [ObservableProperty]
    public partial List<PlaceOption> PlaceDetailOptions { get; set; } = new() { PlaceOption.None };

    [ObservableProperty]
    public partial PlaceOption SelectedPlaceDetail { get; set; } = PlaceOption.None;

    [ObservableProperty]
    public partial bool ShowDescription { get; set; }

    [ObservableProperty]
    public partial bool ShowDate { get; set; }

    [ObservableProperty]
    public partial bool ShowPlace { get; set; }

    public FactType SelectedFactType => SelectedEventType.Value;

    public bool CanSave => SelectedFactType.Id > 0;

    public bool CanAddPlaceDetail => ShowPlace && SelectedPlace?.Value is not null && _createPlaceDetailAsync is not null;
    public bool CanAddPlace => ShowPlace && _createPlaceAsync is not null;

    public string ValidationMessage => SelectedFactType.Id <= 0
        ? "Add a fact type for this kind of record before saving an event."
        : string.Empty;

    partial void OnSelectedEventTypeChanged(EventTypeOption value) => UpdateFieldVisibility();

    partial void OnSelectedPlaceChanged(PlaceOption value)
    {
        // AutoCompleteBox can set SelectedItem to null while the user is typing.
        if (value is null)
        {
            SelectedPlace = PlaceOption.None;
            return;
        }

        RefreshPlaceDetailOptions(null);
        OnPropertyChanged(nameof(CanAddPlaceDetail));
        AddPlaceDetailCommand.NotifyCanExecuteChanged();
    }

    partial void OnSelectedPlaceDetailChanged(PlaceOption value)
    {
        // AutoCompleteBox can set SelectedItem to null while the user is typing.
        if (value is null)
            SelectedPlaceDetail = PlaceOption.None;
    }

    [RelayCommand]
    private async Task AddPlaceAsync()
    {
        if (_createPlaceAsync is null)
            return;

        var created = await _createPlaceAsync();
        if (created is null)
            return;

        UpsertPlace(created);
        var selectedDetailId = SelectedPlaceDetail.Value?.Id;
        PlaceOptions = BuildPlaceOptions(null);
        SelectedPlace = PlaceOptions.FirstOrDefault(option => option.Value?.Id == created.Id) ?? PlaceOption.None;
        RefreshPlaceDetailOptions(selectedDetailId);
    }

    [RelayCommand(CanExecute = nameof(CanAddPlaceDetail))]
    private async Task AddPlaceDetailAsync()
    {
        if (_createPlaceDetailAsync is null || SelectedPlace.Value is not { } ownerPlace)
            return;

        var created = await _createPlaceDetailAsync(ownerPlace);
        if (created is null)
            return;

        UpsertPlace(created);
        RefreshPlaceDetailOptions(created.Id);
    }

    private void UpdateFieldVisibility()
    {
        var factType = SelectedFactType;
        ShowDescription = factType.UsesValue;
        ShowDate = factType.UsesDate;
        ShowPlace = factType.UsesPlace;

        OnPropertyChanged(nameof(CanAddPlace));
        OnPropertyChanged(nameof(CanAddPlaceDetail));
        AddPlaceDetailCommand.NotifyCanExecuteChanged();

        // Keep values but hide irrelevant fields in the UI.
        if (!ShowPlace)
        {
            SelectedPlace = PlaceOption.None;
            RefreshPlaceDetailOptions(null);
        }
    }

    private void RefreshPlaceDetailOptions(int? selectedDetailId)
    {
        var placeId = SelectedPlace?.Value?.Id;
        var details = placeId is null
            ? new List<Place>()
            : _allPlaces.Where(place => place.OwnerPlaceId == placeId).OrderBy(place => place.Name).ToList();

        var options = new List<PlaceOption> { PlaceOption.None };
        options.AddRange(details.Select(detail => new PlaceOption(detail, detail.Name)));
        PlaceDetailOptions = options;
        SelectedPlaceDetail = options.FirstOrDefault(option => option.Value?.Id == selectedDetailId) ?? PlaceOption.None;
    }

    private List<PlaceOption> BuildPlaceOptions(int? selectedId)
    {
        var options = OptionLists.BuildPlaceOptions(_allPlaces.Where(place => place.OwnerPlaceId is null));
        return options;
    }

    private void UpsertPlace(Place place)
    {
        var existingIndex = _allPlaces.FindIndex(candidate => candidate.Id == place.Id);
        if (existingIndex >= 0)
            _allPlaces[existingIndex] = place;
        else
            _allPlaces.Add(place);
    }

    /// <summary>
    /// Copies the edited values onto an event entity ready for the repository.
    /// </summary>
    public void ApplyTo(GenealogyEvent target)
    {
        target.EventTypeId = SelectedFactType.Id;
        target.OwnerType = OwnerType;
        target.OwnerId = OwnerId;
        target.Date = ShowDate && !string.IsNullOrWhiteSpace(Date) ? Date.Trim() : null;
        target.Description = ShowDescription && !string.IsNullOrWhiteSpace(Description) ? Description.Trim() : null;
        target.PlaceId = ShowPlace ? SelectedPlace?.Value?.Id : null;
        target.PlaceDetailId = ShowPlace ? SelectedPlaceDetail?.Value?.Id : null;
        target.IsPrimary = IsPrimary;
        target.IsPrivate = IsPrivate;
        target.Sentence = SelectedFactType.Sentence;
        target.ModifiedUtc = DateTime.UtcNow;
    }
}
