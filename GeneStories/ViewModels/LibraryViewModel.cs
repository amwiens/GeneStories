using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GeneStories.Data;
using GeneStories.Models;
using GeneStories.Services;
using Microsoft.EntityFrameworkCore;

namespace GeneStories.ViewModels;

public partial class LibraryViewModel : ViewModelBase, IArchivePage
{
    private readonly DatabaseService _database;
    private readonly DialogService _dialogs;
    private readonly ToastService _toasts;
    private readonly ArchiveEvents _events;

    private readonly List<MediaCardViewModel> _allCards = new();
    private List<PersonOption> _personTargets = new() { PersonOption.None };
    private List<FamilyOption> _familyTargets = new() { FamilyOption.None };
    private List<PlaceOption> _placeTargets = new() { PlaceOption.None };
    private int? _selectedMediaId;

    public LibraryViewModel(DatabaseService database, DialogService dialogs, ToastService toasts, ArchiveEvents events)
    {
        _database = database;
        _dialogs = dialogs;
        _toasts = toasts;
        _events = events;
        SelectedFilter = OptionLists.MediaFilters[0];
        SelectedTagFilter = TagFilterOption.All;
    }

    public ObservableCollection<MediaCardViewModel> Cards { get; } = new();
    public IReadOnlyList<MediaFilterOption> FilterOptions => OptionLists.MediaFilters;
    public ObservableCollection<TagFilterOption> TagFilterOptions { get; } = new() { TagFilterOption.All };

    [ObservableProperty]
    public partial string SearchText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial MediaFilterOption SelectedFilter { get; set; }

