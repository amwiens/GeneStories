using GeneStories.Infrastructure;

namespace GeneStories.Infrastructure.Tests;

public class ArchiveStateTests
{
    [Fact]
    public void NewState_IsClosed()
    {
        var state = new ArchiveState();

        Assert.False(state.IsOpen);
        Assert.Null(state.CurrentPath);
        Assert.Null(state.ArchiveName);
        Assert.Equal(string.Empty, state.DatabaseName);
    }

    [Fact]
    public void SetOpen_ExposesTheArchiveNameAndDatabaseName()
    {
        var state = new ArchiveState();
        var path = Path.Combine("archives", "family-history.db");

        state.SetOpen(path, "Family History");

        Assert.True(state.IsOpen);
        Assert.Equal(path, state.CurrentPath);
        Assert.Equal("Family History", state.ArchiveName);
        Assert.Equal("family-history", state.DatabaseName);
    }

    [Fact]
    public void SetArchiveName_KeepsTheArchiveOpen()
    {
        var state = new ArchiveState();
        state.SetOpen(Path.Combine("archives", "family.db"), "Family");

        state.SetArchiveName("Renamed Family");

        Assert.True(state.IsOpen);
        Assert.Equal("Renamed Family", state.ArchiveName);
    }

    [Fact]
    public void Close_ResetsTheState()
    {
        var state = new ArchiveState();
        state.SetOpen(Path.Combine("archives", "family.db"), "Family");

        state.Close();

        Assert.False(state.IsOpen);
        Assert.Null(state.CurrentPath);
        Assert.Null(state.ArchiveName);
        Assert.Equal(string.Empty, state.DatabaseName);
    }
}
