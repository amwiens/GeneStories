using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Media;
using GeneStories.Services;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GeneStories.Domain;

namespace GeneStories.ViewModels;

public sealed partial class AttachmentViewModel : ObservableObject
{
    private readonly Func<AttachmentViewModel, Task> _remove;
    private readonly Func<AttachmentViewModel, Task> _togglePrimary;
    private readonly Func<AttachmentViewModel, Task> _editCaption;

    public AttachmentViewModel(
        MediaAttachment attachment,
        Func<AttachmentViewModel, Task> remove,
        Func<AttachmentViewModel, Task> togglePrimary,
        Func<AttachmentViewModel, Task> editCaption)
    {
        Model = attachment;
        _remove = remove;
        _togglePrimary = togglePrimary;
        _editCaption = editCaption;
    }

    public MediaAttachment Model { get; }
    public string TargetLabel => Model.TargetLabel;
    public string TargetKind => Model.TargetKind;
    public string Caption => Model.Caption?.Trim() ?? string.Empty;
    public bool HasCaption => Caption.Length > 0;
    public string TargetInitial => TargetLabel.Length == 0 ? "?" : TargetLabel.Trim()[0].ToString().ToUpperInvariant();
    public bool IsPrimary => Model.IsPrimary;
    public string PrimaryLabel => Model.IsPrimary ? "Primary" : "Make primary";

    [RelayCommand]
    private Task RemoveAsync() => _remove(this);

    [RelayCommand]
    private Task TogglePrimaryAsync() => _togglePrimary(this);

    [RelayCommand]
    private Task EditCaptionAsync() => _editCaption(this);
}

public sealed partial class TagViewModel : ObservableObject
{
    private readonly Func<TagViewModel, Task> _remove;

    public TagViewModel(MediaTag tag, Func<TagViewModel, Task> remove)
    {
        Model = tag;
        _remove = remove;
    }

    public MediaTag Model { get; }
    public string Name => Model.Name;

    [RelayCommand]
    private Task RemoveAsync() => _remove(this);
}

public sealed partial class MediaEditorViewModel : ObservableObject
{
    public MediaEditorViewModel(
        MediaItem item,
        Func<AttachmentViewModel, Task> removeAttachment,
        Func<AttachmentViewModel, Task> togglePrimaryAttachment,
        Func<AttachmentViewModel, Task> editAttachmentCaption,
        Func<TagViewModel, Task> removeTag,
        IReadOnlyList<string>? tagSuggestions = null)
    {
        Id = item.Id;
        Title = item.Title;
        Description = item.Description ?? string.Empty;
        Content = item.Content ?? string.Empty;
        DateText = item.DateText ?? string.Empty;
        SelectedType = OptionLists.MediaTypeFor(item.Type);
        FilePath = item.FilePath;
        FileName = item.FileName;
        ExtensionLabel = item.ExtensionLabel;
        FileExists = item.FileExists;
        AddedLabel = item.AddedUtc.ToLocalTime().ToString("d MMM yyyy");
        Attachments = new ObservableCollection<AttachmentViewModel>(
            item.Attachments.Select(attachment =>
                new AttachmentViewModel(attachment, removeAttachment, togglePrimaryAttachment, editAttachmentCaption)));
        Tags = new ObservableCollection<TagViewModel>(
            item.Tags
                .OrderBy(tag => tag.Name, StringComparer.OrdinalIgnoreCase)
                .Select(tag => new TagViewModel(tag, removeTag)));
        TagSuggestions = tagSuggestions ?? Array.Empty<string>();
        SelectedAttachmentKind = OptionLists.AttachmentKinds[0];
        SelectedPerson = PersonOption.None;
        SelectedFamily = FamilyOption.None;
        SelectedPlace = PlaceOption.None;
    }

