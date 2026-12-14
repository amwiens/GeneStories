using GeneStories.Services;

namespace GeneStories.Tests;

public class ArchiveEventsTests
{
    [Fact]
    public void NotifyChanged_RaisesChanged()
    {
        var events = new ArchiveEvents();
        var raised = 0;
        events.Changed += () => raised++;

        events.NotifyChanged();

        Assert.Equal(1, raised);
    }

    [Fact]
    public void NotifyChanged_DoesNothingWithoutSubscribers()
    {
        var events = new ArchiveEvents();

        var exception = Record.Exception(events.NotifyChanged);

        Assert.Null(exception);
    }
}
