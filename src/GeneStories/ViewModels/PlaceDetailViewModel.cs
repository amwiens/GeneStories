using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GeneStories.Application.Abstractions;
using GeneStories.Application.Models;
using GeneStories.Domain;
using GeneStories.Services;

namespace GeneStories.ViewModels;

public partial class PlaceDetailViewModel : ViewModelBase
{
    private readonly Action _goBack;
    private readonly Func<Place, Task<Place?>> _editPlace;
    private readonly Func<Place, Task<bool>> _deletePlace;
    private readonly Func<int, IReadOnlyList<LinkedMediaItem>> _getPlaceMedia;
    private readonly Func<int, IReadOnlyList<LinkedWebsite>> _getPlaceWebsites;
    private readonly IUrlLauncher _urlLauncher;
    private readonly DialogService _dialogs;
    private readonly IArchiveRepository? _repository;
    private readonly Func<Task>? _refreshPlaces;

    public PlaceDetailViewModel(
        Action goBack,
        Func<Place, Task<Place?>> editPlace,
        Func<Place, Task<bool>> deletePlace,
        Func<int, IReadOnlyList<LinkedMediaItem>> getPlaceMedia,
        Func<int, IReadOnlyList<LinkedWebsite>> getPlaceWebsites,
        IUrlLauncher urlLauncher,
        DialogService dialogs,
        IArchiveRepository? repository = null,
        Func<Task>? refreshPlaces = null)
    {
        _goBack = goBack;
        _editPlace = editPlace;
        _deletePlace = deletePlace;
        _getPlaceMedia = getPlaceMedia;
        _getPlaceWebsites = getPlaceWebsites;
        _urlLauncher = urlLauncher;
        _dialogs = dialogs;
        _repository = repository;
        _refreshPlaces = refreshPlaces;
    }

    [ObservableProperty]
    public partial Place? Place { get; set; }

    [ObservableProperty]
    public partial string OwnerName { get; set; } = string.Empty;

    public ObservableCollection<LinkedMediaItem> PlaceMedia { get; } = new();

    [ObservableProperty]
    public partial bool HasPlaceMedia { get; set; }

    [ObservableProperty]
    public partial string PlaceMediaSummary { get; set; } = "No linked media";

    public ObservableCollection<LinkedWebsiteViewModel> WebsiteLinks { get; } = new();

    [ObservableProperty]
    public partial bool HasWebsiteLinks { get; set; }

    [ObservableProperty]
    public partial string WebsiteLinkSummary { get; set; } = "No websites";

    public void Show(Place place, Place owner)
    {
        Place = place;
        OwnerName = owner.Name;
        RefreshPlaceMedia();
        RefreshWebsiteLinks();
    }

    private void RefreshPlaceMedia()
    {
        var media = Place is { } place
            ? _getPlaceMedia(place.Id)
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

    [RelayCommand]
    private Task EditMediaCaptionAsync(LinkedMediaItem? item)
    {
        if (item is null || _repository is null)
            return Task.CompletedTask;

        return MediaCaptionEditing.EditAsync(
            item.AttachmentId,
            item.Title,
            Place?.Name ?? string.Empty,
            item.Caption,
            _repository,
            _dialogs,
            async () =>
            {
                if (_refreshPlaces is not null)
                    await _refreshPlaces();
                RefreshPlaceMedia();
            });
    }

    private void RefreshWebsiteLinks()
    {
        var links = Place is { } place
            ? _getPlaceWebsites(place.Id)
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
    private void GoBack() => _goBack();

    [RelayCommand]
    private async Task EditAsync()
    {
        if (Place is not { } place)
            return;

        var updatedPlace = await _editPlace(place);
        if (updatedPlace is not null)
        {
            Place = updatedPlace;
            RefreshPlaceMedia();
            RefreshWebsiteLinks();
        }
    }

    [RelayCommand]
    private async Task DeleteAsync()
    {
        if (Place is { } place && await _deletePlace(place))
            _goBack();
    }
}
