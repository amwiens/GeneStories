using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
namespace GeneStories.Views.Dialogs;

public partial class ConfirmDialog : Window
{
    public ConfirmDialog()
    {
        InitializeComponent();
    }

    public ConfirmDialog(
        string title,
        string message,
        string confirmText,
        string cancelText,
        bool destructive,
        bool showCancel)
        : this()
    {
        TitleText.Text = title;
        MessageText.Text = message;
        ConfirmButton.Content = confirmText;
        CancelButton.Content = cancelText;
        CancelButton.IsVisible = showCancel;

        if (destructive)
        {
            if (this.FindResource("GsDangerSoftBrush") is IBrush soft)
                IconShell.Background = soft;
            if (this.FindResource("GsDangerBrush") is IBrush danger)
                DialogIcon.Stroke = danger;

            ConfirmButton.Classes.Add("danger-filled");
            HintText.IsVisible = true;
        }
    }

    private void OnHeaderPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            BeginMoveDrag(e);
    }

    private void OnConfirmClick(object? sender, RoutedEventArgs e) => Close(true);

    private void OnCancelClick(object? sender, RoutedEventArgs e) => Close(false);

    private void OnCloseClick(object? sender, RoutedEventArgs e) => Close(false);
}
