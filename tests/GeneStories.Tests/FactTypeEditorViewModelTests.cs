using GeneStories.Domain;
using GeneStories.ViewModels;

namespace GeneStories.Tests;

public class FactTypeEditorViewModelTests
{
    [Fact]
    public void NewEditor_RequiresANameBeforeSaving()
    {
        var editor = new FactTypeEditorViewModel(null);

        Assert.True(editor.IsNew);
        Assert.False(editor.CanSave);
        Assert.Equal("Give this fact type a name before saving.", editor.ValidationMessage);

        editor.Name = "  Birth  ";

        Assert.True(editor.CanSave);
        Assert.Equal(string.Empty, editor.ValidationMessage);
        Assert.Equal("Birth", editor.PreviewName);
        Assert.Equal("B", editor.Initial);
    }

    [Fact]
    public void ApplyTo_CopiesEveryFieldOntoTheEntity()
    {
        var editor = new FactTypeEditorViewModel(null)
        {
            SelectedRecordType = OptionLists.FactRecordTypeFor(FactRecordType.Family),
            Name = " Marriage ",
            Abbreviation = " MAR ",
            GedcomTag = " MARR ",
            UsesValue = true,
            UsesPlace = true,
            Sentence = " {0} married {1}. ",
        };
        var factType = new FactType();

        editor.ApplyTo(factType);

        Assert.Equal(FactRecordType.Family, factType.RecordType);
        Assert.Equal("Marriage", factType.Name);
        Assert.Equal("MAR", factType.Abbreviation);
        Assert.Equal("MARR", factType.GedcomTag);
        Assert.True(factType.UsesValue);
        Assert.False(factType.UsesDate);
        Assert.True(factType.UsesPlace);
        Assert.Equal("{0} married {1}.", factType.Sentence);
    }

    [Fact]
    public void FieldSummary_TracksTheSelectedFields()
    {
        var editor = new FactTypeEditorViewModel(null);

        Assert.Equal("No fields enabled", editor.FieldSummary);

        editor.UsesDate = true;
        Assert.Equal("Date", editor.FieldSummary);

        editor.UsesValue = true;
        Assert.Equal("Value · Date", editor.FieldSummary);
    }

    [Fact]
    public void ExistingEditor_LoadsTheDefinition()
    {
        var factType = new FactType
        {
            Id = 7,
            RecordType = FactRecordType.Family,
            Name = "Marriage",
            Abbreviation = "MAR",
            GedcomTag = "MARR",
            UsesDate = true,
            UsesPlace = true,
            Sentence = "{0} married {1}.",
        };

        var editor = new FactTypeEditorViewModel(factType);

        Assert.False(editor.IsNew);
        Assert.Equal("Fact type", editor.KindLabel);
        Assert.Equal(FactRecordType.Family, editor.SelectedRecordType.Value);
        Assert.Equal("Marriage", editor.Name);
        Assert.Equal("MARR", editor.GedcomTag);
        Assert.True(editor.UsesDate);
        Assert.True(editor.UsesPlace);
        Assert.Equal("Date · Place", editor.FieldSummary);
    }
}
