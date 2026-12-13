using System;
using System.Collections.Generic;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using GeneStories.Domain;

namespace GeneStories.ViewModels;

public partial class AddMediaDialogViewModel : ObservableObject
{
    public AddMediaDialogViewModel(MediaItem? item = null)
    {
        IsEditing = item is not null;
        if (item is null)
            return;

        FilePath = item.FilePath;
        Title = item.Title;
        DateText = item.DateText ?? string.Empty;
        Description = item.Description ?? string.Empty;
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
    public partial MediaTypeOption SelectedType { get; set; } = OptionLists.MediaTypes[0];

    public bool HasFile => !string.IsNullOrWhiteSpace(FilePath);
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

    public void ApplyTo(MediaItem item)
    {
        item.Title = Title.Trim();
        item.DateText = string.IsNullOrWhiteSpace(DateText) ? null : DateText.Trim();
        item.Description = string.IsNullOrWhiteSpace(Description) ? null : Description.Trim();
        item.Type = SelectedType.Value;
    }

    public void SetFile(string path)
    {
        FilePath = path;
        if (string.IsNullOrWhiteSpace(Title))
            Title = Path.GetFileNameWithoutExtension(path);
        SelectedType = OptionLists.MediaTypeFor(InferType(path));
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
