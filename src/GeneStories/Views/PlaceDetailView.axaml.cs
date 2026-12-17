using System;
using System.Collections.Generic;
using Avalonia.Controls;
using GeneStories.ViewModels;
using GeneStories.Views.Controls;

namespace GeneStories.Views;

public partial class PlaceDetailView : UserControl
{
    private PlaceDetailViewModel? _viewModel;

    public PlaceDetailView()
    {
        InitializeComponent();
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        if (_viewModel is not null)
            _viewModel.PropertyChanged -= OnViewModelPropertyChanged;

        _viewModel = DataContext as PlaceDetailViewModel;

        if (_viewModel is not null)
            _viewModel.PropertyChanged += OnViewModelPropertyChanged;

        UpdateMap();
        base.OnDataContextChanged(e);
    }

    private void OnViewModelPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(PlaceDetailViewModel.Place))
            UpdateMap();
    }

    private void UpdateMap()
    {
        var place = _viewModel?.Place;
        var points = new List<PlaceMapPoint>();
        if (place is { HasCoordinates: true })
            points.Add(new PlaceMapPoint(place.Latitude!.Value, place.Longitude!.Value, place.Name, true));

        PlaceMapBuilder.Update(PlaceDetailMap, points, fitToPoints: false);
    }
}
