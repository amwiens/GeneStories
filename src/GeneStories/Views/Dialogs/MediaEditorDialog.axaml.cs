using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using GeneStories.ViewModels;

namespace GeneStories.Views.Dialogs;

public partial class MediaEditorDialog : Window
{
    public MediaEditorDialog()
    {
        InitializeComponent();
    }

    private void OnHeaderPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            BeginMoveDrag(e);
    }

    private async void OnChooseFileClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not AddMediaDialogViewModel vm)
            return;

        var images = new FilePickerFileType("Photographs") { Patterns = new[] { "*.jpg", "*.jpeg", "*.png", "*.gif", "*.bmp", "*.webp", "*.tif", "*.tiff" } };
        var documents = new FilePickerFileType("Documents") { Patterns = new[] { "*.pdf", "*.txt", "*.md", "*.doc", "*.docx", "*.rtf", "*.xls", "*.xlsx", "*.csv" } };
        var audio = new FilePickerFileType("Audio") { Patterns = new[] { "*.mp3", "*.wav", "*.m4a", "*.flac", "*.ogg" } };
        var video = new FilePickerFileType("Video") { Patterns = new[] { "*.mp4", "*.mov", "*.avi", "*.webm", "*.mkv", "*.m4v" } };

        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Choose a file to add",
            AllowMultiple = false,
            FileTypeFilter = new[] { images, documents, audio, video, FilePickerFileTypes.All },
        });

        var path = files.Count == 0 ? null : files[0].TryGetLocalPath();
        if (!string.IsNullOrWhiteSpace(path))
            vm.SetFile(path);
    }

    private void OnAddClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is AddMediaDialogViewModel vm && !vm.CanSave)
            return;
        Close(true);
    }

    private void OnCancelClick(object? sender, RoutedEventArgs e) => Close(false);
}
