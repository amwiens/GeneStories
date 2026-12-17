using GeneStories.Application.Abstractions;
using GeneStories.Application.Models;
using GeneStories.Services;

namespace GeneStories.Tests;

public class ThemeServiceTests
{
    [Fact]
    public void CurrentTheme_ReadsTheStoredPreference()
    {
        var settings = new FakeSettingsStore();
        settings.Current.Theme = "Light";
        var service = new ThemeService(settings);

        Assert.Equal("Light", service.CurrentTheme);
        Assert.False(service.IsDark);
        Assert.Equal("Light", service.ThemeLabel);
    }

    [Theory]
    [InlineData("Dark", "Dark")]
    [InlineData("Light", "Light")]
    [InlineData("System", "System")]
    [InlineData("Sepia", "Dark")]
    public void ThemeLabel_NormalizesUnknownNames(string storedTheme, string expected)
    {
        var settings = new FakeSettingsStore();
        settings.Current.Theme = storedTheme;
        var service = new ThemeService(settings);

        Assert.Equal(expected, service.ThemeLabel);
    }

    [Fact]
    public void SetTheme_PersistsAndRaisesTheEvent()
    {
        var settings = new FakeSettingsStore();
        var service = new ThemeService(settings);
        string? raised = null;
        service.ThemeChanged += theme => raised = theme;

        service.SetTheme("Light");

        Assert.Equal("Light", settings.Current.Theme);
        Assert.Equal("Light", raised);
    }

    [Fact]
    public void SetTheme_IgnoresTheCurrentTheme()
    {
        var settings = new FakeSettingsStore();
        var service = new ThemeService(settings);
        var raised = 0;
        service.ThemeChanged += _ => raised++;

        service.SetTheme("Dark");

        Assert.Equal(0, raised);
    }

    [Fact]
    public void Toggle_SwitchesBetweenDarkAndLight()
    {
        var settings = new FakeSettingsStore();
        var service = new ThemeService(settings);

        var first = service.Toggle();
        var second = service.Toggle();

        Assert.Equal("Light", first);
        Assert.Equal("Dark", second);
        Assert.Equal("Dark", settings.Current.Theme);
    }

    private sealed class FakeSettingsStore : ISettingsStore
    {
        public AppSettings Current { get; } = new();

        public IReadOnlyList<RecentArchive> RecentArchives => Current.RecentArchives;

        public void AddRecent(string path, string name)
        {
        }

        public void RemoveRecent(string path)
        {
        }

        public void SetTheme(string theme) => Current.Theme = theme;

        public void SetGeocodioApiKey(string apiKey) => Current.GeocodioApiKey = apiKey?.Trim() ?? string.Empty;

        public void Save()
        {
        }
    }
}
