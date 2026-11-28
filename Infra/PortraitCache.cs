namespace Infra;

public sealed class PortraitCache
{
    private readonly HttpClient _http;

    public string Folder { get; }

    public PortraitCache(string? folder = null, HttpClient? http = null)
    {
        Folder = folder ?? Path.Combine(AppContext.BaseDirectory, "cache", "portraits");
        Directory.CreateDirectory(Folder);
        _http = http ?? new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
    }

    public string? FindLocal(string key)
    {
        var name = ToFileName(key);
        return Directory.EnumerateFiles(Folder, name + ".*").FirstOrDefault();
    }

    public async Task<string?> GetOrDownloadAsync(string key, string? url, CancellationToken ct = default)
    {
        var existing = FindLocal(key);
        if (existing is not null) return existing;
        if (string.IsNullOrWhiteSpace(url)) return null;

        try
        {
            using var response = await _http.GetAsync(url, ct);
            if (!response.IsSuccessStatusCode) return null;

            var ext = response.Content.Headers.ContentType?.MediaType switch
            {
                "image/jpeg" => ".jpg",
                "image/webp" => ".webp",
                _ => ".png"
            };
            var path = Path.Combine(Folder, ToFileName(key) + ext);
            var bytes = await response.Content.ReadAsByteArrayAsync(ct);
            await File.WriteAllBytesAsync(path, bytes, ct);
            return path;
        }
        catch (HttpRequestException) { return null; }
        catch (InvalidOperationException) { return null; }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested) { return null; }
    }

    private static string ToFileName(string key)
    {
        var bad = Path.GetInvalidFileNameChars();
        return new string(key.Trim().ToLowerInvariant()
            .Select(c => bad.Contains(c) || c == ' ' ? '-' : c).ToArray());
    }
}
