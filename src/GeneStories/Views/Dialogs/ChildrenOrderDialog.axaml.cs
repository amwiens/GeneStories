using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using GeneStories.ViewModels;

namespace GeneStories.Views.Dialogs;

public partial class ChildrenOrderDialog : Window
{
    public ChildrenOrderDialog()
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
        if (DataContext is ChildrenOrderEditorViewModel editor && !editor.CanSave)
            return;
        Close(true);
    }

    private void OnCancelClick(object? sender, RoutedEventArgs e) => Close(false);
}
