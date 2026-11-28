using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Core.Interfaces;
using Core.Models;
using Data;

namespace Infra;

public sealed class GitHubGenshinSource : IGameDataProvider
{
    private const string Repository = "genshindev/api";
    private static readonly string[] Branches = { "master", "main" };

    private readonly HttpClient _httpClient;

    public GitHubGenshinSource(HttpClient? httpClient = null)
    {
        _httpClient = httpClient ?? new HttpClient();
        _httpClient.Timeout = TimeSpan.FromSeconds(15);
        _httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("OOP-Practical/1.0");
    }

    public Task<IReadOnlyList<string>> GetCharacterNamesAsync(CancellationToken cancellationToken = default)
        => GetNamesAsync("characters", cancellationToken);

    public Task<IReadOnlyList<string>> GetItemNamesAsync(CancellationToken cancellationToken = default)
        => GetNamesAsync("weapons", cancellationToken);

    public async Task<Character> GetCharacterAsync(string id, CancellationToken cancellationToken = default)
    {
        var dto = await GetRawJsonAsync<GenshinCharacterDto>($"assets/data/characters/{id}/en.json", $"персонажа '{id}'", cancellationToken);
        var character = GenshinApiClient.MapCharacter(dto);
        character.ImageUrl = await FindImageAsync("characters", id, cancellationToken);
        return character;
    }

    public async Task<Item> GetItemAsync(string id, CancellationToken cancellationToken = default)
    {
        var dto = await GetRawJsonAsync<GenshinWeaponDto>($"assets/data/weapons/{id}/en.json", $"зброю '{id}'", cancellationToken);
        return GenshinApiClient.MapItem(dto);
    }

    private async Task<IReadOnlyList<string>> GetNamesAsync(string type, CancellationToken cancellationToken)
    {
        var entries = await GetContentsAsync($"assets/data/{type}", cancellationToken);
        return entries
            .Where(x => x.Type == "dir" && !string.IsNullOrWhiteSpace(x.Name))
            .Select(x => x.Name!)
            .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private async Task<string?> FindImageAsync(string type, string id, CancellationToken cancellationToken)
    {
        try
        {
            var files = await GetContentsAsync($"assets/images/{type}/{id}", cancellationToken);
            var preferred = new[] { "icon-big", "icon", "card", "portrait" };
            foreach (var name in preferred)
            {
                var match = files.FirstOrDefault(x =>
                    x.Type == "file" &&
                    string.Equals(Path.GetFileNameWithoutExtension(x.Name), name, StringComparison.OrdinalIgnoreCase) &&
                    !string.IsNullOrWhiteSpace(x.DownloadUrl));
                if (match is not null)
                    return match.DownloadUrl;
            }
            return files.FirstOrDefault(x => x.Type == "file" && !string.IsNullOrWhiteSpace(x.DownloadUrl))?.DownloadUrl;
        }
        catch (Exception ex) when (ex is HttpRequestException or InvalidOperationException or TaskCanceledException
                                   && !cancellationToken.IsCancellationRequested)
        {
            return null;
        }
    }

    private async Task<T> GetRawJsonAsync<T>(string path, string description, CancellationToken cancellationToken)
    {
        Exception? lastError = null;
        foreach (var branch in Branches)
        {
            try
            {
                using var response = await _httpClient.GetAsync(
                    $"https://raw.githubusercontent.com/{Repository}/{branch}/{path}", cancellationToken);

                if (response.StatusCode == HttpStatusCode.NotFound)
                {
                    lastError = new InvalidOperationException($"У резервному джерелі не знайдено {description}.");
                    continue;
                }

                response.EnsureSuccessStatusCode();
                var result = await response.Content.ReadFromJsonAsync<T>(cancellationToken: cancellationToken);
                return result ?? throw new InvalidOperationException($"Порожня відповідь для {description}.");
            }
            catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                lastError = new InvalidOperationException("GitHub не відповів вчасно.");
            }
            catch (HttpRequestException ex)
            {
                lastError = ex;
            }
        }
        throw lastError as InvalidOperationException
              ?? new InvalidOperationException("Не вдалося підключитися до GitHub.", lastError);
    }

    private async Task<List<GitHubEntry>> GetContentsAsync(string path, CancellationToken cancellationToken)
    {
        using var response = await _httpClient.GetAsync(
            $"https://api.github.com/repos/{Repository}/contents/{path}", cancellationToken);

        if (response.StatusCode == HttpStatusCode.Forbidden)
            throw new InvalidOperationException("Перевищено ліміт запитів до GitHub API. Спробуйте пізніше.");
        if (response.StatusCode == HttpStatusCode.NotFound)
            throw new InvalidOperationException($"У резервному джерелі немає '{path}'.");

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<List<GitHubEntry>>(cancellationToken: cancellationToken)
               ?? new List<GitHubEntry>();
    }

    private sealed class GitHubEntry
    {
        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [JsonPropertyName("type")]
        public string? Type { get; set; }

        [JsonPropertyName("download_url")]
        public string? DownloadUrl { get; set; }
    }
}
