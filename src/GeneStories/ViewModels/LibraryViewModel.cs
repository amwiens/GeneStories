using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GeneStories.Application.Abstractions;
using GeneStories.Application.Models;
using GeneStories.Domain;
using GeneStories.Services;

namespace GeneStories.ViewModels;

public partial class LibraryViewModel : ViewModelBase, IArchivePage
{
    private readonly IArchiveService _archive;
    private readonly IArchiveRepository _repository;
    private readonly IThumbnailService _thumbnails;
    private readonly IWebsiteMetadataService _websiteMetadata;
    private readonly IImageTextExtractor _imageTextExtractor;
    private readonly IUrlLauncher _urlLauncher;
    private readonly DialogService _dialogs;
    private readonly ToastService _toasts;
    private readonly ArchiveEvents _events;

    private readonly List<MediaCardViewModel> _allCards = new();
    private readonly List<WebsiteCardViewModel> _allWebsiteCards = new();
    private List<PersonOption> _personTargets = new() { PersonOption.None };
    private List<FamilyOption> _familyTargets = new() { FamilyOption.None };
    private List<PlaceOption> _placeTargets = new() { PlaceOption.None };
    private List<PlaceOption> _placeDetailTargets = new() { PlaceOption.None };
    private List<MediaOption> _mediaTargets = new() { MediaOption.None };
    private Dictionary<int, IReadOnlyList<LinkedWebsite>> _mediaWebsiteLinks = new();
    private IReadOnlyList<string> _tagSuggestions = Array.Empty<string>();
    private int? _selectedMediaId;
    private int? _selectedWebsiteId;
    private bool _isDetailsOpen;

    public LibraryViewModel(
        IArchiveService archive,
        IArchiveRepository repository,
        IThumbnailService thumbnails,
        IWebsiteMetadataService websiteMetadata,
        IImageTextExtractor imageTextExtractor,
        IUrlLauncher urlLauncher,
        DialogService dialogs,
        ToastService toasts,
        ArchiveEvents events)
    {
        _archive = archive;
        _repository = repository;
        _thumbnails = thumbnails;
        _websiteMetadata = websiteMetadata;
        _imageTextExtractor = imageTextExtractor;
        _urlLauncher = urlLauncher;
        _dialogs = dialogs;
        _toasts = toasts;
        _events = events;
        SelectedFilter = OptionLists.MediaFilters[0];
        SelectedSort = OptionLists.MediaSorts[0];
        SelectedTagFilter = TagFilterOption.All;
    }

    public ObservableCollection<MediaCardViewModel> Cards { get; } = new();
    public ObservableCollection<WebsiteCardViewModel> WebsiteCards { get; } = new();
    public IReadOnlyList<MediaFilterOption> FilterOptions => OptionLists.MediaFilters;
    public IReadOnlyList<MediaSortOption> SortOptions => OptionLists.MediaSorts;
    public event Action? DetailsRequested;
    public event Action? DetailsClosed;
    public event Action<bool>? WebsiteDetailsRequested;
    public event Action? WebsiteDetailsClosed;
    public ObservableCollection<TagFilterOption> TagFilterOptions { get; } = new() { TagFilterOption.All };

    [ObservableProperty]
    public partial string SearchText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial MediaFilterOption SelectedFilter { get; set; }

    [ObservableProperty]
    public partial MediaSortOption SelectedSort { get; set; }

