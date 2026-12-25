using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using GeneStories.ViewModels;

namespace GeneStories.Views.Dialogs;

public partial class AttachmentCaptionDialog : Window
{
    public AttachmentCaptionDialog()
    {
        InitializeComponent();
        Opened += (_, _) => CaptionBox.Focus();
    }

    private void OnHeaderPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            BeginMoveDrag(e);
    }

    private void OnCaptionKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            Close(true);
            e.Handled = true;
        }
    }

    private void OnSaveClick(object? sender, RoutedEventArgs e) => Close(true);

    private void OnCancelClick(object? sender, RoutedEventArgs e) => Close(false);
}
