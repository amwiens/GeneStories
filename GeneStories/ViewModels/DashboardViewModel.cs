using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GeneStories.Data;
using GeneStories.Models;
using Microsoft.EntityFrameworkCore;

namespace GeneStories.ViewModels;

public partial class DashboardViewModel : ViewModelBase, IArchivePage
{
    private readonly DatabaseService _database;
    private readonly Func<Task> _addPerson;
    private readonly Func<Task> _addFamily;
    private readonly Func<Task> _addPlace;
    private readonly Func<Task> _importMedia;

    public DashboardViewModel(
        DatabaseService database,
        Func<Task> addPerson,
        Func<Task> addFamily,
        Func<Task> addPlace,
        Func<Task> importMedia)
    {
        _database = database;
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
        if (!_database.IsOpen)
            return;

        IsLoading = true;
        try
        {
            await using var db = _database.CreateContext();

            var archive = await db.ArchiveInfo.AsNoTracking().FirstOrDefaultAsync();
            ArchiveName = archive?.Name ?? _database.DatabaseName;
            ArchiveDescription = string.IsNullOrWhiteSpace(archive?.Description)
                ? "A place for the people, places and stories that made you."
                : archive!.Description!;
            ArchiveCreatedLabel = archive is null
                ? string.Empty
                : $"Started {archive.CreatedUtc.ToLocalTime():d MMMM yyyy}";

            var people = await db.People.AsNoTracking()
                .OrderByDescending(person => person.UpdatedUtc)
                .Take(5)
                .Include(person => person.BirthPlace)
                .ToListAsync();

            var places = await db.Places.AsNoTracking()
                .OrderByDescending(place => place.UpdatedUtc)
                .Take(4)
                .ToListAsync();

            var media = await db.MediaItems.AsNoTracking()
                .OrderByDescending(item => item.AddedUtc)
                .Take(4)
                .ToListAsync();

            PeopleCount = await db.People.CountAsync();
            FamilyCount = await db.Families.CountAsync();
            PlaceCount = await db.Places.CountAsync();
            MediaCount = await db.MediaItems.CountAsync();
            ChildCount = await db.FamilyChildren.CountAsync();
            PhotoCount = await db.MediaItems.CountAsync(item => item.Type == MediaType.Image);

            var datedRecords = await db.People.CountAsync(person =>
                person.BirthDate != null || person.DeathDate != null);
            CompletenessPercent = PeopleCount == 0 ? 0 : Math.Round(datedRecords * 100.0 / PeopleCount);
            CompletenessLabel = PeopleCount == 0 ? "No records yet" : $"{CompletenessPercent:0}% date completeness";
            CompletenessNote = PeopleCount == 0
                ? "Add your first person to begin."
                : $"{datedRecords} of {PeopleCount} people have a birth or death date.";

            GenerationCount = await CalculateGenerationsAsync(db);

            WelcomeLine = PeopleCount == 0
                ? "Begin with a person, a place, or a photograph."
                : $"{PeopleCount} {(PeopleCount == 1 ? "person" : "people")} across {GenerationCount} {(GenerationCount == 1 ? "generation" : "generations")}, remembered in {PlaceCount} {(PlaceCount == 1 ? "place" : "places")}.";

            RecentPeople.Clear();
            foreach (var person in people)
                RecentPeople.Add(person);

            RecentPlaces.Clear();
            foreach (var place in places)
                RecentPlaces.Add(place);

            RecentMedia.Clear();
            foreach (var item in media)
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

    private static async Task<int> CalculateGenerationsAsync(GenealogyDbContext db)
    {
        var links = await db.FamilyChildren.AsNoTracking()
            .Select(link => new
            {
                link.ChildId,
                Partner1Id = link.Family!.Partner1Id,
                Partner2Id = link.Family!.Partner2Id,
            })
            .ToListAsync();

        var parents = new Dictionary<int, List<int>>();
        foreach (var link in links)
        {
            if (!parents.TryGetValue(link.ChildId, out var list))
            {
                list = new List<int>();
                parents[link.ChildId] = list;
            }

            if (link.Partner1Id is { } first && !list.Contains(first))
                list.Add(first);
            if (link.Partner2Id is { } second && !list.Contains(second))
                list.Add(second);
        }

        var memo = new Dictionary<int, int>();
        var visiting = new HashSet<int>();

        int Depth(int personId)
        {
            if (memo.TryGetValue(personId, out var cached))
                return cached;
            if (!visiting.Add(personId))
                return 0;

            var depth = 0;
            if (parents.TryGetValue(personId, out var parentIds))
            {
                foreach (var parentId in parentIds)
                    depth = Math.Max(depth, Depth(parentId) + 1);
            }

            visiting.Remove(personId);
            memo[personId] = depth;
            return depth;
        }

        var personIds = await db.People.AsNoTracking().Select(person => person.Id).ToListAsync();
        if (personIds.Count == 0)
            return 0;

        return personIds.Max(Depth) + 1;
    }
}
