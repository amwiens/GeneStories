using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GeneStories.Application.Abstractions;
using GeneStories.Application.Models;
using GeneStories.Domain;
using GeneStories.Services;

namespace GeneStories.ViewModels;

public partial class FamiliesViewModel : ViewModelBase, IArchivePage
{
    private readonly IArchiveService _archive;
    private readonly IArchiveRepository _repository;
    private readonly IUrlLauncher _urlLauncher;
    private readonly DialogService _dialogs;
    private readonly ToastService _toasts;
    private readonly ArchiveEvents _events;
    private readonly Func<int, Task> _openPerson;

    private List<Family> _allFamilies = new();
    private Dictionary<int, byte[]> _primaryThumbnails = new();
    private Dictionary<int, IReadOnlyList<LinkedMediaItem>> _mediaLinks = new();
    private Dictionary<int, IReadOnlyList<LinkedWebsite>> _websiteLinks = new();
    private Dictionary<int, IReadOnlyList<EventListItem>> _eventLinks = new();
    private List<Person> _people = new();
    private List<Place> _places = new();

    public FamiliesViewModel(
        IArchiveService archive,
        IArchiveRepository repository,
        IUrlLauncher urlLauncher,
        DialogService dialogs,
        ToastService toasts,
        ArchiveEvents events,
        Func<int, Task> openPerson)
    {
        _archive = archive;
        _repository = repository;
        _urlLauncher = urlLauncher;
        _dialogs = dialogs;
        _toasts = toasts;
        _events = events;
        _openPerson = openPerson;
    }

    public ObservableCollection<Family> Families { get; } = new();

    public ObservableCollection<LinkedMediaItem> FamilyMedia { get; } = new();

    public ObservableCollection<LinkedWebsiteViewModel> WebsiteLinks { get; } = new();

    public ObservableCollection<EventListItem> FamilyEvents { get; } = new();

