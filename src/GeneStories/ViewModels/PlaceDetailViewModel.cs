using System;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GeneStories.Domain;

namespace GeneStories.ViewModels;

public partial class PlaceDetailViewModel : ViewModelBase
{
    private readonly Action _goBack;
    private readonly Func<Place, Task<Place?>> _editPlace;
    private readonly Func<Place, Task<bool>> _deletePlace;

    public PlaceDetailViewModel(
        Action goBack,
        Func<Place, Task<Place?>> editPlace,
        Func<Place, Task<bool>> deletePlace)
    {
        _goBack = goBack;
        _editPlace = editPlace;
        _deletePlace = deletePlace;
    }

    [ObservableProperty]
    public partial Place? Place { get; set; }

    [ObservableProperty]
    public partial string OwnerName { get; set; } = string.Empty;

    public void Show(Place place, Place owner)
    {
        Place = place;
        OwnerName = owner.Name;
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
            Place = updatedPlace;
    }

    [RelayCommand]
    private async Task DeleteAsync()
    {
        if (Place is { } place && await _deletePlace(place))
            _goBack();
    }
}
