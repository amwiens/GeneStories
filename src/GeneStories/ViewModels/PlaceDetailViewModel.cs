using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GeneStories.Application.Models;
using GeneStories.Domain;

namespace GeneStories.ViewModels;

public partial class PlaceDetailViewModel : ViewModelBase
{
    private readonly Action _goBack;
    private readonly Func<Place, Task<Place?>> _editPlace;
    private readonly Func<Place, Task<bool>> _deletePlace;
    private readonly Func<int, IReadOnlyList<LinkedMediaItem>> _getPlaceMedia;

    public PlaceDetailViewModel(
        Action goBack,
        Func<Place, Task<Place?>> editPlace,
        Func<Place, Task<bool>> deletePlace,
        Func<int, IReadOnlyList<LinkedMediaItem>> getPlaceMedia)
    {
        _goBack = goBack;
        _editPlace = editPlace;
        _deletePlace = deletePlace;
        _getPlaceMedia = getPlaceMedia;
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

    public void Show(Place place, Place owner)
    {
        Place = place;
        OwnerName = owner.Name;
        RefreshPlaceMedia();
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
        }
    }

    [RelayCommand]
    private async Task DeleteAsync()
    {
        if (Place is { } place && await _deletePlace(place))
            _goBack();
    }
}