    [ObservableProperty]
    public partial TagFilterOption SelectedTagFilter { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelection))]
    public partial MediaCardViewModel? SelectedCard { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelection))]
    public partial MediaEditorViewModel? Editor { get; set; }

    [ObservableProperty]
    public partial WebsiteEditorViewModel? WebsiteEditor { get; set; }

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
    public partial bool HasWebsites { get; set; }

    [ObservableProperty]
    public partial string SelectedMediaHeader { get; set; } = "Library";

    public ObservableCollection<LinkedWebsiteViewModel> WebsiteLinks { get; } = new();

    [ObservableProperty]
    public partial bool HasWebsiteLinks { get; set; }

    [ObservableProperty]
    public partial string WebsiteLinkSummary { get; set; } = "No websites";

    public bool HasSelection => SelectedCard is not null && Editor is not null;

    public async Task LoadAsync()
    {
        if (!_archive.IsOpen)
            return;

        IsLoading = true;
        var restoreId = _selectedMediaId;
        try
        {
            SelectedCard = null;
            Editor = null;
            WebsiteEditor = null;
            foreach (var card in _allCards)
                card.Dispose();
            _allCards.Clear();
            Cards.Clear();
            _allWebsiteCards.Clear();
            WebsiteCards.Clear();

            var data = await _repository.GetLibraryAsync();

            _personTargets = OptionLists.BuildPersonOptions(data.People);
            _familyTargets = OptionLists.BuildFamilyOptions(data.Families);
            _placeTargets = OptionLists.BuildPlaceOptions(data.Places);
            _placeDetailTargets = OptionLists.BuildPlaceDetailOptions(data.Places);
            _mediaTargets = OptionLists.BuildMediaOptions(data.Media);
            _mediaWebsiteLinks = new Dictionary<int, IReadOnlyList<LinkedWebsite>>(data.MediaWebsiteLinks);

            foreach (var item in data.Media)
                _allCards.Add(new MediaCardViewModel(item, SelectCard));

            foreach (var website in data.Websites)
            {
                var card = new WebsiteCardViewModel(website, OpenWebsiteCard);
                _allWebsiteCards.Add(card);
            }

            foreach (var card in _allWebsiteCards
                         .Where(card => card.Website.OwnerSiteId is null)
                         .OrderBy(card => card.DisplayName, StringComparer.OrdinalIgnoreCase)
                         .ThenBy(card => card.Website.Url, StringComparer.OrdinalIgnoreCase))
            {
                WebsiteCards.Add(card);
            }
            HasWebsites = WebsiteCards.Count > 0;

            _tagSuggestions = data.Media
                .SelectMany(item => item.Tags)
                .Select(tag => tag.Name.Trim())
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
                .ToList();

            RebuildTagFilters(data.Media);
            ApplyFilter();

            if (restoreId is { } selectedId)
            {
                var match = _allCards.FirstOrDefault(card => card.Id == selectedId);
                if (match is not null && Cards.Contains(match))
                    SelectedCard = match;
            }

            if (SelectedCard is null && Cards.Count > 0)
                SelectedCard = Cards[0];

            RefreshWebsiteLinks();
        }
        finally
        {
            IsLoading = false;
        }
    }

    partial void OnSearchTextChanged(string value) => ApplyFilter();

    partial void OnSelectedFilterChanged(MediaFilterOption value) => ApplyFilter();

    partial void OnSelectedSortChanged(MediaSortOption value) => ApplyFilter();

    partial void OnSelectedTagFilterChanged(TagFilterOption value) => ApplyFilter();

    partial void OnSelectedCardChanged(MediaCardViewModel? value)
    {
        foreach (var card in _allCards)
            card.IsSelected = ReferenceEquals(card, value);

        if (value is null)
        {
            _selectedMediaId = null;
            Editor = null;
            RefreshWebsiteLinks();
            return;
        }

        _selectedMediaId = value.Id;
        if (_isDetailsOpen)
            value.LoadViewerImage();

        var editor = new MediaEditorViewModel(value.Item, RemoveAttachmentAsync, TogglePrimaryAttachmentAsync, RemoveTagAsync, _tagSuggestions)
        {
            PersonTargets = _personTargets,
            FamilyTargets = _familyTargets,
            PlaceTargets = _placeTargets,
            PlaceDetailTargets = _placeDetailTargets,
        };
        editor.SelectedPerson = _personTargets[0];
        editor.SelectedFamily = _familyTargets[0];
        editor.SelectedPlace = _placeTargets[0];
        Editor = editor;
        SelectedMediaHeader = value.Title;
        RefreshWebsiteLinks();
    }

    private void SelectCard(MediaCardViewModel card) => SelectedCard = card;

    [RelayCommand]
    private void OpenDetails(MediaCardViewModel? card)
    {
        if (card is null || !Cards.Contains(card))
            return;

        _isDetailsOpen = true;
        SelectedCard = card;
        card.LoadViewerImage();
        DetailsRequested?.Invoke();
    }

    public void CloseDetails()
    {
        _isDetailsOpen = false;
        SelectedCard?.ClearViewerImage();
    }

    [RelayCommand]
    private async Task AddWebsiteAsync()
    {
        OpenWebsiteRecord(new Website());
        if (await _dialogs.ShowWebsiteEditorAsync(this))
            await SaveWebsiteAsync();
        else
            CloseWebsiteDetails();
    }

    [RelayCommand]
    private async Task AddSubPageAsync()
    {
        if (WebsiteEditor is null || WebsiteEditor.IsNew)
            return;

        var ownerId = WebsiteEditor.Id;
        OpenWebsiteRecord(new Website
        {
            OwnerSiteId = ownerId,
            OwnerSite = WebsiteEditor.Website,
        });

        if (await _dialogs.ShowWebsiteEditorAsync(this))
            await SaveWebsiteAsync();
        else
            OpenWebsiteById(ownerId);
    }

    [RelayCommand]
    private async Task EditWebsiteDetailsAsync()
    {
        if (WebsiteEditor is null)
            return;

        if (await _dialogs.ShowWebsiteEditorAsync(this))
            await SaveWebsiteAsync();
        else
            WebsiteEditor.ResetDetails();
    }

    private void OpenWebsiteCard(WebsiteCardViewModel card) => OpenWebsiteRecord(card.Website);

    public void OpenWebsiteById(int websiteId)
    {
        var card = _allWebsiteCards.FirstOrDefault(item => item.Id == websiteId);
        if (card is not null)
            OpenWebsiteRecord(card.Website);
    }

    private void OpenWebsiteRecord(Website website)
    {
        var editor = new WebsiteEditorViewModel(website, OpenWebsiteSubPageAsync, RemoveWebsiteAttachmentAsync, OpenWebsiteCard)
        {
            PersonTargets = _personTargets,
            FamilyTargets = _familyTargets,
            PlaceTargets = _placeTargets,
            PlaceDetailTargets = _placeDetailTargets,
            MediaTargets = _mediaTargets,
        };
        WebsiteEditor = editor;
        _selectedWebsiteId = website.Id;
        WebsiteDetailsRequested?.Invoke(website.OwnerSiteId.HasValue);
    }

    private Task OpenWebsiteSubPageAsync(WebsiteCardViewModel card)
    {
        OpenWebsiteRecord(card.Website);
        return Task.CompletedTask;
    }

    public void CloseWebsiteDetails()
    {
        WebsiteEditor = null;
        WebsiteDetailsClosed?.Invoke();
    }

    [RelayCommand]
    private async Task LookupWebsiteNameAsync()
    {
        if (WebsiteEditor is null)
            return;

        var url = WebsiteEditor.Url.Trim();
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            await _dialogs.ShowErrorAsync("Website URL is invalid", "Enter a complete web address starting with http:// or https:// before looking up its details.");
            return;
        }

        try
        {
            var metadata = await _websiteMetadata.GetPageMetadataAsync(uri);
            WebsiteEditor.Name = metadata.Title;
            if (!string.IsNullOrWhiteSpace(metadata.Content))
                WebsiteEditor.Content = metadata.Content;
            _toasts.Success("Website details found", WebsiteEditor.Name);
        }
        catch (Exception ex)
        {
            await _dialogs.ShowErrorAsync("Could not look up website details", ex.Message);
        }
    }

    [RelayCommand]
    private async Task SaveWebsiteAsync()
    {
        if (WebsiteEditor is null)
            return;

        var editor = WebsiteEditor;
        var url = editor.Url.Trim();
        var name = editor.Name.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            await _dialogs.ShowErrorAsync("Website name is required", "Enter a name or look it up from the page title.");
            return;
        }
        if (name.Length > 300 || url.Length > 2048 || editor.PostDate.Length > 100)
        {
            await _dialogs.ShowErrorAsync("Website details are too long", "The name must be 300 characters or fewer, the URL 2048 characters or fewer, and the post date 100 characters or fewer.");
            return;
        }
        if (!Uri.TryCreate(url, UriKind.Absolute, out var parsed) ||
            (parsed.Scheme != Uri.UriSchemeHttp && parsed.Scheme != Uri.UriSchemeHttps))
        {
            await _dialogs.ShowErrorAsync("Website URL is invalid", "Enter a complete web address starting with http:// or https://.");
            return;
        }

        try
        {
            if (await _repository.WebsiteUrlExistsAsync(url, editor.IsNew ? null : editor.Id))
            {
                await _dialogs.ShowErrorAsync("Website already exists", "That URL is already saved in this archive.");
                return;
            }

            var website = new Website
            {
                Id = editor.Id,
                Url = url,
                Name = name,
                PostDate = string.IsNullOrWhiteSpace(editor.PostDate) ? null : editor.PostDate.Trim(),
                Content = string.IsNullOrWhiteSpace(editor.Content) ? null : editor.Content.Trim(),
                OwnerSiteId = editor.Website.OwnerSiteId,
            };
            var id = editor.IsNew
                ? await _repository.AddWebsiteAsync(website)
                : await SaveExistingWebsiteAsync(website);

            await LoadAsync();
            OpenWebsiteById(id);
            _toasts.Success("Website saved", url);
            _events.NotifyChanged();
        }
        catch (Exception ex)
        {
            await _dialogs.ShowErrorAsync("Could not save website", ex.Message);
            WebsiteEditor?.ResetDetails();
        }
    }

    private async Task<int> SaveExistingWebsiteAsync(Website website)
    {
        await _repository.UpdateWebsiteAsync(website);
        return website.Id;
    }

    [RelayCommand]
    private async Task DeleteWebsiteAsync()
    {
        if (WebsiteEditor is null || WebsiteEditor.IsNew)
            return;

        var website = WebsiteEditor.Website;
        var parentId = website.OwnerSiteId;
        if (!await _dialogs.ConfirmAsync("Remove website?", $"“{website.Url}” will be removed from the library.", "Remove website", destructive: true))
            return;

        try
        {
            await _repository.DeleteWebsiteAsync(website.Id);
            await LoadAsync();
            if (parentId is { } ownerId)
                OpenWebsiteById(ownerId);
            else
                CloseWebsiteDetails();
            _toasts.Success("Website removed", website.Url);
            _events.NotifyChanged();
        }
        catch (Exception ex)
        {
            await _dialogs.ShowErrorAsync("Could not remove website", ex.Message);
        }
    }

    [RelayCommand]
    private async Task AttachWebsiteAsync()
    {
        var editor = WebsiteEditor;
        if (editor is null || editor.IsNew)
            return;
        if (!editor.CanAttach)
        {
            _toasts.Error("Choose a record to link", "Select the record this website belongs to.");
            return;
        }

        var attachment = new WebsiteAttachment
        {
            WebsiteId = editor.Id,
            Caption = string.IsNullOrWhiteSpace(editor.AttachmentCaption) ? null : editor.AttachmentCaption.Trim(),
        };
        switch (editor.SelectedAttachmentKind.Key)
        {
            case "person":
                attachment.LinkType = MediaLinkType.Person;
                attachment.TargetId = editor.SelectedPerson.Value!.Id;
                break;
            case "family":
                attachment.LinkType = MediaLinkType.Family;
                attachment.TargetId = editor.SelectedFamily.Value!.Id;
                break;
            case "place":
                attachment.LinkType = MediaLinkType.Place;
                attachment.TargetId = editor.SelectedPlace.Value!.Id;
                break;
            case "placeDetail":
                attachment.LinkType = MediaLinkType.Place;
                attachment.TargetId = editor.SelectedPlaceDetail.Value!.Id;
                break;
            case "media":
                attachment.LinkType = MediaLinkType.Media;
                attachment.TargetId = editor.SelectedMedia.Value!.Id;
                break;
        }

        try
        {
            var id = editor.Id;
            if (!await _repository.AddWebsiteAttachmentAsync(attachment))
            {
                await LoadAsync();
                OpenWebsiteById(id);
                _toasts.Show("Already linked", "That record is already attached to this page. The links have been refreshed.");
                return;
            }
            await LoadAsync();
            OpenWebsiteById(id);
            _toasts.Success("Website linked");
        }
        catch (Exception ex)
        {
            await _dialogs.ShowErrorAsync("Could not link website", ex.Message);
        }
    }

    private async Task RemoveWebsiteAttachmentAsync(WebsiteAttachmentViewModel attachment)
    {
        if (WebsiteEditor is null)
            return;
        var id = WebsiteEditor.Id;
        try
        {
            await _repository.RemoveWebsiteAttachmentAsync(attachment.Attachment.Id);
            await LoadAsync();
            OpenWebsiteById(id);
            _toasts.Success("Website link removed");
        }
        catch (Exception ex)
        {
            await _dialogs.ShowErrorAsync("Could not remove website link", ex.Message);
        }
    }

    [RelayCommand]
    private async Task OpenWebsiteUrlAsync()
    {
        if (WebsiteEditor is null)
            return;
        try
        {
            await _urlLauncher.OpenAsync(WebsiteEditor.Url);
        }
        catch (Exception ex)
        {
            await _dialogs.ShowErrorAsync("Could not open website", ex.Message);
        }
    }

    private void RefreshWebsiteLinks()
    {
        var links = SelectedCard is { } card && _mediaWebsiteLinks.TryGetValue(card.Id, out var websites)
            ? websites
            : Array.Empty<LinkedWebsite>();

        WebsiteLinks.Clear();
        foreach (var link in links)
            WebsiteLinks.Add(new LinkedWebsiteViewModel(link, OpenWebsiteLinkAsync));

        HasWebsiteLinks = WebsiteLinks.Count > 0;
        WebsiteLinkSummary = WebsiteLinks.Count switch
        {
            0 => "No websites",
            1 => "1 website",
            _ => $"{WebsiteLinks.Count} websites",
        };
    }

    private async Task OpenWebsiteLinkAsync(LinkedWebsiteViewModel link)
    {
        try
        {
            await _urlLauncher.OpenAsync(link.Url);
        }
        catch (Exception ex)
        {
            await _dialogs.ShowErrorAsync("Could not open website", ex.Message);
        }
    }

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
                (card.Item.Content?.Contains(query, StringComparison.OrdinalIgnoreCase) ?? false) ||
                card.Item.FileName.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                card.Item.Tags.Any(item =>
                    item.Name.Contains(query, StringComparison.OrdinalIgnoreCase)) ||
                card.Item.Attachments.Any(attachment =>
                    attachment.TargetLabel.Contains(query, StringComparison.OrdinalIgnoreCase)));
        }

        matches = (SelectedSort?.Key ?? "title") switch
        {
            "date" => matches
                .OrderBy(card => GetDateSortBucket(card.Item.DateText))
                .ThenBy(card => GetDateSortValue(card.Item.DateText))
                .ThenBy(card => card.Title, StringComparer.OrdinalIgnoreCase),
            "type" => matches
                .OrderBy(card => card.Item.Type.ToString(), StringComparer.OrdinalIgnoreCase)
                .ThenBy(card => card.Title, StringComparer.OrdinalIgnoreCase),
            _ => matches
                .OrderBy(card => card.Title, StringComparer.OrdinalIgnoreCase)
                .ThenBy(card => GetDateSortBucket(card.Item.DateText))
                .ThenBy(card => GetDateSortValue(card.Item.DateText)),
        };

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
            EmptyMessage = $"Nothing in the library matches \u201c{query}\u201d. Try another search or filter.";
        }
    }

    private static int GetDateSortBucket(string? dateText)
    {
        if (string.IsNullOrWhiteSpace(dateText))
            return 2; // no date last
        return DateTime.TryParse(dateText, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out _)
            || DateTime.TryParse(dateText, CultureInfo.CurrentCulture, DateTimeStyles.AllowWhiteSpaces, out _)
            ? 0 // parseable dates first
            : 1; // unparseable but present after parseable
    }

    private static DateTime GetDateSortValue(string? dateText)
    {
        if (string.IsNullOrWhiteSpace(dateText))
            return DateTime.MaxValue;
        if (DateTime.TryParse(dateText, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out var invariant))
            return invariant.Date;
        if (DateTime.TryParse(dateText, CultureInfo.CurrentCulture, DateTimeStyles.AllowWhiteSpaces, out var current))
            return current.Date;
        return DateTime.MaxValue;
    }

    [RelayCommand]
    private async Task AddMediaAsync()
    {
        var editor = new AddMediaDialogViewModel(imageTextExtractor: _imageTextExtractor);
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
                storedPath = await _archive.StoreMediaFileAsync(editor.FilePath);
            }
            catch (Exception ex)
            {
                await _dialogs.ShowErrorAsync("Could not copy file", ex.Message);
                return;
            }

            if (await _repository.MediaPathExistsAsync(storedPath))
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
                Content = string.IsNullOrWhiteSpace(editor.Content) ? null : editor.Content.Trim(),
                FilePath = storedPath,
                Type = editor.SelectedType.Value,
                Thumbnail = ShouldCreateThumbnail(editor.SelectedType.Value, storedPath)
                    ? _thumbnails.Create(storedPath)
                    : null,
                AddedUtc = DateTime.UtcNow,
            };

            var id = await _repository.AddMediaAsync(item);

            await LoadAsync();
            SelectedCard = _allCards.FirstOrDefault(card => card.Id == id);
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

        var editorVm = new AddMediaDialogViewModel(SelectedCard.Item, _imageTextExtractor);
        if (!await _dialogs.ShowAddMediaDialogAsync(editorVm))
            return;

        if (!editorVm.CanSave)
        {
            _toasts.Error("This item needs a title", editorVm.ValidationMessage);
            return;
        }

        try
        {
            var item = SelectedCard.Item;
            editorVm.ApplyTo(item);
            item.Thumbnail = ShouldCreateThumbnail(item.Type, item.FilePath)
                ? _thumbnails.Create(item.FilePath)
                : null;
            await _repository.UpdateMediaAsync(item);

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
            $"\u201c{title}\u201d will be removed from the library. The original file on disk is not deleted. This cannot be undone.",
            "Remove item",
            destructive: true);

        if (!confirmed)
            return;

        try
        {
            await _repository.DeleteMediaAsync(Editor.Id);

            _selectedMediaId = null;
            CloseDetails();
            SelectedCard = null;
            Editor = null;
            DetailsClosed?.Invoke();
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
                case "placeDetail":
                    attachment.LinkType = MediaLinkType.Place;
                    attachment.TargetId = Editor.SelectedPlaceDetail.Value!.Id;
                    attachment.TargetLabel = Editor.SelectedPlaceDetail.Value!.Name;
                    break;
            }

            var result = await _repository.AddAttachmentAsync(attachment);

            if (result == AttachmentAddResult.AlreadyLinked)
            {
                _toasts.Show("Already linked", "That record is already attached to this item.");
                return;
            }

            _selectedMediaId = mediaId;
            await LoadAsync();
            if (result == AttachmentAddResult.PrimaryUpdated)
                _toasts.Success("Primary link updated");
            else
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

        if (Editor.Tags.Any(tag => string.Equals(tag.Name, name, StringComparison.OrdinalIgnoreCase)))
        {
            _toasts.Show("Tag already added", name);
            return;
        }

        var mediaId = Editor.Id;
        try
        {
            await _repository.AddTagAsync(mediaId, name);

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
            await _repository.RemoveTagAsync(tag.Model.Id);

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
            await _repository.TogglePrimaryAttachmentAsync(attachment.Model.Id);

            _selectedMediaId = mediaId;
            await LoadAsync();
        }
        catch (Exception ex)
        {
            await _dialogs.ShowErrorAsync("Could not update primary link", ex.Message);
        }
    }

    private async Task RemoveAttachmentAsync(AttachmentViewModel attachment)
    {
        if (Editor is null)
            return;

        var mediaId = Editor.Id;
        try
        {
            await _repository.RemoveAttachmentAsync(attachment.Model.Id);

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

    private static bool ShouldCreateThumbnail(MediaType type, string? filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            return false;

        return type == MediaType.Image
            || string.Equals(Path.GetExtension(filePath), ".pdf", StringComparison.OrdinalIgnoreCase);
    }
}
