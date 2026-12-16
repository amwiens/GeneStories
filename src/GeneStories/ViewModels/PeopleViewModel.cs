using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GeneStories.Application.Abstractions;
using GeneStories.Application.Models;
using GeneStories.Domain;
using GeneStories.Services;

namespace GeneStories.ViewModels;

public partial class PeopleViewModel : ViewModelBase, IArchivePage
{
    private readonly IArchiveService _archive;
    private readonly IArchiveRepository _repository;
    private readonly IUrlLauncher _urlLauncher;
    private readonly DialogService _dialogs;
    private readonly ToastService _toasts;
    private readonly ArchiveEvents _events;

    private List<Person> _allPeople = new();
    private List<Place> _places = new();
    private Dictionary<int, byte[]> _primaryThumbnails = new();
    private Dictionary<int, IReadOnlyList<LinkedMediaItem>> _mediaLinks = new();
    private Dictionary<int, IReadOnlyList<LinkedWebsite>> _websiteLinks = new();

    public PeopleViewModel(
        IArchiveService archive,
        IArchiveRepository repository,
        IUrlLauncher urlLauncher,
        DialogService dialogs,
        ToastService toasts,
        ArchiveEvents events)
    {
        _archive = archive;
        _repository = repository;
        _urlLauncher = urlLauncher;
        _dialogs = dialogs;
        _toasts = toasts;
        _events = events;
    }

    public ObservableCollection<Person> People { get; } = new();

    public ObservableCollection<LinkedMediaItem> PersonMedia { get; } = new();

    public ObservableCollection<LinkedWebsiteViewModel> WebsiteLinks { get; } = new();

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
    public partial bool HasPersonMedia { get; set; }

    [ObservableProperty]
    public partial string PersonMediaSummary { get; set; } = "No linked media";

    [ObservableProperty]
    public partial bool HasWebsiteLinks { get; set; }

    [ObservableProperty]
    public partial string WebsiteLinkSummary { get; set; } = "No websites";

    public bool HasSelection => SelectedPerson is not null;

    public async Task LoadAsync()
    {
        if (!_archive.IsOpen)
            return;

        IsLoading = true;
        var selectedId = SelectedPerson?.Id;
        try
        {
            var data = await _repository.GetPeoplePageAsync();
            _places = data.Places.ToList();
            _allPeople = data.People.ToList();
            _primaryThumbnails = new Dictionary<int, byte[]>(data.PrimaryThumbnails);
            _mediaLinks = new Dictionary<int, IReadOnlyList<LinkedMediaItem>>(data.MediaLinks);
            _websiteLinks = new Dictionary<int, IReadOnlyList<LinkedWebsite>>(data.WebsiteLinks);

            foreach (var person in _allPeople)
            {
                person.PrimaryMediaThumbnail = _primaryThumbnails.TryGetValue(person.Id, out var thumbnail)
                    ? thumbnail
                    : null;
            }

            ApplyFilter();

            if (selectedId is { } id)
                SelectedPerson = People.FirstOrDefault(p => p.Id == id) ?? People.FirstOrDefault();
            else if (SelectedPerson is null && People.Count > 0)
                SelectedPerson = People[0];

            RefreshPersonMedia();
            RefreshWebsiteLinks();
        }
        finally
        {
            IsLoading = false;
        }
    }

    public async Task SelectPersonAsync(int personId)
    {
        if (!_archive.IsOpen)
            return;

        if (!string.IsNullOrWhiteSpace(SearchText))
            SearchText = string.Empty;

        var match = People.FirstOrDefault(person => person.Id == personId);
        if (match is null)
        {
            await LoadAsync();
            match = People.FirstOrDefault(person => person.Id == personId);
        }

        if (match is not null)
            SelectedPerson = match;
    }

    partial void OnSearchTextChanged(string value) => ApplyFilter();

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

    partial void OnSelectedPersonChanged(Person? value)
    {
        RefreshPersonMedia();
        RefreshWebsiteLinks();
    }

    private void RefreshPersonMedia()
    {
        var links = SelectedPerson is { } person && _mediaLinks.TryGetValue(person.Id, out var media)
            ? media
            : Array.Empty<LinkedMediaItem>();

        PersonMedia.Clear();
        foreach (var link in links)
            PersonMedia.Add(link);

        HasPersonMedia = PersonMedia.Count > 0;
        PersonMediaSummary = PersonMedia.Count switch
        {
            0 => "No linked media",
            1 => "1 item",
            _ => $"{PersonMedia.Count} items",
        };
    }

    private void RefreshWebsiteLinks()
    {
        var links = SelectedPerson is { } person && _websiteLinks.TryGetValue(person.Id, out var websites)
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
            Person person;
            if (editor.Id is null)
            {
                person = new Person();
            }
            else
            {
                person = _allPeople.FirstOrDefault(p => p.Id == editor.Id.Value)
                    ?? new Person { Id = editor.Id.Value };
            }

            editor.ApplyTo(person);
            var id = await _repository.SavePersonAsync(person);

            SelectedPerson = null; // will be reselected in LoadAsync
            await LoadAsync();
            SelectedPerson = People.FirstOrDefault(p => p.Id == id);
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
            await _repository.DeletePersonAsync(id);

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
