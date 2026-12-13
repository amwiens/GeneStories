using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Avalonia.Media.Imaging;
using GeneStories.Data;
using GeneStories.Models;
using GeneStories.Services;
using Microsoft.EntityFrameworkCore;

namespace GeneStories.ViewModels;

public partial class FamiliesViewModel : ViewModelBase, IArchivePage
{
    private readonly DatabaseService _database;
    private readonly DialogService _dialogs;
    private readonly ToastService _toasts;
    private readonly ArchiveEvents _events;

    private List<Family> _allFamilies = new();
    private Dictionary<int, byte[]> _primaryThumbnails = new();
    private List<Person> _people = new();
    private List<Place> _places = new();

    public FamiliesViewModel(DatabaseService database, DialogService dialogs, ToastService toasts, ArchiveEvents events)
    {
        _database = database;
        _dialogs = dialogs;
        _toasts = toasts;
        _events = events;
    }

    public ObservableCollection<Family> Families { get; } = new();

    [ObservableProperty]
    public partial string SearchText { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelection))]
    public partial Family? SelectedFamily { get; set; }

    [ObservableProperty]
    public partial bool IsLoading { get; set; }

    [ObservableProperty]
    public partial string ResultSummary { get; set; } = "No families yet";

    [ObservableProperty]
    public partial string EmptyTitle { get; set; } = "No families yet";

    [ObservableProperty]
    public partial string EmptyMessage { get; set; } = "Create a family to connect partners and record their children.";

    [ObservableProperty]
    public partial bool HasResults { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasPrimaryMediaThumbnail))]
    public partial Bitmap? PrimaryMediaThumbnail { get; set; }

    public bool HasPrimaryMediaThumbnail => PrimaryMediaThumbnail is not null;

    public bool HasSelection => SelectedFamily is not null;

    public async Task LoadAsync()
    {
        if (!_database.IsOpen)
            return;

        IsLoading = true;
        var selectedId = SelectedFamily?.Id;
        try
        {
            await using var db = _database.CreateContext();
            _places = await db.Places.AsNoTracking().OrderBy(place => place.Name).ToListAsync();
            _people = await db.People.AsNoTracking().OrderBy(person => person.Surname).ThenBy(person => person.GivenName).ToListAsync();
            _allFamilies = await db.Families.AsNoTracking()
                .Include(family => family.Partner1)
                .Include(family => family.Partner2)
                .Include(family => family.MarriagePlace)
                .Include(family => family.Children)
                    .ThenInclude(child => child.Child)
                .OrderBy(family => family.Id)
                .ToListAsync();

            var primaryLinks = await db.MediaAttachments.AsNoTracking()
                .Include(link => link.MediaItem)
                .Where(link => link.LinkType == MediaLinkType.Family && link.IsPrimary)
                .ToListAsync();
            _primaryThumbnails = primaryLinks
                .Where(link => link.MediaItem?.Type == MediaType.Image && link.MediaItem.Thumbnail is not null)
                .GroupBy(link => link.TargetId)
                .ToDictionary(group => group.Key, group => group.First().MediaItem!.Thumbnail!);

            var partnerPrimaryLinks = await db.MediaAttachments.AsNoTracking()
                .Include(link => link.MediaItem)
                .Where(link => link.LinkType == MediaLinkType.Person && link.IsPrimary)
                .ToListAsync();
            var partnerThumbnails = partnerPrimaryLinks
                .Where(link => link.MediaItem?.Type == MediaType.Image && link.MediaItem.Thumbnail is not null)
                .GroupBy(link => link.TargetId)
                .ToDictionary(group => group.Key, group => group.First().MediaItem!.Thumbnail!);

            foreach (var family in _allFamilies)
            {
                family.PrimaryMediaThumbnail = _primaryThumbnails.TryGetValue(family.Id, out var thumbnail)
                    ? MediaThumbnailService.Load(thumbnail)
                    : null;

                if (family.Partner1 is not null)
                    family.Partner1.PrimaryMediaThumbnail = partnerThumbnails.TryGetValue(family.Partner1.Id, out var partner1Thumbnail)
                        ? MediaThumbnailService.Load(partner1Thumbnail)
                        : null;

                if (family.Partner2 is not null)
                    family.Partner2.PrimaryMediaThumbnail = partnerThumbnails.TryGetValue(family.Partner2.Id, out var partner2Thumbnail)
                        ? MediaThumbnailService.Load(partner2Thumbnail)
                        : null;

                foreach (var childLink in family.Children)
                {
                    if (childLink.Child is null)
                        continue;

                    childLink.Child.PrimaryMediaThumbnail = partnerThumbnails.TryGetValue(childLink.Child.Id, out var childThumbnail)
                        ? MediaThumbnailService.Load(childThumbnail)
                        : null;
                }
            }

            ApplyFilter();

            if (selectedId is { } id)
                SelectedFamily = Families.FirstOrDefault(f => f.Id == id) ?? Families.FirstOrDefault();
            else if (SelectedFamily is null && Families.Count > 0)
                SelectedFamily = Families[0];
        }
        finally
        {
            IsLoading = false;
        }
    }

    partial void OnSearchTextChanged(string value) => ApplyFilter();

    partial void OnSelectedFamilyChanged(Family? value)
    {
        PrimaryMediaThumbnail?.Dispose();
        PrimaryMediaThumbnail = value is not null && _primaryThumbnails.TryGetValue(value.Id, out var thumbnail)
            ? MediaThumbnailService.Load(thumbnail)
            : null;
    }

    private void ApplyFilter()
    {
        var query = SearchText.Trim();
        var matches = string.IsNullOrWhiteSpace(query)
            ? _allFamilies
            : _allFamilies.Where(family =>
                family.DisplayName.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                (family.MarriagePlace?.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (family.Notes?.Contains(query, StringComparison.OrdinalIgnoreCase) ?? false) ||
                family.Children.Any(child => child.ChildName.Contains(query, StringComparison.OrdinalIgnoreCase)))
                .ToList();

        var selectedId = SelectedFamily?.Id;
        Families.Clear();
        foreach (var family in matches)
            Families.Add(family);

        if (selectedId is { } id && !Families.Any(f => f.Id == id))
            SelectedFamily = Families.FirstOrDefault();

        HasResults = Families.Count > 0;
        ResultSummary = string.IsNullOrWhiteSpace(query)
            ? Families.Count == 1 ? "1 family" : $"{Families.Count} families"
            : Families.Count == 1 ? "1 match" : $"{Families.Count} matches";

        if (_allFamilies.Count == 0)
        {
            EmptyTitle = "No families yet";
            EmptyMessage = "Create a family to connect partners and record their children.";
        }
        else
        {
            EmptyTitle = "No matches";
            EmptyMessage = $"No family matches \"{query}\". Try another name or clear the search.";
        }
    }

    [RelayCommand]
    private async Task AddFamilyAsync()
    {
        var editor = new FamilyEditorViewModel(null, _people, _places);
        if (!await _dialogs.ShowFamilyEditorAsync(editor))
            return;
        await SaveEditorAsync(editor);
    }

    [RelayCommand]
    private async Task EditFamilyAsync()
    {
        if (SelectedFamily is null)
            return;

        var family = _allFamilies.FirstOrDefault(f => f.Id == SelectedFamily.Id) ?? SelectedFamily;
        var editor = new FamilyEditorViewModel(family, _people, _places);
        if (!await _dialogs.ShowFamilyEditorAsync(editor))
            return;
        await SaveEditorAsync(editor);
    }

    private async Task SaveEditorAsync(FamilyEditorViewModel editor)
    {
        if (!editor.CanSave)
        {
            _toasts.Error("Family needs a little more detail", editor.ValidationMessage);
            return;
        }

        var childLinks = editor.BuildChildLinks();
        try
        {
            await using var db = _database.CreateContext();
            Family family;
            if (editor.Id is null)
            {
                family = new Family();
                db.Families.Add(family);
            }
            else
            {
                family = await db.Families.FirstAsync(f => f.Id == editor.Id.Value);
            }

            editor.ApplyTo(family);
            await db.SaveChangesAsync();

            var existingChildren = await db.FamilyChildren
                .Where(child => child.FamilyId == family.Id)
                .ToListAsync();
            if (existingChildren.Count > 0)
                db.FamilyChildren.RemoveRange(existingChildren);

            foreach (var (childId, relationship) in childLinks)
            {
                db.FamilyChildren.Add(new FamilyChild
                {
                    FamilyId = family.Id,
                    ChildId = childId,
                    Relationship = relationship,
                });
            }

            await db.SaveChangesAsync();

            SelectedFamily = null;
            await LoadAsync();
            SelectedFamily = Families.FirstOrDefault(f => f.Id == family.Id);
            _toasts.Success(editor.IsNew ? "Family created" : "Family saved", editor.PreviewName);
            _events.NotifyChanged();
        }
        catch (Exception ex)
        {
            await _dialogs.ShowErrorAsync("Could not save family", ex.Message);
        }
    }

    [RelayCommand]
    private async Task DeleteFamilyAsync()
    {
        if (SelectedFamily is null)
            return;

        var name = SelectedFamily.DisplayName;
        var id = SelectedFamily.Id;
        var confirmed = await _dialogs.ConfirmAsync(
            "Delete family?",
            $"The family connection for {name} will be removed. The people themselves are kept in the archive. This cannot be undone.",
            "Delete family",
            destructive: true);

        if (!confirmed)
            return;

        try
        {
            await using var db = _database.CreateContext();
            var family = await db.Families.FirstOrDefaultAsync(f => f.Id == id);
            if (family is not null)
            {
                db.Families.Remove(family);
                await db.SaveChangesAsync();
            }

            SelectedFamily = null;
            await LoadAsync();
            _toasts.Success("Family deleted", name);
            _events.NotifyChanged();
        }
        catch (Exception ex)
        {
            await _dialogs.ShowErrorAsync("Could not delete family", ex.Message);
        }
    }
}
