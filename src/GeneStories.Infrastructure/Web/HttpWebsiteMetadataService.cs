using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;
using GeneStories.Application.Abstractions;
using GeneStories.Application.Models;

namespace GeneStories.Infrastructure.Web;

/// <summary>
/// Fetches website metadata over HTTP for the library's lookup action.
/// </summary>
public sealed class HttpWebsiteMetadataService : IWebsiteMetadataService
{
    private static readonly HttpClient Client = CreateClient();
    private static readonly HtmlParser Parser = new();
    private static readonly string[] NoiseElements = ["script", "style", "nav", "footer", "aside", "iframe", "noscript"];
    private static readonly string[] NoiseSelectors =
    [
        "[role='navigation']",
        "[role='banner']",
        "[role='complementary']",
        "[class*='cookie']",
        "[class*='newsletter']",
        "[aria-hidden='true']",
    ];
    private static readonly string[] ContentSelectors = ["main", "article", "[role='main']", ".content", ".post-content"];

    public async Task<WebsitePageMetadata> GetPageMetadataAsync(Uri uri, CancellationToken cancellationToken = default)
    {
        var html = await FetchAsync(uri, cancellationToken);
        var doc = Parser.ParseDocument(html);

        foreach (var tag in NoiseElements)
            foreach (var element in doc.QuerySelectorAll(tag).ToList())
                element.Remove();

        foreach (var selector in NoiseSelectors)
            foreach (var element in doc.QuerySelectorAll(selector).ToList())
                element.Remove();

        return new WebsitePageMetadata(ExtractTitle(doc), ExtractContent(doc));
    }

    private async Task<string> FetchAsync(Uri uri, CancellationToken cancellationToken)
    {
        using var response = await Client.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        if (response.StatusCode == HttpStatusCode.Forbidden)
        {
            throw new InvalidOperationException(
                "This website refused the lookup request (403 Forbidden). Enter the details manually; some sites block automated requests.");
        }

        var contentType = response.Content.Headers.ContentType?.MediaType ?? string.Empty;
        if (!contentType.Contains("html", StringComparison.OrdinalIgnoreCase) &&
            !contentType.Contains("text", StringComparison.OrdinalIgnoreCase) &&
            !string.IsNullOrWhiteSpace(contentType))
            throw new InvalidOperationException($"The address did not return an HTML page ({contentType}).");

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStringAsync(cancellationToken);
    }

    private static string ExtractTitle(IHtmlDocument doc)
    {
        var title = doc.Title;
        if (string.IsNullOrWhiteSpace(title))
            title = doc.QuerySelector("meta[property='og:title']")?.GetAttribute("content");
        if (string.IsNullOrWhiteSpace(title))
            title = doc.QuerySelector("meta[name='twitter:title']")?.GetAttribute("content");
        if (string.IsNullOrWhiteSpace(title))
            title = doc.QuerySelector("h1")?.TextContent;

        title = NormalizeWhitespace(WebUtility.HtmlDecode(title ?? string.Empty));
        if (string.IsNullOrWhiteSpace(title))
            throw new InvalidOperationException("The page did not include a title.");

        return title.Length > 300 ? title[..300].Trim() : title;
    }

    private static string? ExtractContent(IHtmlDocument doc)
    {
        IElement? main = null;
        foreach (var selector in ContentSelectors)
        {
            main = doc.QuerySelector(selector);
            if (main is not null)
                break;
        }

        var text = main?.TextContent ?? string.Empty;
        if (text.Trim().Length < 500 && doc.Body is not null)
        {
            main = doc.Body;
            text = main.TextContent;
        }

        var cleaned = NormalizeContent(text);
        return string.IsNullOrWhiteSpace(cleaned) ? null : cleaned;
    }

    private static string NormalizeContent(string text)
    {
        var decoded = WebUtility.HtmlDecode(text ?? string.Empty).Replace("\r\n", "\n");
        var lines = decoded
            .Split('\n')
            .Select(line => Regex.Replace(line, @"[ \t]+", " ").Trim())
            .Where(line => !string.IsNullOrWhiteSpace(line))
            .ToList();

        var normalized = string.Join("\n\n", lines);
        if (normalized.Length > 4000)
            normalized = normalized[..4000].TrimEnd() + "...";
        return normalized.Trim();
    }

    private static string NormalizeWhitespace(string text)
        => Regex.Replace(text ?? string.Empty, @"\s+", " ").Trim();

    private static HttpClient CreateClient()
    {
        var handler = new HttpClientHandler
        {
            AllowAutoRedirect = true,
            MaxAutomaticRedirections = 5,
            AutomaticDecompression = DecompressionMethods.All,
        };

        var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(30) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd(
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36");
        client.DefaultRequestHeaders.Accept.ParseAdd("text/html,application/xhtml+xml,application/xml;q=0.9,*/*;q=0.8");
        return client;
    }
}
