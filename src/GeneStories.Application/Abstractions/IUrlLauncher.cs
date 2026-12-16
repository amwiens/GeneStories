namespace GeneStories.Application.Abstractions;

/// <summary>
/// Opens a web address using the host platform's default browser.
/// </summary>
public interface IUrlLauncher
{
    Task OpenAsync(string url);
}
