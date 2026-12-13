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

public partial class PeopleViewModel : ViewModelBase, IArchivePage
{
    private readonly DatabaseService _database;
    private readonly DialogService _dialogs;
    private readonly ToastService _toasts;
    private readonly ArchiveEvents _events;

    private List<Person> _allPeople = new();
    private List<Place> _places = new();
    private Dictionary<int, byte[]> _primaryThumbnails = new();

    public PeopleViewModel(DatabaseService database, DialogService dialogs, ToastService toasts, ArchiveEvents events)
    {
        _database = database;
        _dialogs = dialogs;
        _toasts = toasts;
        _events = events;
    }

    public ObservableCollection<Person> People { get; } = new();

    [ObservableProperty]
    public partial string SearchText { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelection))]
    public partial Person? SelectedPerson { get; set; }

    [ObservableProperty]
    public partial bool IsLoading { get; set; }

    [ObservableProperty]
    public partial string ResultSummary { get; set; } = "No people yet";

    [ObservableProperty]
    public partial string EmptyTitle { get; set; } = "No people yet";

    [ObservableProperty]
    public partial string EmptyMessage { get; set; } = "Add the first person to begin your family archive.";

    [ObservableProperty]
    public partial bool HasResults { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasPrimaryMediaThumbnail))]
    public partial Bitmap? PrimaryMediaThumbnail { get; set; }

    public bool HasPrimaryMediaThumbnail => PrimaryMediaThumbnail is not null;

    public bool HasSelection => SelectedPerson is not null;

    public async Task LoadAsync()
    {
        if (!_database.IsOpen)
            return;

        IsLoading = true;
        var selectedId = SelectedPerson?.Id;
        try
        {
            await using var db = _database.CreateContext();
            _places = await db.Places.AsNoTracking().OrderBy(place => place.Name).ToListAsync();
            _allPeople = await db.People.AsNoTracking()
                .Include(person => person.BirthPlace)
                .Include(person => person.DeathPlace)
                .OrderBy(person => person.Surname)
                .ThenBy(person => person.GivenName)
                .ToListAsync();

            var primaryLinks = await db.MediaAttachments.AsNoTracking()
                .Include(link => link.MediaItem)
                .Where(link => link.LinkType == MediaLinkType.Person && link.IsPrimary)
                .ToListAsync();
            _primaryThumbnails = primaryLinks
                .Where(link => link.MediaItem?.Type == MediaType.Image && link.MediaItem.Thumbnail is not null)
                .GroupBy(link => link.TargetId)
                .ToDictionary(group => group.Key, group => group.First().MediaItem!.Thumbnail!);

            foreach (var person in _allPeople)
            {
                person.PrimaryMediaThumbnail = _primaryThumbnails.TryGetValue(person.Id, out var thumbnail)
                    ? MediaThumbnailService.Load(thumbnail)
                    : null;
            }

            ApplyFilter();

            if (selectedId is { } id)
                SelectedPerson = People.FirstOrDefault(p => p.Id == id) ?? People.FirstOrDefault();
            else if (SelectedPerson is null && People.Count > 0)
                SelectedPerson = People[0];
        }
        finally
        {
            IsLoading = false;
        }
    }

    partial void OnSearchTextChanged(string value) => ApplyFilter();

    partial void OnSelectedPersonChanged(Person? value)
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
            ? _allPeople
            : _allPeople.Where(person =>
                person.FullName.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                (person.BirthPlace?.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (person.DeathPlace?.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (person.Nickname?.Contains(query, StringComparison.OrdinalIgnoreCase) ?? false))
                .ToList();

        var selectedId = SelectedPerson?.Id;
        People.Clear();
        foreach (var person in matches)
            People.Add(person);

        if (selectedId is { } id && !People.Any(p => p.Id == id))
            SelectedPerson = People.FirstOrDefault();

        HasResults = People.Count > 0;
        ResultSummary = string.IsNullOrWhiteSpace(query)
            ? People.Count == 1 ? "1 person" : $"{People.Count} people"
            : People.Count == 1 ? "1 match" : $"{People.Count} matches";

        if (_allPeople.Count == 0)
        {
            EmptyTitle = "No people yet";
            EmptyMessage = "Add the first person and begin weaving your family's story together.";
        }
        else
        {
            EmptyTitle = "No matches";
            EmptyMessage = $"Nobody in the archive matches \"{query}\". Try another spelling or clear the search.";
        }
    }

    [RelayCommand]
    private async Task AddPersonAsync()
    {
        var editor = new PersonEditorViewModel(null, _places);
        if (!await _dialogs.ShowPersonEditorAsync(editor))
            return;
        await SaveEditorAsync(editor);
    }

    [RelayCommand]
    private async Task EditPersonAsync()
    {
        if (SelectedPerson is null)
            return;

        // Use a fresh copy from the loaded record so dialog edits are isolated.
        var person = _allPeople.FirstOrDefault(p => p.Id == SelectedPerson.Id) ?? SelectedPerson;
        var editor = new PersonEditorViewModel(person, _places);
        if (!await _dialogs.ShowPersonEditorAsync(editor))
            return;
        await SaveEditorAsync(editor);
    }

    private async Task SaveEditorAsync(PersonEditorViewModel editor)
    {
        if (!editor.CanSave)
        {
            _toasts.Error("A name is required", editor.ValidationMessage);
            return;
        }

        try
        {
            await using var db = _database.CreateContext();
            Person person;
            if (editor.Id is null)
            {
                person = new Person();
                db.People.Add(person);
            }
            else
            {
                person = await db.People.FirstAsync(p => p.Id == editor.Id.Value);
            }

            editor.ApplyTo(person);
            await db.SaveChangesAsync();

            SelectedPerson = null; // will be reselected in LoadAsync
            await LoadAsync();
            SelectedPerson = People.FirstOrDefault(p => p.Id == person.Id);
            _toasts.Success(editor.IsNew ? "Person added" : "Person saved", person.FullName);
            _events.NotifyChanged();
        }
        catch (Exception ex)
        {
            await _dialogs.ShowErrorAsync("Could not save person", ex.Message);
        }
    }

    [RelayCommand]
    private async Task DeletePersonAsync()
    {
        if (SelectedPerson is null)
            return;

        var name = SelectedPerson.FullName;
        var id = SelectedPerson.Id;
        var confirmed = await _dialogs.ConfirmAsync(
            "Delete person?",
            $"{name} will be removed from the archive. Their family links and media attachments will also be removed. This cannot be undone.",
            "Delete person",
            destructive: true);

        if (!confirmed)
            return;

        try
        {
            await using var db = _database.CreateContext();
            var person = await db.People.FirstOrDefaultAsync(p => p.Id == id);
            if (person is not null)
            {
                db.People.Remove(person);
                await db.SaveChangesAsync();
            }

            SelectedPerson = null;
            await LoadAsync();
            _toasts.Success("Person deleted", name);
            _events.NotifyChanged();
        }
        catch (Exception ex)
        {
            await _dialogs.ShowErrorAsync("Could not delete person", ex.Message);
        }
    }
}