    public int Id { get; }
    public string FilePath { get; }
    public string FileName { get; }
    public string ExtensionLabel { get; }
    public bool FileExists { get; }
    public string AddedLabel { get; }
    public IReadOnlyList<MediaTypeOption> TypeOptions => OptionLists.MediaTypes;
    public IReadOnlyList<AttachmentKindOption> AttachmentKinds => OptionLists.AttachmentKinds;
    public ObservableCollection<AttachmentViewModel> Attachments { get; }
    public ObservableCollection<TagViewModel> Tags { get; }
    public IReadOnlyList<string> TagSuggestions { get; }
    public bool HasTags => Tags.Count > 0;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanSave))]
    [NotifyPropertyChangedFor(nameof(ValidationMessage))]
    public partial string Title { get; set; }

    [ObservableProperty]
    public partial string Description { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasContent))]
    public partial string Content { get; set; } = string.Empty;

    public bool HasContent => !string.IsNullOrWhiteSpace(Content);

    [ObservableProperty]
    public partial string DateText { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TypeLabel))]
    [NotifyPropertyChangedFor(nameof(IsImage))]
    public partial MediaTypeOption SelectedType { get; set; }

    public bool IsImage => SelectedType.Value == MediaType.Image;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowPersonTarget))]
    [NotifyPropertyChangedFor(nameof(ShowFamilyTarget))]
    [NotifyPropertyChangedFor(nameof(ShowPlaceTarget))]
    [NotifyPropertyChangedFor(nameof(ShowPlaceDetailTarget))]
    [NotifyPropertyChangedFor(nameof(CanAttach))]
    public partial AttachmentKindOption SelectedAttachmentKind { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanAttach))]
    public partial PersonOption SelectedPerson { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanAttach))]
    public partial FamilyOption SelectedFamily { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanAttach))]
    public partial PlaceOption SelectedPlace { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanAttach))]
    public partial PlaceOption SelectedPlaceDetail { get; set; } = PlaceOption.None;

    [ObservableProperty]
    public partial string AttachmentCaption { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanAddTag))]
    public partial string NewTag { get; set; } = string.Empty;

    public bool CanAddTag => !string.IsNullOrWhiteSpace(NewTag);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanAttach))]
    public partial bool IsPrimaryAttachment { get; set; }

    public List<PersonOption> PersonTargets { get; set; } = new() { PersonOption.None };
    public List<FamilyOption> FamilyTargets { get; set; } = new() { FamilyOption.None };
    public List<PlaceOption> PlaceTargets { get; set; } = new() { PlaceOption.None };
    public List<PlaceOption> PlaceDetailTargets { get; set; } = new() { PlaceOption.None };

    public bool ShowPersonTarget => SelectedAttachmentKind?.Key == "person";
    public bool ShowFamilyTarget => SelectedAttachmentKind?.Key == "family";
    public bool ShowPlaceTarget => SelectedAttachmentKind?.Key == "place";
    public bool ShowPlaceDetailTarget => SelectedAttachmentKind?.Key == "placeDetail";

    public bool CanAttach => SelectedAttachmentKind?.Key switch
    {
        "person" => SelectedPerson.Value is not null,
        "family" => SelectedFamily.Value is not null,
        "place" => SelectedPlace.Value is not null,
        "placeDetail" => SelectedPlaceDetail.Value is not null,
        _ => false,
    };

    public bool CanSave => !string.IsNullOrWhiteSpace(Title);
    public string TypeLabel => SelectedType.Label;
    public string ValidationMessage => CanSave ? string.Empty : "Add a title before saving this item.";

    public void ApplyTo(MediaItem item)
    {
        item.Title = Title.Trim();
        item.Description = string.IsNullOrWhiteSpace(Description) ? null : Description.Trim();
        item.Content = string.IsNullOrWhiteSpace(Content) ? null : Content.Trim();
        item.Type = SelectedType.Value;
    }

    public string AttachmentSummary => Attachments.Count switch
    {
        0 => "Not linked to anyone yet",
        1 => "Linked to 1 record",
        _ => $"Linked to {Attachments.Count} records",
    };
}

public sealed partial class MediaCardViewModel : ObservableObject, IDisposable
{
    private readonly Action<MediaCardViewModel> _select;

    public MediaCardViewModel(MediaItem item, Action<MediaCardViewModel> select)
    {
        Item = item;
        _select = select;

        if (item.Thumbnail is { Length: > 0 })
            Thumbnail = MediaThumbnailService.Load(item.Thumbnail);
    }

    public MediaItem Item { get; }
    public int Id => Item.Id;
    public string Title => Item.Title;
    public string FileName => Item.FileName;
    public string TypeLabel => Item.TypeLabel;
    public string ExtensionLabel => Item.ExtensionLabel;
    public string DateLabel => string.IsNullOrWhiteSpace(Item.DateText) ? "No date" : Item.DateText.Trim();
    public bool FileExists => Item.FileExists;
    public Bitmap? Thumbnail { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasViewerImage))]
    public partial Bitmap? ViewerImage { get; private set; }

    public bool HasThumbnail => Thumbnail is not null;
    public bool HasViewerImage => ViewerImage is not null;
    public bool IsImage => Item.Type == MediaType.Image;

    public Geometry TypeIcon => Item.Type switch
    {
        MediaType.Image => Icons.Camera,
        MediaType.Document => Icons.FileText,
        MediaType.Audio => Icons.Music,
        MediaType.Video => Icons.Video,
        _ => Icons.FileText,
    };

    public string FileSizeLabel
    {
        get
        {
            try
            {
                if (!FileExists) return "File missing";
                var length = new FileInfo(Item.FilePath).Length;
                return length < 1024 * 1024
                    ? $"{length / 1024.0:0} KB"
                    : $"{length / (1024.0 * 1024.0):0.0} MB";
            }
            catch
            {
                return "File missing";
            }
        }
    }

    public string AttachmentLabel => Item.Attachments.Count switch
    {
        0 => "Unlinked",
        1 => "1 link",
        _ => $"{Item.Attachments.Count} links",
    };

    public IReadOnlyList<string> TagNames => Item.Tags
        .Select(tag => tag.Name)
        .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
        .ToList();

    public bool HasTags => Item.Tags.Count > 0;

    public string TagSummary => string.Join(" · ", TagNames);

    [ObservableProperty]
    public partial bool IsSelected { get; set; }

    [RelayCommand]
    private void Select() => _select(this);

    public void LoadViewerImage()
    {
        if (!IsImage || !FileExists || ViewerImage is not null)
            return;

        try
        {
            ViewerImage = new Bitmap(Item.FilePath);
        }
        catch (Exception)
        {
            ViewerImage = null;
        }
    }

    public void ClearViewerImage()
    {
        ViewerImage?.Dispose();
        ViewerImage = null;
    }

    public void Dispose()
    {
        ClearViewerImage();
        Thumbnail?.Dispose();
    }
}

