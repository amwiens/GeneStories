using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using GeneStories.ViewModels;

namespace GeneStories.Views.Dialogs;

public partial class FactTypeEditorDialog : Window
{
    public FactTypeEditorDialog()
    {
        InitializeComponent();
    }

    private void OnHeaderPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            BeginMoveDrag(e);
    }

    private void OnSaveClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is FactTypeEditorViewModel editor && !editor.CanSave)
            return;
        Close(true);
    }

    private void OnCancelClick(object? sender, RoutedEventArgs e) => Close(false);
}
