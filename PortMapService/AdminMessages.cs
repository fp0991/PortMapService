using System.Net.Sockets;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace PortMapService;

internal static partial class AdminMessages
{
    private const string DefaultLanguage = "zh-CN";
    private static readonly string[] Languages = ["en", "fr", "ja", "ko", "zh-CN", "zh-TW", "it", "es"];
    private static readonly Catalog Messages = LoadCatalog();

    public static ReadOnlyMemory<byte> BrowserCatalogScript => Messages.BrowserScript;

    public static string GetLanguage(HttpContext context)
    {
        var language = DefaultLanguage;
        var highestQuality = 0.0;
        try
        {
            foreach (var candidate in context.Request.GetTypedHeaders().AcceptLanguage)
            {
                var quality = candidate.Quality.GetValueOrDefault(1);
                if (quality <= highestQuality || NormalizeLanguage(candidate.Value.ToString()) is not { } supported)
                    continue;
                language = supported;
                highestQuality = quality;
            }
        }
        catch (FormatException) { }
        return language;
    }

    private static string? NormalizeLanguage(string tag)
    {
        tag = tag.ToLowerInvariant();
        var parts = tag.Split('-');
        return parts[0] switch
        {
            "zh" when parts.Contains("hant") || parts.Contains("tw") || parts.Contains("hk") || parts.Contains("mo") => "zh-TW",
            "zh" or "*" => DefaultLanguage,
            "en" or "fr" or "ja" or "ko" or "it" or "es" => parts[0],
            _ => null
        };
    }

    public static string Translate(string language, AdminIssue issue)
    {
        var index = Array.IndexOf(Languages, language);
        return Format(index >= 0 ? index : Array.IndexOf(Languages, DefaultLanguage), issue);
    }

    private static string Format(int index, AdminIssue issue)
    {
        if (!Messages.Text.TryGetValue(issue.Code, out var entry))
            entry = Messages.Text["errorInternal"];

        return Placeholder().Replace(entry.Translations[index], match =>
        {
            var name = match.Groups[1].Value;
            var argument = Array.IndexOf(entry.Parameters, name);
            return argument >= 0 && argument < issue.Args.Length ? issue.Args[argument] : "";
        });
    }

    public static Task WriteError(HttpContext context, int statusCode, AdminIssue issue)
    {
        var language = GetLanguage(context);
        context.Response.StatusCode = statusCode;
        context.Response.Headers.ContentLanguage = language;
        return context.Response.WriteAsJsonAsync(new ApiError(Translate(language, issue), issue),
            PortMapJsonContext.Default.ApiError, contentType: null, cancellationToken: context.RequestAborted);
    }

    private static Catalog LoadCatalog()
    {
        using var resource = typeof(AdminMessages).Assembly.GetManifestResourceStream("PortMapService.AdminErrorCatalog.json")
            ?? throw new InvalidOperationException("Missing embedded admin error catalog.");
        using var buffer = new MemoryStream();
        resource.CopyTo(buffer);
        using var document = JsonDocument.Parse(buffer.ToArray());
        var text = new Dictionary<string, CatalogEntry>(StringComparer.Ordinal);
        foreach (var item in document.RootElement.EnumerateObject())
        {
            var translations = item.Value.EnumerateArray().Select(value => value.GetString()!).ToArray();
            var parameters = Placeholder().Matches(translations[0]).Select(match => match.Groups[1].Value)
                .Distinct(StringComparer.Ordinal).ToArray();
            text.Add(item.Name, new CatalogEntry(parameters, translations));
        }

        using var script = new MemoryStream();
        script.Write("globalThis.portMapErrorRows = "u8);
        buffer.WriteTo(script);
        script.Write(";\n"u8);
        return new Catalog(text, script.ToArray());
    }

    [GeneratedRegex(@"\{([a-zA-Z][a-zA-Z0-9]*)\}")]
    private static partial Regex Placeholder();

    private sealed record Catalog(Dictionary<string, CatalogEntry> Text, byte[] BrowserScript);
    private sealed record CatalogEntry(string[] Parameters, string[] Translations);
}

internal sealed record AdminIssue(string Code, params string[] Args);

internal interface IAdminIssueException
{
    AdminIssue? Issue { get; }
}

internal sealed class AdminValidationException(string message, AdminIssue issue) : ArgumentException(message), IAdminIssueException
{
    public AdminIssue Issue { get; } = issue;
}

internal sealed class AdminListenException(string message, AdminIssue issue, SocketException inner) : IOException(message, inner), IAdminIssueException
{
    public AdminIssue Issue { get; } = issue;
}
