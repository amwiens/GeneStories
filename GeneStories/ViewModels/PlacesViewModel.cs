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

public partial class PlacesViewModel : ViewModelBase, IArchivePage
{
    private readonly DatabaseService _database;
    private readonly DialogService _dialogs;
    private readonly ToastService _toasts;
    private readonly ArchiveEvents _events;

    private List<Place> _allPlaces = new();
    private Dictionary<int, byte[]> _primaryThumbnails = new();

    public PlacesViewModel(DatabaseService database, DialogService dialogs, ToastService toasts, ArchiveEvents events)
    {
        _database = database;
        _dialogs = dialogs;
        _toasts = toasts;
        _events = events;
    }

    public ObservableCollection<Place> Places { get; } = new();

    [ObservableProperty]
    public partial string SearchText { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelection))]
    public partial Place? SelectedPlace { get; set; }

    [ObservableProperty]
    public partial bool IsLoading { get; set; }

    [ObservableProperty]
    public partial string ResultSummary { get; set; } = "No places yet";

    [ObservableProperty]
    public partial string EmptyTitle { get; set; } = "No places yet";

    [ObservableProperty]
    public partial string EmptyMessage { get; set; } = "Add a town, parish or country to anchor your family's story.";

    [ObservableProperty]
    public partial bool HasResults { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasPrimaryMediaThumbnail))]
    public partial Bitmap? PrimaryMediaThumbnail { get; set; }

    public bool HasPrimaryMediaThumbnail => PrimaryMediaThumbnail is not null;

    public bool HasSelection => SelectedPlace is not null;

    public async Task LoadAsync()
    {
        if (!_database.IsOpen)
            return;

        IsLoading = true;
        var selectedId = SelectedPlace?.Id;
        try
        {
            await using var db = _database.CreateContext();
            _allPlaces = await db.Places.AsNoTracking()
                .Include(place => place.OwnerPlace)
                .Include(place => place.Details)
                .OrderBy(place => place.Name)
                .ToListAsync();

            var primaryLinks = await db.MediaAttachments.AsNoTracking()
                .Include(link => link.MediaItem)
                .Where(link => link.LinkType == MediaLinkType.Place && link.IsPrimary)
                .ToListAsync();
            _primaryThumbnails = primaryLinks
                .Where(link => link.MediaItem?.Type == MediaType.Image && link.MediaItem.Thumbnail is not null)
                .GroupBy(link => link.TargetId)
                .ToDictionary(group => group.Key, group => group.First().MediaItem!.Thumbnail!);

            ApplyFilter();

            if (selectedId is { } id)
                SelectedPlace = Places.FirstOrDefault(p => p.Id == id) ?? Places.FirstOrDefault();
            else if (SelectedPlace is null && Places.Count > 0)
                SelectedPlace = Places[0];
        }
        finally
        {
            IsLoading = false;
        }
    }

    partial void OnSearchTextChanged(string value) => ApplyFilter();

    partial void OnSelectedPlaceChanged(Place? value)
    {
        PrimaryMediaThumbnail?.Dispose();
        PrimaryMediaThumbnail = value is not null && _primaryThumbnails.TryGetValue(value.Id, out var thumbnail)
            ? MediaThumbnailService.Load(thumbnail)
            : null;
    }

    private void ApplyFilter()
    {
        var query = SearchText.Trim();
        var matches = _allPlaces
            .Where(place => place.OwnerPlaceId is null)
            .Where(place => string.IsNullOrWhiteSpace(query) ||
                place.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                (place.Notes?.Contains(query, StringComparison.OrdinalIgnoreCase) ?? false))
            .ToList();

        var selectedId = SelectedPlace?.Id;
        Places.Clear();
        foreach (var place in matches)
            Places.Add(place);

        if (selectedId is { } id && !Places.Any(p => p.Id == id))
            SelectedPlace = Places.FirstOrDefault();

        HasResults = Places.Count > 0;
        ResultSummary = string.IsNullOrWhiteSpace(query)
            ? Places.Count == 1 ? "1 place" : $"{Places.Count} places"
            : Places.Count == 1 ? "1 match" : $"{Places.Count} matches";

        if (_allPlaces.Count == 0)
        {
            EmptyTitle = "No places yet";
            EmptyMessage = "Add a town, parish or country to anchor your family's story.";
        }
        else
        {
            EmptyTitle = "No matches";
            EmptyMessage = $"No place matches \"{query}\". Try another spelling or clear the search.";
        }
    }

    [RelayCommand]
    private async Task AddPlaceAsync()
    {
        var editor = new PlaceEditorViewModel(null, _allPlaces);
        if (!await _dialogs.ShowPlaceEditorAsync(editor))
            return;
        await SaveEditorAsync(editor);
    }

    [RelayCommand]
    private async Task EditPlaceAsync()
    {
        if (SelectedPlace is null)
            return;

        var place = _allPlaces.FirstOrDefault(p => p.Id == SelectedPlace.Id) ?? SelectedPlace;
        var editor = new PlaceEditorViewModel(place, _allPlaces);
        if (!await _dialogs.ShowPlaceEditorAsync(editor))
            return;
        await SaveEditorAsync(editor);
    }

    [RelayCommand]
    private async Task AddPlaceDetailAsync()
    {
        if (SelectedPlace is null)
            return;

        var owner = _allPlaces.FirstOrDefault(place => place.Id == SelectedPlace.Id) ?? SelectedPlace;
        var editor = new PlaceEditorViewModel(null, _allPlaces, owner);
        if (!await _dialogs.ShowPlaceEditorAsync(editor))
            return;

        await SaveEditorAsync(editor, owner.Id);
    }

    private async Task SaveEditorAsync(PlaceEditorViewModel editor, int? selectOwnerId = null)
    {
        if (!editor.CanSave)
        {
            _toasts.Error("Check this place", editor.ValidationMessage);
            return;
        }

        try
        {
            await using var db = _database.CreateContext();
            Place place;
            if (editor.Id is null)
            {
                place = new Place();
                db.Places.Add(place);
            }
            else
            {
                place = await db.Places.FirstAsync(p => p.Id == editor.Id.Value);
            }

            editor.ApplyTo(place);
            await db.SaveChangesAsync();

            SelectedPlace = null;
            await LoadAsync();
            var selectedId = selectOwnerId ?? place.OwnerPlaceId ?? place.Id;
            SelectedPlace = Places.FirstOrDefault(p => p.Id == selectedId);
            _toasts.Success(editor.IsNew ? "Place added" : "Place saved", editor.PreviewName);
            _events.NotifyChanged();
        }
        catch (Exception ex)
        {
            await _dialogs.ShowErrorAsync("Could not save place", ex.Message);
        }
    }

    [RelayCommand]
    private async Task DeletePlaceAsync()
    {
        if (SelectedPlace is null)
            return;

        var name = SelectedPlace.Name;
        var id = SelectedPlace.Id;
        var confirmed = await _dialogs.ConfirmAsync(
            "Delete place?",
            $"{name} will be removed. Any birth, death or marriage records that point to this place will simply lose the location. This cannot be undone.",
            "Delete place",
            destructive: true);

        if (!confirmed)
            return;

        try
        {
            await using var db = _database.CreateContext();
            var place = await db.Places.FirstOrDefaultAsync(p => p.Id == id);
            if (place is not null)
            {
                db.Places.Remove(place);
                await db.SaveChangesAsync();
            }

            SelectedPlace = null;
            await LoadAsync();
            _toasts.Success("Place deleted", name);
            _events.NotifyChanged();
        }
        catch (Exception ex)
        {
            await _dialogs.ShowErrorAsync("Could not delete place", ex.Message);
        }
    }
}
