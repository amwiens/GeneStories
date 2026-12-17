using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using GeneStories.ViewModels;
using GeneStories.Views.Controls;

namespace GeneStories.Views;

public partial class PlacesView : UserControl
{
    private PlacesViewModel? _viewModel;

    public PlacesView()
    {
        InitializeComponent();
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        if (_viewModel is not null)
            _viewModel.PropertyChanged -= OnViewModelPropertyChanged;

        _viewModel = DataContext as PlacesViewModel;

        if (_viewModel is not null)
            _viewModel.PropertyChanged += OnViewModelPropertyChanged;

        UpdateMap();
        base.OnDataContextChanged(e);
    }

    private void OnViewModelPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(PlacesViewModel.SelectedPlace) || e.PropertyName == nameof(PlacesViewModel.IsLoading))
            UpdateMap();
    }

    private void UpdateMap()
    {
        var place = _viewModel?.SelectedPlace;
        var points = new List<PlaceMapPoint>();

        if (place is null)
        {
            PlaceMapBuilder.Update(PlaceMap, points, fitToPoints: true);
            return;
        }

        if (place.HasCoordinates)
            points.Add(new PlaceMapPoint(place.Latitude!.Value, place.Longitude!.Value, place.Name, true));

        foreach (var detail in place.Details.Where(d => d.HasCoordinates))
            points.Add(new PlaceMapPoint(detail.Latitude!.Value, detail.Longitude!.Value, detail.Name, false));

        PlaceMapBuilder.Update(PlaceMap, points, fitToPoints: true);
    }
}
