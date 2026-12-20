using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GeneStories.Application.Abstractions;
using GeneStories.Domain;

namespace GeneStories.ViewModels;

public partial class AddMediaDialogViewModel : ObservableObject
{
    private readonly IImageTextExtractor? _imageTextExtractor;

    public AddMediaDialogViewModel(MediaItem? item = null, IImageTextExtractor? imageTextExtractor = null)
    {
        _imageTextExtractor = imageTextExtractor;
        IsEditing = item is not null;
        if (item is null)
            return;

        FilePath = item.FilePath;
        Title = item.Title;
        DateText = item.DateText ?? string.Empty;
        Description = item.Description ?? string.Empty;
        Content = item.Content ?? string.Empty;
        SelectedType = OptionLists.MediaTypeFor(item.Type);
        ExtensionLabel = item.ExtensionLabel;
    }

    public IReadOnlyList<MediaTypeOption> TypeOptions => OptionLists.MediaTypes;
    public bool IsEditing { get; }
    public string DialogTitle => IsEditing ? "Edit library item" : "Add to library";
    public string ActionLabel => IsEditing ? "Save item" : "Add to library";
    public string ExtensionLabel { get; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanSave))]
    [NotifyPropertyChangedFor(nameof(ValidationMessage))]
    [NotifyPropertyChangedFor(nameof(HasFile))]
    [NotifyPropertyChangedFor(nameof(FileName))]
    [NotifyPropertyChangedFor(nameof(IsPdf))]
    [NotifyPropertyChangedFor(nameof(CanOcr))]
    [NotifyCanExecuteChangedFor(nameof(OcrImageCommand))]
    public partial string? FilePath { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanSave))]
    [NotifyPropertyChangedFor(nameof(ValidationMessage))]
    public partial string Title { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string DateText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Description { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Content { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsImage))]
    [NotifyPropertyChangedFor(nameof(CanOcr))]
    [NotifyPropertyChangedFor(nameof(OcrButtonLabel))]
    [NotifyCanExecuteChangedFor(nameof(OcrImageCommand))]
    public partial MediaTypeOption SelectedType { get; set; } = OptionLists.MediaTypes[0];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanOcr))]
    [NotifyPropertyChangedFor(nameof(OcrButtonLabel))]
    [NotifyCanExecuteChangedFor(nameof(OcrImageCommand))]
    public partial bool IsOcrBusy { get; set; }

    [ObservableProperty]
    public partial string OcrStatus { get; set; } = string.Empty;

    public bool HasFile => !string.IsNullOrWhiteSpace(FilePath);
    public bool IsImage => SelectedType.Value == MediaType.Image;
    public bool IsPdf => HasFile && string.Equals(Path.GetExtension(FilePath), ".pdf", StringComparison.OrdinalIgnoreCase);
    public bool CanOcr => HasFile && (IsImage || IsPdf) && !IsOcrBusy && _imageTextExtractor is not null;
    public string OcrButtonLabel => IsOcrBusy ? "Reading text..." : IsPdf ? "Read text from PDF" : "Read text from image";
    public string FileName => string.IsNullOrWhiteSpace(FilePath) ? "No file selected" : Path.GetFileName(FilePath);
    public bool CanSave => HasFile && !string.IsNullOrWhiteSpace(Title);
    public string ValidationMessage
    {
        get
        {
            if (!HasFile) return IsEditing ? "The library item has no file." : "Choose a file to add to the library.";
            if (string.IsNullOrWhiteSpace(Title)) return "Add a title before saving this item.";
            return string.Empty;
        }
    }

    [RelayCommand(CanExecute = nameof(CanOcr))]
    private async Task OcrImageAsync()
    {
        if (_imageTextExtractor is null || string.IsNullOrWhiteSpace(FilePath))
            return;

        try
        {
            IsOcrBusy = true;
            OcrStatus = IsPdf ? "Reading text from the PDF..." : "Reading text from the image...";

            var text = await _imageTextExtractor.ExtractTextAsync(FilePath);
            if (string.IsNullOrWhiteSpace(text))
            {
                OcrStatus = IsPdf ? "No text was found in this PDF." : "No text was found in this image.";
                return;
            }

            Content = string.IsNullOrWhiteSpace(Content)
                ? text
                : Content.TrimEnd() + Environment.NewLine + Environment.NewLine + text;

            OcrStatus = "Text added to the content.";
        }
        catch (Exception ex)
        {
            OcrStatus = $"Could not read text: {ex.Message}";
        }
        finally
        {
            IsOcrBusy = false;
        }
    }

    public void ApplyTo(MediaItem item)
    {
        item.Title = Title.Trim();
        item.DateText = string.IsNullOrWhiteSpace(DateText) ? null : DateText.Trim();
        item.Description = string.IsNullOrWhiteSpace(Description) ? null : Description.Trim();
        item.Content = string.IsNullOrWhiteSpace(Content) ? null : Content.Trim();
        item.Type = SelectedType.Value;
    }

    public void SetFile(string path)
    {
        FilePath = path;
        if (string.IsNullOrWhiteSpace(Title))
            Title = Path.GetFileNameWithoutExtension(path);
        SelectedType = OptionLists.MediaTypeFor(InferType(path));
        OcrStatus = string.Empty;
    }

    private static MediaType InferType(string path)
    {
        var extension = Path.GetExtension(path).ToLowerInvariant();
        return extension switch
        {
            ".jpg" or ".jpeg" or ".png" or ".gif" or ".bmp" or ".webp" or ".tif" or ".tiff" => MediaType.Image,
            ".pdf" or ".txt" or ".md" or ".doc" or ".docx" or ".rtf" or ".xls" or ".xlsx" or ".csv" => MediaType.Document,
            ".mp3" or ".wav" or ".m4a" or ".flac" or ".ogg" => MediaType.Audio,
            ".mp4" or ".mov" or ".avi" or ".webm" or ".mkv" or ".m4v" => MediaType.Video,
            _ => MediaType.Other,
        };
    }
}
