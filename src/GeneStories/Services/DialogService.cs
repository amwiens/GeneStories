using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using GeneStories.Application.Abstractions;
using GeneStories.Application.Models;
using GeneStories.Domain;
using GeneStories.ViewModels;
using GeneStories.Views.Dialogs;

namespace GeneStories.Services;

public sealed record NewArchiveRequest(string Name, bool SeedSample);

public sealed class DialogService
{
    private Window? _owner;

    public void Attach(Window owner) => _owner = owner;

    private Window Owner => _owner
        ?? throw new InvalidOperationException("The dialog service has not been attached to a window.");

    private static readonly FilePickerFileType SqliteFileType = new("SQLite archive")
    {
        Patterns = new[] { "*.db", "*.sqlite", "*.sqlite3" },
        MimeTypes = new[] { "application/x-sqlite3", "application/vnd.sqlite3" },
    };

    public async Task<string?> PickArchiveToOpenAsync()
    {
        var files = await Owner.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Open a GeneStories archive",
            AllowMultiple = false,
            FileTypeFilter = new[] { SqliteFileType, FilePickerFileTypes.All },
        });

        return files.Count == 0 ? null : files[0].TryGetLocalPath();
    }

    public async Task<string?> PickNewArchivePathAsync(string suggestedName)
    {
        var file = await Owner.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Choose where to save your new archive",
            SuggestedFileName = suggestedName,
            DefaultExtension = "db",
            FileTypeChoices = new[] { SqliteFileType },
            ShowOverwritePrompt = true,
        });

        return file?.TryGetLocalPath();
    }

    public async Task<string?> PickBackupPathAsync(string archiveName)
    {
        var file = await Owner.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Save an archive backup",
            SuggestedFileName = $"{archiveName} backup {DateTime.Now:yyyy-MM-dd}.db",
            DefaultExtension = "db",
            FileTypeChoices = new[] { SqliteFileType },
            ShowOverwritePrompt = true,
        });

        return file?.TryGetLocalPath();
    }

    public async Task<IReadOnlyList<string>> PickMediaFilesAsync()
    {
        var images = new FilePickerFileType("Photographs")
        {
            Patterns = new[] { "*.jpg", "*.jpeg", "*.png", "*.gif", "*.bmp", "*.webp", "*.tif", "*.tiff" },
        };
        var documents = new FilePickerFileType("Documents")
        {
            Patterns = new[] { "*.pdf", "*.txt", "*.md", "*.doc", "*.docx", "*.rtf", "*.xls", "*.xlsx", "*.csv" },
        };
        var audio = new FilePickerFileType("Audio")
        {
            Patterns = new[] { "*.mp3", "*.wav", "*.m4a", "*.flac", "*.ogg" },
        };
        var video = new FilePickerFileType("Video")
        {
            Patterns = new[] { "*.mp4", "*.mov", "*.avi", "*.webm", "*.mkv", "*.m4v" },
        };

        var files = await Owner.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Add items to the library",
            AllowMultiple = true,
            FileTypeFilter = new[] { images, documents, audio, video, FilePickerFileTypes.All },
        });

        return files
            .Select(file => file.TryGetLocalPath())
            .Where(path => !string.IsNullOrWhiteSpace(path))
            .Select(path => path!)
            .ToList();
    }

    public async Task<NewArchiveRequest?> ShowNewArchiveDialogAsync()
    {
        var dialog = new NewDatabaseDialog();
        return await dialog.ShowDialog<NewArchiveRequest?>(Owner);
    }

    public async Task<bool> ShowPersonEditorAsync(PersonEditorViewModel editor)
    {
        var dialog = new PersonEditorDialog { DataContext = editor };
        return await dialog.ShowDialog<bool>(Owner);
    }

    public async Task<bool> ShowPlaceEditorAsync(PlaceEditorViewModel editor)
    {
        var dialog = new PlaceEditorDialog { DataContext = editor };
        return await dialog.ShowDialog<bool>(Owner);
    }

    /// <summary>
    /// Shows the place editor and returns the saved place, or null if cancelled.
    /// </summary>
    public async Task<Place?> CreatePlaceAsync(
        IArchiveRepository repository,
        IReadOnlyList<Place> places,
        Place? ownerPlace = null,
        IGeocodingService? geocoding = null)
    {
        var editor = new PlaceEditorViewModel(null, places, ownerPlace, geocoding, this);
        if (!await ShowPlaceEditorAsync(editor))
            return null;

        var place = new Place();
        editor.ApplyTo(place);
        place.Id = await repository.SavePlaceAsync(place);
        return place;
    }

    public async Task<bool> ShowFamilyEditorAsync(FamilyEditorViewModel editor)
    {
        var dialog = new FamilyEditorDialog { DataContext = editor };
        return await dialog.ShowDialog<bool>(Owner);
    }

    public async Task<bool> ShowFactTypeEditorAsync(FactTypeEditorViewModel editor)
    {
        var dialog = new FactTypeEditorDialog { DataContext = editor };
        return await dialog.ShowDialog<bool>(Owner);
    }

    public async Task<bool> ShowEventEditorAsync(EventEditorViewModel editor)
    {
        var dialog = new EventEditorDialog { DataContext = editor };
        return await dialog.ShowDialog<bool>(Owner);
    }

    public async Task<bool> ShowChildrenOrderDialogAsync(ChildrenOrderEditorViewModel editor)
    {
        var dialog = new ChildrenOrderDialog { DataContext = editor };
        return await dialog.ShowDialog<bool>(Owner);
    }

    public async Task<bool> ShowAddMediaDialogAsync(AddMediaDialogViewModel editor)
    {
        var dialog = new MediaEditorDialog { DataContext = editor };
        return await dialog.ShowDialog<bool>(Owner);
    }

    public async Task<bool> ShowWebsiteEditorAsync(LibraryViewModel library)
    {
        var dialog = new WebsiteEditorDialog { DataContext = library };
        return await dialog.ShowDialog<bool>(Owner);
    }

    /// <summary>
    /// Shows the caption editor for a media link. Returns null when cancelled,
    /// or the edited caption (empty to clear it) when saved.
    /// </summary>
    public async Task<string?> ShowAttachmentCaptionEditorAsync(
        string heading,
        string subheading,
        string? caption)
    {
        var editor = new AttachmentCaptionEditorViewModel(heading, subheading, caption);
        var dialog = new AttachmentCaptionDialog { DataContext = editor };
        return await dialog.ShowDialog<bool>(Owner)
            ? editor.Caption
            : null;
    }

    public async Task<bool> ConfirmAsync(
        string title,
        string message,
        string confirmText = "Confirm",
        string cancelText = "Cancel",
        bool destructive = false)
    {
        var dialog = new ConfirmDialog(title, message, confirmText, cancelText, destructive, showCancel: true);
        return await dialog.ShowDialog<bool>(Owner);
    }

    public async Task ShowErrorAsync(string title, string message)
    {
        var dialog = new ConfirmDialog(title, message, "Close", string.Empty, destructive: false, showCancel: false);
        await dialog.ShowDialog<bool>(Owner);
    }

    public async Task<GeocodeLocation?> PickGeocodeResultAsync(string query, IReadOnlyList<GeocodeLocation> results)
    {
        var dialog = new GeocodePickerDialog(query, results);
        return await dialog.ShowDialog<GeocodeLocation?>(Owner);
    }

    public async Task ShowInfoAsync(string title, string message)
    {
        var dialog = new ConfirmDialog(title, message, "Continue", string.Empty, destructive: false, showCancel: false);
        await dialog.ShowDialog<bool>(Owner);
    }
}
