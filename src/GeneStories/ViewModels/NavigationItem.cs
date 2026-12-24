using System.Collections.Generic;
using System.Linq;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GeneStories.Domain;

namespace GeneStories.ViewModels;

public sealed partial class NavigationItem : ObservableObject
{
    public NavigationItem(string key, string label, string hint, Geometry icon)
    {
        Key = key;
        Label = label;
        Hint = hint;
        Icon = icon;
    }

    public string Key { get; }
    public string Label { get; }
    public string Hint { get; }
    public Geometry Icon { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasBadge))]
    public partial string Badge { get; set; } = string.Empty;

    public bool HasBadge => !string.IsNullOrEmpty(Badge);
}

public sealed class SexOption
{
    public SexOption(Sex value, string label)
    {
        Value = value;
        Label = label;
    }

    public Sex Value { get; }
    public string Label { get; }
    public override string ToString() => Label;
}

public sealed class PlaceTypeOption
{
    public PlaceTypeOption(PlaceType value, string label)
    {
        Value = value;
        Label = label;
    }

    public PlaceType Value { get; }
    public string Label { get; }
    public override string ToString() => Label;
}

public sealed class MediaTypeOption
{
    public MediaTypeOption(MediaType value, string label)
    {
        Value = value;
        Label = label;
    }

    public MediaType Value { get; }
    public string Label { get; }
    public override string ToString() => Label;
}

public sealed class RelationshipOption
{
    public RelationshipOption(ChildRelationship value, string label)
    {
        Value = value;
        Label = label;
    }

    public ChildRelationship Value { get; }
    public string Label { get; }
    public override string ToString() => Label;
}

public sealed class FactRecordTypeOption
{
    public FactRecordTypeOption(FactRecordType value, string label)
    {
        Value = value;
        Label = label;
    }

    public FactRecordType Value { get; }
    public string Label { get; }
    public override string ToString() => Label;
}

public sealed class FactTypeFilterOption
{
    public FactTypeFilterOption(string label, FactRecordType? type)
    {
        Label = label;
        Type = type;
    }

    public string Label { get; }
    public FactRecordType? Type { get; }
    public static FactTypeFilterOption All { get; } = new("All record types", null);
    public override string ToString() => Label;
}

public sealed class PersonOption
{
    public PersonOption(Person? value, string label)
    {
        Value = value;
        Label = label;
    }

    public Person? Value { get; }
    public string Label { get; }
    public static PersonOption None { get; } = new(null, "— Not recorded —");
    public override string ToString() => Label;
}

public sealed class FamilyOption
{
    public FamilyOption(Family? value, string label)
    {
        Value = value;
        Label = label;
    }

    public Family? Value { get; }
    public string Label { get; }
    public static FamilyOption None { get; } = new(null, "— Not recorded —");
    public override string ToString() => Label;
}

public sealed class MediaOption
{
    public MediaOption(MediaItem? value, string label)
    {
        Value = value;
        Label = label;
    }

    public MediaItem? Value { get; }
    public string Label { get; }
    public static MediaOption None { get; } = new(null, "— Not recorded —");
    public override string ToString() => Label;
}

public sealed class PlaceOption
{
    public PlaceOption(Place? value, string label)
    {
        Value = value;
        Label = label;
    }

    public Place? Value { get; }
    public string Label { get; }
    public static PlaceOption None { get; } = new(null, "— Not recorded —");
    public override string ToString() => Label;
}

public sealed class AttachmentKindOption
{
    public AttachmentKindOption(string key, string label)
    {
        Key = key;
        Label = label;
    }

    public string Key { get; }
    public string Label { get; }
    public override string ToString() => Label;
}

public sealed class MediaFilterOption
{
    public MediaFilterOption(string label, MediaType? type)
    {
        Label = label;
        Type = type;
    }

    public string Label { get; }
    public MediaType? Type { get; }
    public override string ToString() => Label;
}

public sealed class MediaSortOption
{
    public MediaSortOption(string label, string key)
    {
        Label = label;
        Key = key;
    }

    public string Label { get; }
    public string Key { get; }
    public override string ToString() => Label;
}

public sealed class TagFilterOption
{
    public TagFilterOption(string label, string? tag)
    {
        Label = label;
        Tag = tag;
    }

