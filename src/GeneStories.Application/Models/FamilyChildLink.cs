using GeneStories.Domain;

namespace GeneStories.Application.Models;

/// <summary>
/// A child link supplied when saving a family.
/// </summary>
public readonly record struct FamilyChildLink(int ChildId, ChildRelationship Relationship, int SortOrder = 0);
