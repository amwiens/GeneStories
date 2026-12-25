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

public partial class PlacesViewModel : ViewModelBase, IArchivePage
{
    private readonly IArchiveService _archive;
    private readonly IArchiveRepository _repository;
    private readonly IGeocodingService _geocoding;
    private readonly IUrlLauncher _urlLauncher;
    private readonly DialogService _dialogs;
    private readonly ToastService _toasts;
    private readonly ArchiveEvents _events;

    private List<Place> _allPlaces = new();
    private Dictionary<int, byte[]> _primaryThumbnails = new();
    private Dictionary<int, IReadOnlyList<LinkedMediaItem>> _mediaLinks = new();
    private Dictionary<int, IReadOnlyList<LinkedWebsite>> _websiteLinks = new();

    public PlacesViewModel(
        IArchiveService archive,
        IArchiveRepository repository,
        IGeocodingService geocoding,
        IUrlLauncher urlLauncher,
        DialogService dialogs,
        ToastService toasts,
        ArchiveEvents events)
    {
        _archive = archive;
        _repository = repository;
        _geocoding = geocoding;
        _urlLauncher = urlLauncher;
        _dialogs = dialogs;
        _toasts = toasts;
        _events = events;
    }

    public ObservableCollection<Place> Places { get; } = new();

    public ObservableCollection<LinkedMediaItem> PlaceMedia { get; } = new();

    public ObservableCollection<LinkedWebsiteViewModel> WebsiteLinks { get; } = new();

    public event Action<Place, Place>? PlaceDetailRequested;