    [ObservableProperty]
    public partial TagFilterOption SelectedTagFilter { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelection))]
    public partial MediaCardViewModel? SelectedCard { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelection))]
    public partial MediaEditorViewModel? Editor { get; set; }

    [ObservableProperty]
    public partial bool IsLoading { get; set; }

    [ObservableProperty]
    public partial string ResultSummary { get; set; } = "The library is empty";

    [ObservableProperty]
    public partial string EmptyTitle { get; set; } = "Your library is ready";

    [ObservableProperty]
    public partial string EmptyMessage { get; set; } = "Add photographs, letters, recordings and films to bring the archive to life.";

    [ObservableProperty]
    public partial bool HasCards { get; set; }

    [ObservableProperty]
    public partial string SelectedMediaHeader { get; set; } = "Library";

    public bool HasSelection => SelectedCard is not null && Editor is not null;

    public async Task LoadAsync()
    {
        if (!_database.IsOpen)
            return;

        IsLoading = true;
        var restoreId = _selectedMediaId;
        try
        {
            SelectedCard = null;
            Editor = null;
            foreach (var card in _allCards)
                card.Dispose();
            _allCards.Clear();
            Cards.Clear();

            await using var db = _database.CreateContext();

            var people = await db.People.AsNoTracking()
                .OrderBy(person => person.Surname)
                .ThenBy(person => person.GivenName)
                .ToListAsync();

            var families = await db.Families.AsNoTracking()
                .Include(family => family.Partner1)
                .Include(family => family.Partner2)
                .OrderBy(family => family.Id)
                .ToListAsync();

            var places = await db.Places.AsNoTracking().OrderBy(place => place.Name).ToListAsync();

            _personTargets = OptionLists.BuildPersonOptions(people);
            _familyTargets = OptionLists.BuildFamilyOptions(families);
            _placeTargets = OptionLists.BuildPlaceOptions(places);

            var media = await db.MediaItems.AsNoTracking()
                .Include(item => item.Attachments)
                .Include(item => item.Tags)
                .OrderByDescending(item => item.AddedUtc)
                .ToListAsync();

            foreach (var item in media)
            {
                foreach (var attachment in item.Attachments)
                {
                    attachment.TargetLabel = attachment.LinkType switch
                    {
                        MediaLinkType.Person => people.FirstOrDefault(person => person.Id == attachment.TargetId)?.FullName ?? "Missing person",
                        MediaLinkType.Family => families.FirstOrDefault(family => family.Id == attachment.TargetId)?.DisplayName ?? "Missing family",
                        MediaLinkType.Place => places.FirstOrDefault(place => place.Id == attachment.TargetId)?.Name ?? "Missing place",
                        _ => "Unlinked item",
                    };
                }

                _allCards.Add(new MediaCardViewModel(item, SelectCard));
            }

            RebuildTagFilters(media);
            ApplyFilter();

            if (restoreId is { } selectedId)
            {
                var match = _allCards.FirstOrDefault(card => card.Id == selectedId);
                if (match is not null && Cards.Contains(match))
                    SelectedCard = match;
            }

            if (SelectedCard is null && Cards.Count > 0)
                SelectedCard = Cards[0];
        }
        finally
        {
            IsLoading = false;
        }
    }

    partial void OnSearchTextChanged(string value) => ApplyFilter();

    partial void OnSelectedFilterChanged(MediaFilterOption value) => ApplyFilter();

    partial void OnSelectedTagFilterChanged(TagFilterOption value) => ApplyFilter();

    partial void OnSelectedCardChanged(MediaCardViewModel? value)
    {
        foreach (var card in _allCards)
            card.IsSelected = ReferenceEquals(card, value);

        if (value is null)
        {
            _selectedMediaId = null;
            Editor = null;
            return;
        }

        _selectedMediaId = value.Id;
        var editor = new MediaEditorViewModel(value.Item, RemoveAttachmentAsync, TogglePrimaryAttachmentAsync, RemoveTagAsync)
        {
            PersonTargets = _personTargets,
            FamilyTargets = _familyTargets,
            PlaceTargets = _placeTargets,
        };
        editor.SelectedPerson = _personTargets[0];
        editor.SelectedFamily = _familyTargets[0];
        editor.SelectedPlace = _placeTargets[0];
        Editor = editor;
        SelectedMediaHeader = value.Title;
    }

    private void SelectCard(MediaCardViewModel card) => SelectedCard = card;

    private void RebuildTagFilters(IEnumerable<MediaItem> media)
    {
        var selected = SelectedTagFilter?.Tag;
        var tags = media
            .SelectMany(item => item.Tags)
            .Select(tag => tag.Name)
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        TagFilterOptions.Clear();
        TagFilterOptions.Add(TagFilterOption.All);
        foreach (var tag in tags)
            TagFilterOptions.Add(new TagFilterOption(tag, tag));

        SelectedTagFilter = TagFilterOptions.FirstOrDefault(option =>
            string.Equals(option.Tag, selected, StringComparison.OrdinalIgnoreCase)) ?? TagFilterOption.All;
    }

    private void ApplyFilter()
    {
        var query = SearchText.Trim();
        IEnumerable<MediaCardViewModel> matches = _allCards;

        if (SelectedFilter.Type is { } type)
            matches = matches.Where(card => card.Item.Type == type);

        if (SelectedTagFilter?.Tag is { } tag)
            matches = matches.Where(card => card.Item.Tags.Any(item =>
                string.Equals(item.Name, tag, StringComparison.OrdinalIgnoreCase)));

        if (!string.IsNullOrWhiteSpace(query))
        {
            matches = matches.Where(card =>
                card.Title.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                (card.Item.Description?.Contains(query, StringComparison.OrdinalIgnoreCase) ?? false) ||
                card.Item.FileName.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                card.Item.Tags.Any(item =>
                    item.Name.Contains(query, StringComparison.OrdinalIgnoreCase)) ||
                card.Item.Attachments.Any(attachment =>
                    attachment.TargetLabel.Contains(query, StringComparison.OrdinalIgnoreCase)));
        }

        var list = matches.ToList();

        Cards.Clear();
        foreach (var card in list)
            Cards.Add(card);

        HasCards = Cards.Count > 0;

        if (SelectedCard is not null && !list.Contains(SelectedCard))
            SelectedCard = null;

        ResultSummary = list.Count == 1 ? "1 item" : $"{list.Count} items";

        if (_allCards.Count == 0)
        {
            EmptyTitle = "Your library is ready";
            EmptyMessage = "Add photographs, letters, recordings and films to bring the archive to life.";
        }
        else
        {
            EmptyTitle = "No items match";
            EmptyMessage = $"Nothing in the library matches â€œ{query}â€. Try another search or filter.";
        }
    }

    [RelayCommand]
    private async Task AddMediaAsync()
    {
        var editor = new AddMediaDialogViewModel();
        if (!await _dialogs.ShowAddMediaDialogAsync(editor))
            return;

        if (!editor.CanSave || string.IsNullOrWhiteSpace(editor.FilePath))
            return;

        try
        {
            string storedPath;
            try
            {
                // Imports are copied beside the archive so the archive stays portable.
                storedPath = await _database.StoreMediaFileAsync(editor.FilePath);
            }
            catch (Exception ex)
            {
                await _dialogs.ShowErrorAsync("Could not copy file", ex.Message);
                return;
            }

            await using var db = _database.CreateContext();
            var alreadyLinked = await db.MediaItems.AsNoTracking()
                .AnyAsync(item => item.FilePath == storedPath);

            if (alreadyLinked)
            {
                await LoadAsync();
                var existing = _allCards.FirstOrDefault(card =>
                    string.Equals(card.Item.FilePath, storedPath, StringComparison.OrdinalIgnoreCase));
                if (existing is not null)
                    SelectedCard = existing;
                _toasts.Show("Already in your library", "That file is already linked to this archive.");
                return;
            }

            var item = new MediaItem
            {
                Title = editor.Title.Trim(),
                DateText = string.IsNullOrWhiteSpace(editor.DateText) ? null : editor.DateText.Trim(),
                Description = string.IsNullOrWhiteSpace(editor.Description) ? null : editor.Description.Trim(),
                FilePath = storedPath,
                Type = editor.SelectedType.Value,
                Thumbnail = editor.SelectedType.Value == MediaType.Image
                    ? MediaThumbnailService.Create(storedPath)
                    : null,
                AddedUtc = DateTime.UtcNow,
            };
            db.MediaItems.Add(item);
            await db.SaveChangesAsync();

            await LoadAsync();
            SelectedCard = _allCards.FirstOrDefault(card => card.Id == item.Id);
            _toasts.Success("Item added to library", item.Title);
            _events.NotifyChanged();
        }
        catch (Exception ex)
        {
            await _dialogs.ShowErrorAsync("Could not add media", ex.Message);
        }
    }

    [RelayCommand]
    private async Task EditMediaAsync()
    {
        if (Editor is null || SelectedCard is null)
            return;

        var editorVm = new AddMediaDialogViewModel(SelectedCard.Item);
        if (!await _dialogs.ShowAddMediaDialogAsync(editorVm))
            return;

        if (!editorVm.CanSave)
        {
            _toasts.Error("This item needs a title", editorVm.ValidationMessage);
            return;
        }

        try
        {
            await using var db = _database.CreateContext();
            var item = await db.MediaItems.FirstAsync(media => media.Id == Editor.Id);
            editorVm.ApplyTo(item);
            item.Thumbnail = item.Type == MediaType.Image
                ? MediaThumbnailService.Create(item.FilePath)
                : null;
            await db.SaveChangesAsync();

            _selectedMediaId = item.Id;
            await LoadAsync();
            _toasts.Success("Library item saved", item.Title);
            _events.NotifyChanged();
        }
        catch (Exception ex)
        {
            await _dialogs.ShowErrorAsync("Could not save library item", ex.Message);
        }
    }

    [RelayCommand]
    private async Task DeleteAsync()
    {
        if (Editor is null)
            return;

        var title = Editor.Title;
        var confirmed = await _dialogs.ConfirmAsync(
            "Remove from library?",
            $"â€œ{title}â€ will be removed from the library. The original file on disk is not deleted. This cannot be undone.",
            "Remove item",
            destructive: true);

        if (!confirmed)
            return;

        try
        {
            await using var db = _database.CreateContext();
            var item = await db.MediaItems.FirstOrDefaultAsync(media => media.Id == Editor.Id);
            if (item is not null)
            {
                db.MediaItems.Remove(item);
                await db.SaveChangesAsync();
            }

            _selectedMediaId = null;
            SelectedCard = null;
            Editor = null;
            await LoadAsync();
            _toasts.Success("Removed from library", title);
            _events.NotifyChanged();
        }
        catch (Exception ex)
        {
            await _dialogs.ShowErrorAsync("Could not remove library item", ex.Message);
        }
    }

    [RelayCommand]
    private async Task AttachAsync()
    {
        if (Editor is null)
            return;

        if (!Editor.CanAttach)
        {
            _toasts.Error("Choose a record to link", "Select the person, family or place this item belongs to.");
            return;
        }

        var mediaId = Editor.Id;
        try
        {
            await using var db = _database.CreateContext();
            var attachment = new MediaAttachment
            {
                MediaItemId = mediaId,
                IsPrimary = Editor.IsPrimaryAttachment && Editor.IsImage,
                Caption = string.IsNullOrWhiteSpace(Editor.AttachmentCaption) ? null : Editor.AttachmentCaption.Trim(),
            };

            switch (Editor.SelectedAttachmentKind.Key)
            {
                case "person":
                    attachment.LinkType = MediaLinkType.Person;
                    attachment.TargetId = Editor.SelectedPerson.Value!.Id;
                    attachment.TargetLabel = Editor.SelectedPerson.Value!.FullName;
                    break;
                case "family":
                    attachment.LinkType = MediaLinkType.Family;
                    attachment.TargetId = Editor.SelectedFamily.Value!.Id;
                    attachment.TargetLabel = Editor.SelectedFamily.Value!.DisplayName;
                    break;
                case "place":
                    attachment.LinkType = MediaLinkType.Place;
                    attachment.TargetId = Editor.SelectedPlace.Value!.Id;
                    attachment.TargetLabel = Editor.SelectedPlace.Value!.Name;
                    break;
            }

            var duplicate = await db.MediaAttachments.FirstOrDefaultAsync(existing =>
                existing.MediaItemId == mediaId &&
                existing.LinkType == attachment.LinkType &&
                existing.TargetId == attachment.TargetId);

            if (duplicate is not null)
            {
                if (attachment.IsPrimary)
                    await ClearPrimaryAndSetAsync(db, duplicate);
                else
                {
                    _toasts.Show("Already linked", "That record is already attached to this item.");
                    return;
                }

                await db.SaveChangesAsync();
                _selectedMediaId = mediaId;
                await LoadAsync();
                _toasts.Success("Primary link updated");
                return;
            }

            if (attachment.IsPrimary)
            {
                var existingPrimaries = await db.MediaAttachments
                    .Include(existing => existing.MediaItem)
                    .Where(existing => existing.LinkType == attachment.LinkType &&
                                       existing.TargetId == attachment.TargetId &&
                                       existing.IsPrimary)
                    .ToListAsync();

                foreach (var existing in existingPrimaries)
                    existing.IsPrimary = false;
            }

            db.MediaAttachments.Add(attachment);
            await db.SaveChangesAsync();

            _selectedMediaId = mediaId;
            await LoadAsync();
            _toasts.Success("Library item linked");
        }
        catch (Exception ex)
        {
            await _dialogs.ShowErrorAsync("Could not link item", ex.Message);
        }
    }

    [RelayCommand]
    private async Task AddTagAsync()
    {
        if (Editor is null)
            return;

        var name = Editor.NewTag.Trim();
        if (string.IsNullOrWhiteSpace(name))
            return;

        if (name.Length > 80)
            name = name[..80];

        var mediaId = Editor.Id;
        try
        {
            await using var db = _database.CreateContext();
            var existing = await db.MediaTags
                .Where(tag => tag.MediaItemId == mediaId)
                .Select(tag => tag.Name)
                .ToListAsync();

            if (existing.Any(existingName => string.Equals(existingName, name, StringComparison.OrdinalIgnoreCase)))
            {
                _toasts.Show("Tag already added", name);
                return;
            }

            db.MediaTags.Add(new MediaTag { MediaItemId = mediaId, Name = name });
            await db.SaveChangesAsync();

            _selectedMediaId = mediaId;
            await LoadAsync();
            _toasts.Success("Tag added", name);
        }
        catch (Exception ex)
        {
            await _dialogs.ShowErrorAsync("Could not add tag", ex.Message);
        }
    }

    private async Task RemoveTagAsync(TagViewModel tag)
    {
        var mediaId = Editor?.Id;
        try
        {
            await using var db = _database.CreateContext();
            var entity = await db.MediaTags.FirstOrDefaultAsync(existing => existing.Id == tag.Model.Id);
            if (entity is not null)
            {
                db.MediaTags.Remove(entity);
                await db.SaveChangesAsync();
            }

            _selectedMediaId = mediaId;
            await LoadAsync();
            _toasts.Success("Tag removed", tag.Name);
        }
        catch (Exception ex)
        {
            await _dialogs.ShowErrorAsync("Could not remove tag", ex.Message);
        }
    }

    private async Task TogglePrimaryAttachmentAsync(AttachmentViewModel attachment)
    {
        var mediaId = Editor?.Id;
        try
        {
            await using var db = _database.CreateContext();
            var selected = await db.MediaAttachments
                .Include(existing => existing.MediaItem)
                .FirstOrDefaultAsync(existing => existing.Id == attachment.Model.Id);

            if (selected is null)
                return;

            if (selected.MediaItem?.Type != MediaType.Image)
                return;

            if (selected.IsPrimary)
            {
                selected.IsPrimary = false;
            }
            else
            {
                await ClearPrimaryAndSetAsync(db, selected);
            }

            await db.SaveChangesAsync();
            _selectedMediaId = mediaId;
            await LoadAsync();
        }
        catch (Exception ex)
        {
            await _dialogs.ShowErrorAsync("Could not update primary link", ex.Message);
        }
    }

    private static async Task ClearPrimaryAndSetAsync(GenealogyDbContext db, MediaAttachment selected)
    {
        if (selected.MediaItem?.Type != MediaType.Image)
            return;

        var primaries = await db.MediaAttachments
            .Include(existing => existing.MediaItem)
            .Where(existing => existing.LinkType == selected.LinkType &&
                               existing.TargetId == selected.TargetId &&
                               existing.IsPrimary)
            .ToListAsync();

        foreach (var existing in primaries)
            existing.IsPrimary = false;

        selected.IsPrimary = true;
    }

    private async Task RemoveAttachmentAsync(AttachmentViewModel attachment)
    {
        if (Editor is null)
            return;

        var mediaId = Editor.Id;
        try
        {
            await using var db = _database.CreateContext();
            var entity = await db.MediaAttachments.FirstOrDefaultAsync(item => item.Id == attachment.Model.Id);
            if (entity is not null)
            {
                db.MediaAttachments.Remove(entity);
                await db.SaveChangesAsync();
            }

            _selectedMediaId = mediaId;
            await LoadAsync();
            _toasts.Success("Link removed");
        }
        catch (Exception ex)
        {
            await _dialogs.ShowErrorAsync("Could not remove link", ex.Message);
        }
    }

    [RelayCommand]
    private async Task OpenFileAsync()
    {
        if (Editor is null)
            return;

        await OpenPathAsync(Editor.FilePath, "The linked file could not be opened", "It may have been moved or deleted.");
    }

    [RelayCommand]
    private async Task RevealFileAsync()
    {
        if (Editor is null)
            return;

        var path = Editor.FilePath;
        if (!File.Exists(path))
        {
            _toasts.Error("File not found", path);
            return;
        }

        try
        {
            if (OperatingSystem.IsWindows())
            {
                Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{path}\"") { UseShellExecute = true });
            }
            else
            {
                var directory = Path.GetDirectoryName(path);
                if (!string.IsNullOrWhiteSpace(directory))
                    Process.Start(new ProcessStartInfo(directory) { UseShellExecute = true });
            }
            await Task.CompletedTask;
        }
        catch (Exception ex)
        {
            await _dialogs.ShowErrorAsync("Could not show the file", ex.Message);
        }
    }

    [RelayCommand]
    private async Task CloseEditor()
    {
        SelectedCard = null;
        await Task.CompletedTask;
    }

    private async Task OpenPathAsync(string path, string title, string detail)
    {
        if (!File.Exists(path))
        {
            _toasts.Error("File not found", detail);
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
            await Task.CompletedTask;
        }
        catch (Exception ex)
        {
            await _dialogs.ShowErrorAsync(title, ex.Message);
        }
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