    public string Label { get; }
    public string? Tag { get; }
    public static TagFilterOption All { get; } = new("All tags", null);
    public override string ToString() => Label;
}

public static class OptionLists
{
    public static IReadOnlyList<SexOption> Sexes { get; } = new[]
    {
        new SexOption(Sex.Unknown, "Unknown"),
        new SexOption(Sex.Female, "Female"),
        new SexOption(Sex.Male, "Male"),
        new SexOption(Sex.NonBinary, "Non-binary"),
        new SexOption(Sex.Other, "Other"),
    };

    public static IReadOnlyList<PlaceTypeOption> PlaceTypes { get; } = new[]
    {
        new PlaceTypeOption(PlaceType.City, "City"),
        new PlaceTypeOption(PlaceType.Town, "Town"),
        new PlaceTypeOption(PlaceType.Village, "Village"),
        new PlaceTypeOption(PlaceType.Parish, "Parish"),
        new PlaceTypeOption(PlaceType.County, "County"),
        new PlaceTypeOption(PlaceType.State, "State"),
        new PlaceTypeOption(PlaceType.Region, "Region"),
        new PlaceTypeOption(PlaceType.Country, "Country"),
        new PlaceTypeOption(PlaceType.Other, "Other"),
    };

    public static IReadOnlyList<MediaTypeOption> MediaTypes { get; } = new[]
    {
        new MediaTypeOption(MediaType.Image, "Photograph"),
        new MediaTypeOption(MediaType.Document, "Document"),
        new MediaTypeOption(MediaType.Audio, "Audio"),
        new MediaTypeOption(MediaType.Video, "Video"),
        new MediaTypeOption(MediaType.Other, "Other"),
    };

    public static IReadOnlyList<RelationshipOption> Relationships { get; } = new[]
    {
        new RelationshipOption(ChildRelationship.Biological, "Biological"),
        new RelationshipOption(ChildRelationship.Adopted, "Adopted"),
        new RelationshipOption(ChildRelationship.Foster, "Foster"),
        new RelationshipOption(ChildRelationship.Step, "Step"),
        new RelationshipOption(ChildRelationship.Unknown, "Unknown"),
    };

    public static IReadOnlyList<FactRecordTypeOption> FactRecordTypes { get; } = new[]
    {
        new FactRecordTypeOption(FactRecordType.Person, "Person"),
        new FactRecordTypeOption(FactRecordType.Family, "Family"),
    };

    public static IReadOnlyList<FactTypeFilterOption> FactTypeFilters { get; } = new[]
    {
        FactTypeFilterOption.All,
        new FactTypeFilterOption("People", FactRecordType.Person),
        new FactTypeFilterOption("Families", FactRecordType.Family),
    };

    public static IReadOnlyList<AttachmentKindOption> AttachmentKinds { get; } = new[]
    {
        new AttachmentKindOption("person", "Person"),
        new AttachmentKindOption("family", "Family"),
        new AttachmentKindOption("place", "Place"),
        new AttachmentKindOption("placeDetail", "Place details"),
        new AttachmentKindOption("media", "Media item"),
    };

    public static IReadOnlyList<MediaFilterOption> MediaFilters { get; } = new[]
    {
        new MediaFilterOption("All items", null),
        new MediaFilterOption("Photographs", MediaType.Image),
        new MediaFilterOption("Documents", MediaType.Document),
        new MediaFilterOption("Audio", MediaType.Audio),
        new MediaFilterOption("Video", MediaType.Video),
        new MediaFilterOption("Other", MediaType.Other),
    };

    public static IReadOnlyList<MediaSortOption> MediaSorts { get; } = new[]
    {
        new MediaSortOption("Title", "title"),
        new MediaSortOption("Date", "date"),
        new MediaSortOption("Type", "type"),
    };

    public static SexOption SexFor(Sex sex) => Sexes.First(option => option.Value == sex);
    public static PlaceTypeOption PlaceTypeFor(PlaceType type) => PlaceTypes.First(option => option.Value == type);
    public static MediaTypeOption MediaTypeFor(MediaType type) => MediaTypes.First(option => option.Value == type);
    public static RelationshipOption RelationshipFor(ChildRelationship relationship) =>
        Relationships.First(option => option.Value == relationship);
    public static FactRecordTypeOption FactRecordTypeFor(FactRecordType type) =>
        FactRecordTypes.First(option => option.Value == type);

