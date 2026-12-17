using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using GeneStories.Application.Models;

namespace GeneStories.Views.Dialogs;

public partial class GeocodePickerDialog : Window
{
    public GeocodePickerDialog()
    {
        InitializeComponent();
    }

    public GeocodePickerDialog(string query, IReadOnlyList<GeocodeLocation> results)
        : this()
    {
        MessageText.Text = $"Multiple locations matched \"{query}\". Choose the correct coordinates.";
        ResultsList.ItemsSource = results;
        ResultsList.SelectedItem = results.FirstOrDefault();
    }

    private void OnHeaderPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            BeginMoveDrag(e);
    }

    private void OnUseClick(object? sender, RoutedEventArgs e)
    {
        if (ResultsList.SelectedItem is GeocodeLocation selected)
            Close(selected);
    }

    private void OnCancelClick(object? sender, RoutedEventArgs e) => Close(null);

    private void OnResultsDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (ResultsList.SelectedItem is GeocodeLocation selected)
            Close(selected);
    }
}
