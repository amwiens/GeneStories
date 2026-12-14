using Avalonia.Controls;

namespace GeneStories.Views;

public partial class PeopleView : UserControl
{
    public PeopleView()
    {
        InitializeComponent();
    }

    private void OnSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (sender is ListBox listBox && listBox.SelectedItem is { } selected)
            listBox.ScrollIntoView(selected);
    }
}
