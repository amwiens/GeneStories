using System.ComponentModel.DataAnnotations.Schema;

namespace GeneStories.Domain;

public class FamilyChild
{
    public int Id { get; set; }

    public int FamilyId { get; set; }
    public Family? Family { get; set; }

    public int ChildId { get; set; }
    public Person? Child { get; set; }

    public ChildRelationship Relationship { get; set; } = ChildRelationship.Biological;
    public string? Notes { get; set; }
    public int SortOrder { get; set; }

    [NotMapped]
    public string RelationshipLabel => Relationship switch
    {
        ChildRelationship.Biological => "Biological",
        ChildRelationship.Adopted => "Adopted",
        ChildRelationship.Foster => "Foster",
        ChildRelationship.Step => "Step",
        _ => "Unknown",
    };

    [NotMapped]
    public string ChildName => Child?.FullName ?? "Unknown child";
}
