namespace GeneStories.Domain;

public enum Sex
{
    Unknown = 0,
    Female = 1,
    Male = 2,
    NonBinary = 3,
    Other = 4,
}

public enum PlaceType
{
    City = 0,
    Town = 1,
    Village = 2,
    Parish = 3,
    County = 4,
    State = 5,
    Region = 6,
    Country = 7,
    Other = 8,
}

public enum MediaType
{
    Image = 0,
    Document = 1,
    Audio = 2,
    Video = 3,
    Other = 4,
}

public enum MediaLinkType
{
    Person = 0,
    Family = 1,
    Place = 2,
    Media = 3,
}

public enum ChildRelationship
{
    Biological = 0,
    Adopted = 1,
    Foster = 2,
    Step = 3,
    Unknown = 4,
}

/// <summary>
/// The kind of record a fact type can be attached to.
/// </summary>
public enum FactRecordType
{
    Person = 0,
    Family = 1,
}
