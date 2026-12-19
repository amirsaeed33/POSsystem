using System.Text.Json;

namespace desktop_pos.Services;

public static class AppConfig
{
    public static string ApiBaseUrl { get; private set; } = "https://localhost:44311";

    public static string? FallbackApiBaseUrl { get; private set; } = "https://aljannatapp.com";

    public static string? ActiveApiBaseUrl { get; private set; }

    public static IReadOnlyList<string> ApiBaseUrls
    {
        get
        {
            var urls = new List<string>();
            AddUrl(urls, ApiBaseUrl);
            AddUrl(urls, FallbackApiBaseUrl);
            return urls;
        }
    }

    public static void RememberActiveApiBaseUrl(string baseUrl)
    {
        if (!string.IsNullOrWhiteSpace(baseUrl))
        {
            ActiveApiBaseUrl = baseUrl.Trim().TrimEnd('/');
        }
    }

    public static string ResolveMediaUrl(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return string.Empty;
        }

        if (path.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
        {
            return path;
        }

        var baseUrl = ActiveApiBaseUrl ?? ApiBaseUrl;
        return $"{baseUrl.TrimEnd('/')}/{path.TrimStart('/')}";
    }

    public static void Load()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
        if (!File.Exists(path))
        {
            return;
        }

        using var stream = File.OpenRead(path);
        using var document = JsonDocument.Parse(stream);
        ApiBaseUrl = ReadUrl(document.RootElement, "ApiBaseUrl") ?? ApiBaseUrl;
        FallbackApiBaseUrl = ReadUrl(document.RootElement, "FallbackApiBaseUrl") ?? FallbackApiBaseUrl;
    }

    private static string? ReadUrl(JsonElement root, string propertyName)
    {
        if (!root.TryGetProperty(propertyName, out var value))
        {
            return null;
        }

        var text = value.GetString();
        return string.IsNullOrWhiteSpace(text) ? null : text.Trim().TrimEnd('/');
    }

    private static void AddUrl(List<string> urls, string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return;
        }

        var normalized = url.Trim().TrimEnd('/');
        if (!urls.Contains(normalized, StringComparer.OrdinalIgnoreCase))
        {
            urls.Add(normalized);
        }
    }
}
