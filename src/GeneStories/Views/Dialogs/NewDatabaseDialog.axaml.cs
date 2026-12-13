using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using GeneStories.Services;

namespace GeneStories.Views.Dialogs;

public partial class NewDatabaseDialog : Window
{
    public NewDatabaseDialog()
    {
        InitializeComponent();
        Opened += (_, _) => NameBox.Focus();
    }

    private void OnHeaderPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            BeginMoveDrag(e);
    }

    private void OnCreateClick(object? sender, RoutedEventArgs e) => Submit();

    private void OnCancelClick(object? sender, RoutedEventArgs e) => Close(null);

    private void OnWindowKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            Close(null);
            e.Handled = true;
        }
        else if (e.Key == Key.Enter)
        {
            Submit();
            e.Handled = true;
        }
    }

    private void Submit()
    {
        var name = NameBox.Text?.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            ValidationText.IsVisible = true;
            NameBox.Focus();
            return;
        }

        Close(new NewArchiveRequest(name, SampleCheck.IsChecked == true));
    }
}
