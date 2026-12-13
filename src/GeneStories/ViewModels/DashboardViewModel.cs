using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GeneStories.Application.Abstractions;
using GeneStories.Domain;

namespace GeneStories.ViewModels;

public partial class DashboardViewModel : ViewModelBase, IArchivePage
{
    private readonly IArchiveService _archive;
    private readonly IArchiveRepository _repository;
    private readonly Func<Task> _addPerson;
    private readonly Func<Task> _addFamily;
    private readonly Func<Task> _addPlace;
    private readonly Func<Task> _importMedia;

    public DashboardViewModel(
        IArchiveService archive,
        IArchiveRepository repository,
        Func<Task> addPerson,
        Func<Task> addFamily,
        Func<Task> addPlace,
        Func<Task> importMedia)
    {
        _archive = archive;
        _repository = repository;
        _addPerson = addPerson;
        _addFamily = addFamily;
        _addPlace = addPlace;
        _importMedia = importMedia;
    }

    public ObservableCollection<Person> RecentPeople { get; } = new();
    public ObservableCollection<Place> RecentPlaces { get; } = new();
    public ObservableCollection<MediaItem> RecentMedia { get; } = new();

    [ObservableProperty]
    public partial string ArchiveName { get; set; } = "Your family archive";

    [ObservableProperty]
    public partial string ArchiveDescription { get; set; } = "A place for the people, places and stories that made you.";

    [ObservableProperty]
    public partial string ArchiveCreatedLabel { get; set; } = string.Empty;

    [ObservableProperty]
    public partial int PeopleCount { get; set; }

    [ObservableProperty]
    public partial int FamilyCount { get; set; }

    [ObservableProperty]
    public partial int PlaceCount { get; set; }

    [ObservableProperty]
    public partial int MediaCount { get; set; }

    [ObservableProperty]
    public partial int GenerationCount { get; set; }

    [ObservableProperty]
    public partial int ChildCount { get; set; }

    [ObservableProperty]
    public partial int PhotoCount { get; set; }

    [ObservableProperty]
    public partial string WelcomeLine { get; set; } = "Begin with a person, a place, or a photograph.";

    [ObservableProperty]
    public partial double CompletenessPercent { get; set; }

    [ObservableProperty]
    public partial string CompletenessLabel { get; set; } = "No records yet";

    [ObservableProperty]
    public partial string CompletenessNote { get; set; } = "Add birth or death dates to enrich your archive.";

    [ObservableProperty]
    public partial bool HasRecentPeople { get; set; }

    [ObservableProperty]
    public partial bool HasRecentPlaces { get; set; }

    [ObservableProperty]
    public partial bool HasRecentMedia { get; set; }

    [ObservableProperty]
    public partial bool IsLoading { get; set; }

    public async Task LoadAsync()
    {
        if (!_archive.IsOpen)
            return;

        IsLoading = true;
        try
        {
            var data = await _repository.GetDashboardAsync();

            var archive = data.Archive;
            ArchiveName = archive?.Name ?? _archive.DatabaseName;
            ArchiveDescription = string.IsNullOrWhiteSpace(archive?.Description)
                ? "A place for the people, places and stories that made you."
                : archive!.Description!;
            ArchiveCreatedLabel = archive is null
                ? string.Empty
                : $"Started {archive.CreatedUtc.ToLocalTime():d MMMM yyyy}";

            PeopleCount = data.Stats.People;
            FamilyCount = data.Stats.Families;
            PlaceCount = data.Stats.Places;
            MediaCount = data.Stats.Media;
            ChildCount = data.Stats.Children;
            PhotoCount = data.Stats.Photos;
            GenerationCount = data.GenerationCount;

            var datedRecords = data.DatedPeople;
            CompletenessPercent = PeopleCount == 0 ? 0 : Math.Round(datedRecords * 100.0 / PeopleCount);
            CompletenessLabel = PeopleCount == 0 ? "No records yet" : $"{CompletenessPercent:0}% date completeness";
            CompletenessNote = PeopleCount == 0
                ? "Add your first person to begin."
                : $"{datedRecords} of {PeopleCount} people have a birth or death date.";

            WelcomeLine = PeopleCount == 0
                ? "Begin with a person, a place, or a photograph."
                : $"{PeopleCount} {(PeopleCount == 1 ? "person" : "people")} across {GenerationCount} {(GenerationCount == 1 ? "generation" : "generations")}, remembered in {PlaceCount} {(PlaceCount == 1 ? "place" : "places")}.";

            RecentPeople.Clear();
            foreach (var person in data.RecentPeople)
                RecentPeople.Add(person);

            RecentPlaces.Clear();
            foreach (var place in data.RecentPlaces)
                RecentPlaces.Add(place);

            RecentMedia.Clear();
            foreach (var item in data.RecentMedia)
                RecentMedia.Add(item);

            HasRecentPeople = RecentPeople.Count > 0;
            HasRecentPlaces = RecentPlaces.Count > 0;
            HasRecentMedia = RecentMedia.Count > 0;
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private Task AddPersonAsync() => _addPerson();

    [RelayCommand]
    private Task AddFamilyAsync() => _addFamily();

    [RelayCommand]
    private Task AddPlaceAsync() => _addPlace();

    [RelayCommand]
    private Task ImportMediaAsync() => _importMedia();
}