    [ObservableProperty]
    public partial string SearchText { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelection))]
    [NotifyPropertyChangedFor(nameof(CanEditChildrenOrder))]
    public partial Family? SelectedFamily { get; set; }

    [ObservableProperty]
    public partial bool IsLoading { get; set; }

    [ObservableProperty]
    public partial string ResultSummary { get; set; } = "No families yet";

    [ObservableProperty]
    public partial string EmptyTitle { get; set; } = "No families yet";

    [ObservableProperty]
    public partial string EmptyMessage { get; set; } = "Create a family to connect partners and record their children.";

    [ObservableProperty]
    public partial bool HasResults { get; set; }

    [ObservableProperty]
    public partial bool HasFamilyMedia { get; set; }

    [ObservableProperty]
    public partial string FamilyMediaSummary { get; set; } = "No linked media";

    [ObservableProperty]
    public partial bool HasWebsiteLinks { get; set; }

    [ObservableProperty]
    public partial string WebsiteLinkSummary { get; set; } = "No websites";

    [ObservableProperty]
    public partial bool HasFamilyEvents { get; set; }

    [ObservableProperty]
    public partial string FamilyEventSummary { get; set; } = "No events";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelectedFamilyEvent))]
    public partial EventListItem? SelectedFamilyEvent { get; set; }

    public bool HasSelection => SelectedFamily is not null;
    public bool CanEditChildrenOrder => SelectedFamily?.Children.Count > 1;
    public bool HasSelectedFamilyEvent => SelectedFamilyEvent is not null;

    public async Task LoadAsync()
    {
        if (!_archive.IsOpen)
            return;

        IsLoading = true;
        var selectedId = SelectedFamily?.Id;
        try
        {
            var data = await _repository.GetFamiliesPageAsync();
            _places = data.Places.ToList();
            _people = data.People.ToList();
            _allFamilies = data.Families.ToList();
            _primaryThumbnails = new Dictionary<int, byte[]>(data.FamilyThumbnails);
            _mediaLinks = new Dictionary<int, IReadOnlyList<LinkedMediaItem>>(data.MediaLinks);
            _websiteLinks = new Dictionary<int, IReadOnlyList<LinkedWebsite>>(data.WebsiteLinks);
            _eventLinks = new Dictionary<int, IReadOnlyList<EventListItem>>(data.EventLinks);
            var partnerThumbnails = data.PersonThumbnails;

            foreach (var family in _allFamilies)
            {
                family.PrimaryMediaThumbnail = _primaryThumbnails.TryGetValue(family.Id, out var thumbnail)
                    ? thumbnail
                    : null;

                if (family.Partner1 is not null)
                {
                    family.Partner1.PrimaryMediaThumbnail =
                        partnerThumbnails.TryGetValue(family.Partner1.Id, out var partner1Thumbnail)
                            ? partner1Thumbnail
                            : null;
                }

                if (family.Partner2 is not null)
                {
                    family.Partner2.PrimaryMediaThumbnail =
                        partnerThumbnails.TryGetValue(family.Partner2.Id, out var partner2Thumbnail)
                            ? partner2Thumbnail
                            : null;
                }

                foreach (var childLink in family.Children)
                {
                    if (childLink.Child is null)
                        continue;

                    childLink.Child.PrimaryMediaThumbnail =
                        partnerThumbnails.TryGetValue(childLink.Child.Id, out var childThumbnail)
                            ? childThumbnail
                            : null;
                }
            }

            ApplyFilter();

            if (selectedId is { } id)
                SelectedFamily = Families.FirstOrDefault(f => f.Id == id) ?? Families.FirstOrDefault();
            else if (SelectedFamily is null && Families.Count > 0)
                SelectedFamily = Families[0];

            RefreshFamilyEvents();
            RefreshFamilyMedia();
            RefreshWebsiteLinks();
        }
        finally
        {
            IsLoading = false;
        }
    }

    partial void OnSearchTextChanged(string value) => ApplyFilter();

    private void ApplyFilter()
    {
        var query = SearchText.Trim();
        var matches = string.IsNullOrWhiteSpace(query)
            ? _allFamilies
            : _allFamilies.Where(family =>
                family.DisplayName.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                (family.Notes?.Contains(query, StringComparison.OrdinalIgnoreCase) ?? false) ||
                family.Children.Any(child => child.ChildName.Contains(query, StringComparison.OrdinalIgnoreCase)) ||
                (_eventLinks.TryGetValue(family.Id, out var links) && links.Any(link =>
                    link.PlaceLabel.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                    link.DateLabel.Contains(query, StringComparison.OrdinalIgnoreCase))))
                .ToList();

        var selectedId = SelectedFamily?.Id;
        Families.Clear();
        foreach (var family in matches)
            Families.Add(family);

        if (selectedId is { } id && !Families.Any(f => f.Id == id))
            SelectedFamily = Families.FirstOrDefault();

        HasResults = Families.Count > 0;
        ResultSummary = string.IsNullOrWhiteSpace(query)
            ? Families.Count == 1 ? "1 family" : $"{Families.Count} families"
            : Families.Count == 1 ? "1 match" : $"{Families.Count} matches";

        if (_allFamilies.Count == 0)
        {
            EmptyTitle = "No families yet";
            EmptyMessage = "Create a family to connect partners and record their children.";
        }
        else
        {
            EmptyTitle = "No matches";
            EmptyMessage = $"No family matches \"{query}\". Try another name or clear the search.";
        }
    }

    partial void OnSelectedFamilyChanged(Family? value)
    {
        OnPropertyChanged(nameof(CanEditChildrenOrder));
        RefreshFamilyEvents();
        RefreshFamilyMedia();
        RefreshWebsiteLinks();
    }

    private void RefreshFamilyEvents()
    {
        var selectedId = SelectedFamilyEvent?.Id;
        var events = SelectedFamily is { } family && _eventLinks.TryGetValue(family.Id, out var links)
            ? links
            : Array.Empty<EventListItem>();

        FamilyEvents.Clear();
        foreach (var entry in events)
            FamilyEvents.Add(entry);

        SelectedFamilyEvent = selectedId is null
            ? FamilyEvents.FirstOrDefault()
            : FamilyEvents.FirstOrDefault(entry => entry.Id == selectedId.Value) ?? FamilyEvents.FirstOrDefault();

        HasFamilyEvents = FamilyEvents.Count > 0;
        FamilyEventSummary = FamilyEvents.Count switch
        {
            0 => "No events",
            1 => "1 event",
            _ => $"{FamilyEvents.Count} events",
        };
    }

    private void RefreshFamilyMedia()
    {
        var links = SelectedFamily is { } family && _mediaLinks.TryGetValue(family.Id, out var media)
            ? media
            : Array.Empty<LinkedMediaItem>();

        FamilyMedia.Clear();
        foreach (var link in links)
            FamilyMedia.Add(link);

        HasFamilyMedia = FamilyMedia.Count > 0;
        FamilyMediaSummary = FamilyMedia.Count switch
        {
            0 => "No linked media",
            1 => "1 item",
            _ => $"{FamilyMedia.Count} items",
        };
    }

    [RelayCommand]
    private Task EditMediaCaptionAsync(LinkedMediaItem? item)
        => item is null
            ? Task.CompletedTask
            : MediaCaptionEditing.EditAsync(
                item.AttachmentId,
                item.Title,
                SelectedFamily?.DisplayName ?? string.Empty,
                item.Caption,
                _repository,
                _dialogs,
                LoadAsync,
                _toasts);

    private void RefreshWebsiteLinks()
    {
        var links = SelectedFamily is { } family && _websiteLinks.TryGetValue(family.Id, out var websites)
            ? websites
            : Array.Empty<LinkedWebsite>();

        WebsiteLinks.Clear();
        foreach (var link in links)
            WebsiteLinks.Add(new LinkedWebsiteViewModel(link, OpenWebsiteLinkAsync));

        HasWebsiteLinks = WebsiteLinks.Count > 0;
        WebsiteLinkSummary = WebsiteLinks.Count switch
        {
            0 => "No websites",
            1 => "1 website",
            _ => $"{WebsiteLinks.Count} websites",
        };
    }

    private async Task OpenWebsiteLinkAsync(LinkedWebsiteViewModel link)
    {
        try
        {
            await _urlLauncher.OpenAsync(link.Url);
        }
        catch (Exception ex)
        {
            await _dialogs.ShowErrorAsync("Could not open website", ex.Message);
        }
    }

    [RelayCommand]
    private async Task OpenPersonAsync(Person? person)
    {
        if (person is null)
            return;

        await _openPerson(person.Id);
    }

    [RelayCommand]
    private async Task AddFamilyAsync()
    {
        var factTypes = (await _repository.GetFactTypesPageAsync()).FactTypes;
        var editor = new FamilyEditorViewModel(
            null,
            _people,
            _places,
            factTypes,
            createPlaceAsync: CreatePlaceForEventAsync);
        if (!await _dialogs.ShowFamilyEditorAsync(editor))
            return;
        await SaveEditorAsync(editor);
    }

    [RelayCommand]
    private async Task EditFamilyAsync()
    {
        if (SelectedFamily is null)
            return;

        var family = _allFamilies.FirstOrDefault(f => f.Id == SelectedFamily.Id) ?? SelectedFamily;
        var editor = new FamilyEditorViewModel(family, _people);
        if (!await _dialogs.ShowFamilyEditorAsync(editor))
            return;
        await SaveEditorAsync(editor);
    }

    [RelayCommand]
    private async Task EditChildrenOrderAsync()
    {
        if (SelectedFamily is null || SelectedFamily.Children.Count < 2)
            return;

        var family = _allFamilies.FirstOrDefault(f => f.Id == SelectedFamily.Id) ?? SelectedFamily;
        var editor = new ChildrenOrderEditorViewModel(family);
        if (!await _dialogs.ShowChildrenOrderDialogAsync(editor))
            return;

        var childLinks = editor.Items
            .Select((item, index) => new FamilyChildLink(item.ChildId, item.Relationship, index))
            .ToList();

        try
        {
            await _repository.SaveFamilyAsync(family, childLinks);

            var selectedId = family.Id;
            await LoadAsync();
            SelectedFamily = Families.FirstOrDefault(f => f.Id == selectedId);
            _toasts.Success("Children order saved", family.DisplayName);
            _events.NotifyChanged();
        }
        catch (Exception ex)
        {
            await _dialogs.ShowErrorAsync("Could not save children order", ex.Message);
        }
    }

    private async Task SaveEditorAsync(FamilyEditorViewModel editor)
    {
        if (!editor.CanSave)
        {
            _toasts.Error("Family needs a little more detail", editor.ValidationMessage);
            return;
        }

        var childLinks = editor.BuildChildLinks()
            .Select((link, index) => new FamilyChildLink(link.ChildId, link.Relationship, index))
            .ToList();

        try
        {
            Family family;
            if (editor.Id is null)
            {
                family = new Family();
            }
            else
            {
                family = _allFamilies.FirstOrDefault(f => f.Id == editor.Id.Value)
                    ?? new Family { Id = editor.Id.Value };
            }

            editor.ApplyTo(family);
            var id = await _repository.SaveFamilyAsync(family, childLinks);

            if (editor.IsNew)
            {
                var marriageEvent = editor.BuildMarriageEvent(id, DateTime.UtcNow);
                if (marriageEvent is not null)
                    await _repository.SaveEventAsync(marriageEvent);
            }

            SelectedFamily = null;
            await LoadAsync();
            SelectedFamily = Families.FirstOrDefault(f => f.Id == id);
            _toasts.Success(editor.IsNew ? "Family created" : "Family saved", editor.PreviewName);
            _events.NotifyChanged();
        }
        catch (Exception ex)
        {
            await _dialogs.ShowErrorAsync("Could not save family", ex.Message);
        }
    }

    [RelayCommand]
    private async Task DeleteFamilyAsync()
    {
        if (SelectedFamily is null)
            return;

        var name = SelectedFamily.DisplayName;
        var id = SelectedFamily.Id;
        var confirmed = await _dialogs.ConfirmAsync(
            "Delete family?",
            $"The family connection for {name} will be removed. The people themselves are kept in the archive. This cannot be undone.",
            "Delete family",
            destructive: true);

        if (!confirmed)
            return;

        try
        {
            await _repository.DeleteFamilyAsync(id);

            SelectedFamily = null;
            await LoadAsync();
            _toasts.Success("Family deleted", name);
            _events.NotifyChanged();
        }
        catch (Exception ex)
        {
            await _dialogs.ShowErrorAsync("Could not delete family", ex.Message);
        }
    }

    [RelayCommand]
    private async Task AddFamilyEventAsync()
    {
        if (SelectedFamily is null)
            return;

        var editor = await CreateEventEditorAsync(null);
        if (editor is null)
            return;

        if (!await _dialogs.ShowEventEditorAsync(editor))
            return;

        await SaveEventEditorAsync(editor, isNew: true);
    }

    [RelayCommand]
    private async Task EditFamilyEventAsync()
    {
        if (SelectedFamily is null || SelectedFamilyEvent is null)
            return;

        var existing = await GetSelectedEventEntityAsync();
        if (existing is null)
            return;

        var editor = await CreateEventEditorAsync(existing);
        if (editor is null)
            return;

        if (!await _dialogs.ShowEventEditorAsync(editor))
            return;

        await SaveEventEditorAsync(editor, isNew: false);
    }

    [RelayCommand]
    private async Task DeleteFamilyEventAsync()
    {
        if (SelectedFamily is null || SelectedFamilyEvent is null)
            return;

        var selected = SelectedFamilyEvent;
        var confirmed = await _dialogs.ConfirmAsync(
            "Delete event?",
            $"{selected.EventTypeName} will be removed from this family. This cannot be undone.",
            "Delete event",
            destructive: true);

        if (!confirmed)
            return;

        try
        {
            await _repository.DeleteEventAsync(selected.Id);
            await LoadAsync();
            _toasts.Show("Event deleted", selected.EventTypeName, ToastKind.Warning);
            _events.NotifyChanged();
        }
        catch (Exception ex)
        {
            await _dialogs.ShowErrorAsync("Could not delete event", ex.Message);
        }
    }

    private async Task<EventEditorViewModel?> CreateEventEditorAsync(GenealogyEvent? existing)
    {
        if (SelectedFamily is null)
            return null;

        var factTypesPage = await _repository.GetFactTypesPageAsync();
        return new EventEditorViewModel(
            existing,
            FactRecordType.Family,
            SelectedFamily.Id,
            factTypesPage.FactTypes,
            _places,
            createPlaceAsync: CreatePlaceForEventAsync,
            createPlaceDetailAsync: CreatePlaceDetailForEventAsync);
    }

    private async Task<Place?> CreatePlaceForEventAsync()
    {
        try
        {
            var created = await _dialogs.CreatePlaceAsync(_repository, _places, ownerPlace: null);
            if (created is null)
                return null;

            UpsertLocalPlace(created);
            _toasts.Success("Place added", created.Name);
            _events.NotifyChanged();
            return created;
        }
        catch (Exception ex)
        {
            await _dialogs.ShowErrorAsync("Could not save place", ex.Message);
            return null;
        }
    }

    private async Task<Place?> CreatePlaceDetailForEventAsync(Place ownerPlace)
    {
        try
        {
            var created = await _dialogs.CreatePlaceAsync(_repository, _places, ownerPlace: ownerPlace);
            if (created is null)
                return null;

            UpsertLocalPlace(created);
            _toasts.Success("Place detail added", created.Name);
            _events.NotifyChanged();
            return created;
        }
        catch (Exception ex)
        {
            await _dialogs.ShowErrorAsync("Could not save place detail", ex.Message);
            return null;
        }
    }

    private void UpsertLocalPlace(Place place)
    {
        var index = _places.FindIndex(existing => existing.Id == place.Id);
        if (index >= 0)
            _places[index] = place;
        else
            _places.Add(place);
    }

    private async Task<GenealogyEvent?> GetSelectedEventEntityAsync()
    {
        if (SelectedFamily is null || SelectedFamilyEvent is null)
            return null;

        var events = await _repository.GetEventsAsync(FactRecordType.Family, SelectedFamily.Id);
        return events.FirstOrDefault(entry => entry.Id == SelectedFamilyEvent.Id);
    }

    private async Task SaveEventEditorAsync(EventEditorViewModel editor, bool isNew)
    {
        if (!editor.CanSave)
        {
            _toasts.Error("Event type required", editor.ValidationMessage);
            return;
        }

        try
        {
            var entry = editor.Id is null
                ? new GenealogyEvent { CreatedUtc = editor.CreatedUtc }
                : new GenealogyEvent { Id = editor.Id.Value, CreatedUtc = editor.CreatedUtc };

            editor.ApplyTo(entry);
            var id = await _repository.SaveEventAsync(entry);

            await LoadAsync();
            SelectedFamilyEvent = FamilyEvents.FirstOrDefault(candidate => candidate.Id == id) ?? FamilyEvents.FirstOrDefault();
            _toasts.Success(isNew ? "Event added" : "Event saved", editor.SelectedFactType.Name);
            _events.NotifyChanged();
        }
        catch (Exception ex)
        {
            await _dialogs.ShowErrorAsync("Could not save event", ex.Message);
        }
    }
}