    public static List<PlaceOption> BuildPlaceOptions(IEnumerable<Place> places)
    {
        var options = new List<PlaceOption> { PlaceOption.None };
        options.AddRange(places
            .Where(place => place.OwnerPlaceId is null)
            .Select(place => new PlaceOption(place, place.Name)));
        return options;
    }

    public static List<PlaceOption> BuildPlaceDetailOptions(IEnumerable<Place> places)
    {
        var allPlaces = places.ToList();
        var owners = allPlaces.ToDictionary(place => place.Id);
        var options = new List<PlaceOption> { PlaceOption.None };
        options.AddRange(allPlaces
            .Where(place => place.OwnerPlaceId.HasValue)
            .OrderBy(place => owners.TryGetValue(place.OwnerPlaceId!.Value, out var owner) ? owner.Name : string.Empty)
            .ThenBy(place => place.Name)
            .Select(place => new PlaceOption(
                place,
                owners.TryGetValue(place.OwnerPlaceId!.Value, out var owner)
                    ? $"{owner.Name} — {place.Name}"
                    : place.Name)));
        return options;
    }

    public static List<PersonOption> BuildPersonOptions(IEnumerable<Person> people, bool includeNone = true)
    {
        var options = includeNone ? new List<PersonOption> { PersonOption.None } : new List<PersonOption>();
        options.AddRange(people.Select(person => new PersonOption(person, person.FullName)));
        return options;
    }

    public static List<FamilyOption> BuildFamilyOptions(IEnumerable<Family> families)
    {
        var options = new List<FamilyOption> { FamilyOption.None };
        options.AddRange(families.Select(family => new FamilyOption(family, family.DisplayName)));
        return options;
    }

    public static List<MediaOption> BuildMediaOptions(IEnumerable<MediaItem> media, bool includeNone = true)
    {
        var options = includeNone ? new List<MediaOption> { MediaOption.None } : new List<MediaOption>();
        options.AddRange(media
            .OrderBy(item => item.Title)
            .ThenBy(item => item.FileName)
            .Select(item => new MediaOption(item, item.Title)));
        return options;
    }
}

public sealed partial class RecentArchiveItemViewModel : ObservableObject
{
    private readonly Func<RecentArchiveItemViewModel, Task> _open;
    private readonly Action<RecentArchiveItemViewModel> _remove;

    public RecentArchiveItemViewModel(
        string path,
        string name,
        DateTime lastOpenedUtc,
        bool exists,
        Func<RecentArchiveItemViewModel, Task> open,
        Action<RecentArchiveItemViewModel> remove)
    {
        Path = path;
        Name = name;
        LastOpenedUtc = lastOpenedUtc;
        Exists = exists;
        _open = open;
        _remove = remove;
    }

    public string Path { get; }
    public string Name { get; }
    public DateTime LastOpenedUtc { get; }
    public bool Exists { get; }
    public string LastOpenedLabel => Exists ? FormatRelative(LastOpenedUtc) : "File not found";
    public string FileName => System.IO.Path.GetFileName(Path);
    public string Initials => string.Concat(Name
        .Split(' ', StringSplitOptions.RemoveEmptyEntries)
        .Take(2)
        .Select(part => char.ToUpperInvariant(part[0])));

    [RelayCommand]
    private Task OpenAsync() => _open(this);

    [RelayCommand]
    private void Remove() => _remove(this);

    private static string FormatRelative(DateTime utc)
    {
        var span = DateTime.UtcNow - utc;
        if (span.TotalMinutes < 2) return "Just now";
        if (span.TotalMinutes < 60) return $"{span.TotalMinutes:0} minutes ago";
        if (span.TotalHours < 24) return $"{span.TotalHours:0} hours ago";
        if (span.TotalDays < 2) return "Yesterday";
        if (span.TotalDays < 30) return $"{span.TotalDays:0} days ago";
        if (span.TotalDays < 365) return $"{span.TotalDays / 30:0} months ago";
        return utc.ToLocalTime().ToString("d MMM yyyy");
    }
}
