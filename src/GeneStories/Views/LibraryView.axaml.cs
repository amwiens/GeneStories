using Avalonia.Controls;
using Avalonia.Input;
using GeneStories.ViewModels;

namespace GeneStories.Views;

public partial class LibraryView : UserControl
{
    public LibraryView()
    {
        InitializeComponent();
    }

    private void OnCardDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (sender is Button { DataContext: MediaCardViewModel card } && DataContext is LibraryViewModel library)
            library.OpenDetailsCommand.Execute(card);
    }
}