    [ObservableProperty]
    public partial string SearchText { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelection))]
    public partial Place? SelectedPlace { get; set; }

    [ObservableProperty]
    public partial bool IsLoading { get; set; }

    [ObservableProperty]
    public partial string ResultSummary { get; set; } = "No places yet";

    [ObservableProperty]
    public partial string EmptyTitle { get; set; } = "No places yet";

    [ObservableProperty]
    public partial string EmptyMessage { get; set; } = "Add a town, parish or country to anchor your family's story.";

    [ObservableProperty]
    public partial bool HasResults { get; set; }

    [ObservableProperty]
    public partial bool HasPlaceMedia { get; set; }

    [ObservableProperty]
    public partial string PlaceMediaSummary { get; set; } = "No linked media";

    [ObservableProperty]
    public partial bool HasWebsiteLinks { get; set; }

    [ObservableProperty]
    public partial string WebsiteLinkSummary { get; set; } = "No websites";

    public bool HasSelection => SelectedPlace is not null;

    public async Task LoadAsync()
    {
        if (!_archive.IsOpen)
            return;

        IsLoading = true;
        var selectedId = SelectedPlace?.Id;
        try
        {
            var data = await _repository.GetPlacesPageAsync();
            _allPlaces = data.Places.ToList();
            _primaryThumbnails = new Dictionary<int, byte[]>(data.PrimaryThumbnails);
            _mediaLinks = new Dictionary<int, IReadOnlyList<LinkedMediaItem>>(data.MediaLinks);
            _websiteLinks = new Dictionary<int, IReadOnlyList<LinkedWebsite>>(data.WebsiteLinks);

            foreach (var place in _allPlaces)
            {
                place.PrimaryMediaThumbnail = _primaryThumbnails.TryGetValue(place.Id, out var thumbnail)
                    ? thumbnail
                    : null;
            }

            ApplyFilter();

            if (selectedId is { } id)
                SelectedPlace = Places.FirstOrDefault(p => p.Id == id) ?? Places.FirstOrDefault();
            else if (SelectedPlace is null && Places.Count > 0)
                SelectedPlace = Places[0];

            RefreshPlaceMedia();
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
        var matches = _allPlaces
            .Where(place => place.OwnerPlaceId is null)
            .Where(place => string.IsNullOrWhiteSpace(query) ||
                place.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                (place.Notes?.Contains(query, StringComparison.OrdinalIgnoreCase) ?? false))
            .ToList();

        var selectedId = SelectedPlace?.Id;
        Places.Clear();
        foreach (var place in matches)
            Places.Add(place);

        if (selectedId is { } id && !Places.Any(p => p.Id == id))
            SelectedPlace = Places.FirstOrDefault();

        HasResults = Places.Count > 0;
        ResultSummary = string.IsNullOrWhiteSpace(query)
            ? Places.Count == 1 ? "1 place" : $"{Places.Count} places"
            : Places.Count == 1 ? "1 match" : $"{Places.Count} matches";

        if (_allPlaces.Count == 0)
        {
            EmptyTitle = "No places yet";
            EmptyMessage = "Add a town, parish or country to anchor your family's story.";
        }
        else
        {
            EmptyTitle = "No matches";
            EmptyMessage = $"No place matches \"{query}\". Try another spelling or clear the search.";
        }
    }

    partial void OnSelectedPlaceChanged(Place? value)
    {
        RefreshPlaceMedia();
        RefreshWebsiteLinks();
    }

    public IReadOnlyList<LinkedMediaItem> GetMediaLinksFor(int placeId)
        => _mediaLinks.TryGetValue(placeId, out var media)
            ? media
            : Array.Empty<LinkedMediaItem>();

    private void RefreshPlaceMedia()
    {
        var media = SelectedPlace is { } place
            ? GetMediaLinksFor(place.Id)
            : Array.Empty<LinkedMediaItem>();

        PlaceMedia.Clear();
        foreach (var item in media)
            PlaceMedia.Add(item);

        HasPlaceMedia = PlaceMedia.Count > 0;
        PlaceMediaSummary = PlaceMedia.Count switch
        {
            0 => "No linked media",
            1 => "1 item",
            _ => $"{PlaceMedia.Count} items",
        };
    }

    public IReadOnlyList<LinkedWebsite> GetWebsiteLinksFor(int placeId)
        => _websiteLinks.TryGetValue(placeId, out var links)
            ? links
            : Array.Empty<LinkedWebsite>();

    [RelayCommand]
    private Task EditMediaCaptionAsync(LinkedMediaItem? item)
        => item is null
            ? Task.CompletedTask
            : MediaCaptionEditing.EditAsync(
                item.AttachmentId,
                item.Title,
                SelectedPlace?.Name ?? string.Empty,
                item.Caption,
                _repository,
                _dialogs,
                LoadAsync,
                _toasts);

    private void RefreshWebsiteLinks()
    {
        var links = SelectedPlace is { } place
            ? GetWebsiteLinksFor(place.Id)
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
    private void OpenPlaceDetail(Place place)
    {
        if (SelectedPlace is not null)
            PlaceDetailRequested?.Invoke(place, SelectedPlace);
    }

    [RelayCommand]
    private async Task AddPlaceAsync()
    {
        var editor = new PlaceEditorViewModel(null, _allPlaces, geocoding: _geocoding, dialogs: _dialogs);
        if (!await _dialogs.ShowPlaceEditorAsync(editor))
            return;
        await SaveEditorAsync(editor);
    }

    [RelayCommand]
    private async Task EditPlaceAsync()
    {
        if (SelectedPlace is null)
            return;

        var place = _allPlaces.FirstOrDefault(p => p.Id == SelectedPlace.Id) ?? SelectedPlace;
        var editor = new PlaceEditorViewModel(place, _allPlaces, geocoding: _geocoding, dialogs: _dialogs);
        if (!await _dialogs.ShowPlaceEditorAsync(editor))
            return;
        await SaveEditorAsync(editor);
    }

    [RelayCommand]
    private async Task AddPlaceDetailAsync()
    {
        if (SelectedPlace is null)
            return;

        var owner = _allPlaces.FirstOrDefault(place => place.Id == SelectedPlace.Id) ?? SelectedPlace;
        var editor = new PlaceEditorViewModel(null, _allPlaces, owner, _geocoding, _dialogs);
        if (!await _dialogs.ShowPlaceEditorAsync(editor))
            return;

        await SaveEditorAsync(editor, owner.Id);
    }

    public async Task<Place?> EditPlaceDetailAsync(Place place)
    {
        var current = _allPlaces.FirstOrDefault(existing => existing.Id == place.Id);
        if (current is null)
            return null;

        var owner = _allPlaces.FirstOrDefault(existing => existing.Id == current.OwnerPlaceId);
        var editor = new PlaceEditorViewModel(current, _allPlaces, owner, _geocoding, _dialogs);
        if (!await _dialogs.ShowPlaceEditorAsync(editor))
            return null;

        return await SaveEditorAsync(editor, current.OwnerPlaceId);
    }

    public async Task<bool> DeletePlaceDetailAsync(Place place)
    {
        var confirmed = await _dialogs.ConfirmAsync(
            "Delete place detail?",
            $"{place.Name} will be removed from {place.OwnerPlace?.Name ?? "its parent place"}. This cannot be undone.",
            "Delete place detail",
            destructive: true);
        if (!confirmed)
            return false;

        try
        {
            await _repository.DeletePlaceAsync(place.Id);
            SelectedPlace = null;
            await LoadAsync();
            SelectedPlace = Places.FirstOrDefault(candidate => candidate.Id == place.OwnerPlaceId);
            _toasts.Success("Place detail deleted", place.Name);
            _events.NotifyChanged();
            return true;
        }
        catch (Exception ex)
        {
            await _dialogs.ShowErrorAsync("Could not delete place detail", ex.Message);
            return false;
        }
    }

    private async Task<Place?> SaveEditorAsync(PlaceEditorViewModel editor, int? selectOwnerId = null)
    {
        if (!editor.CanSave)
        {
            _toasts.Error("Check this place", editor.ValidationMessage);
            return null;
        }

        try
        {
            Place place;
            if (editor.Id is null)
            {
                place = new Place();
            }
            else
            {
                place = _allPlaces.FirstOrDefault(p => p.Id == editor.Id.Value)
                    ?? new Place { Id = editor.Id.Value };
            }

            editor.ApplyTo(place);
            var duplicateExists = _allPlaces.Any(existing =>
                existing.Id != place.Id &&
                existing.OwnerPlaceId == place.OwnerPlaceId &&
                string.Equals(existing.Name.Trim(), place.Name, StringComparison.OrdinalIgnoreCase));
            if (duplicateExists)
            {
                _toasts.Show("Place already exists", "A place with this name already exists under the same owner. No changes were saved.");
                return null;
            }

            var id = await _repository.SavePlaceAsync(place);

            SelectedPlace = null;
            await LoadAsync();
            var selectedId = selectOwnerId ?? place.OwnerPlaceId ?? id;
            SelectedPlace = Places.FirstOrDefault(p => p.Id == selectedId);
            _toasts.Success(editor.IsNew ? "Place added" : "Place saved", editor.PreviewName);
            _events.NotifyChanged();
            return _allPlaces.FirstOrDefault(existing => existing.Id == id);
        }
        catch (Exception ex)
        {
            await _dialogs.ShowErrorAsync("Could not save place", ex.Message);
            return null;
        }
    }

    [RelayCommand]
    private async Task DeletePlaceAsync()
    {
        if (SelectedPlace is null)
            return;

        var name = SelectedPlace.Name;
        var id = SelectedPlace.Id;
        var confirmed = await _dialogs.ConfirmAsync(
            "Delete place?",
            $"{name} will be removed. Any birth, death or marriage records that point to this place will simply lose the location. This cannot be undone.",
            "Delete place",
            destructive: true);

        if (!confirmed)
            return;

        try
        {
            await _repository.DeletePlaceAsync(id);

            SelectedPlace = null;
            await LoadAsync();
            _toasts.Success("Place deleted", name);
            _events.NotifyChanged();
        }
        catch (Exception ex)
        {
            await _dialogs.ShowErrorAsync("Could not delete place", ex.Message);
        }
    }
}
