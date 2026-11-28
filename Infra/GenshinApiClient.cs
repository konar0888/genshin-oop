using System.Net;
using System.Net.Http.Json;
using Core.Interfaces;
using Core.Models;
using Data;

namespace Infra;

public sealed class GenshinApiClient : IGameDataProvider
{
    private static readonly string[] BaseUrls =
    {
        Environment.GetEnvironmentVariable("GENSHIN_API_BASE_URL")?.TrimEnd('/')
            ?? "https://genshin.jmp.blue",
        "https://api.genshin.dev"
    };

    private readonly HttpClient _httpClient;
    private readonly IGameDataProvider? _fallback;

    public GenshinApiClient(HttpClient? httpClient = null, IGameDataProvider? fallback = null)
    {
        _fallback = fallback;
        _httpClient = httpClient ?? new HttpClient();
        _httpClient.Timeout = TimeSpan.FromSeconds(10);
        _httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("OOP-Practical/1.0");
    }

    public Task<IReadOnlyList<string>> GetCharacterNamesAsync(
        CancellationToken cancellationToken = default)
        => WithFallbackAsync(
            () => GetNamesAsync("characters", cancellationToken),
            f => f.GetCharacterNamesAsync(cancellationToken),
            cancellationToken);

    public Task<IReadOnlyList<string>> GetItemNamesAsync(
        CancellationToken cancellationToken = default)
        => WithFallbackAsync(
            () => GetNamesAsync("weapons", cancellationToken),
            f => f.GetItemNamesAsync(cancellationToken),
            cancellationToken);

    public Task<Character> GetCharacterAsync(
        string id,
        CancellationToken cancellationToken = default)
        => WithFallbackAsync(
            () => GetAsync<Character, GenshinCharacterDto>(
                $"characters/{Uri.EscapeDataString(id)}?lang=en",
                MapCharacter,
                $"персонажа '{id}'",
                cancellationToken),
            f => f.GetCharacterAsync(id, cancellationToken),
            cancellationToken);

    public Task<Item> GetItemAsync(
        string id,
        CancellationToken cancellationToken = default)
        => WithFallbackAsync(
            () => GetAsync<Item, GenshinWeaponDto>(
                $"weapons/{Uri.EscapeDataString(id)}?lang=en",
                MapItem,
                $"зброю '{id}'",
                cancellationToken),
            f => f.GetItemAsync(id, cancellationToken),
            cancellationToken);

    private async Task<T> WithFallbackAsync<T>(
        Func<Task<T>> primary,
        Func<IGameDataProvider, Task<T>> secondary,
        CancellationToken cancellationToken)
    {
        try
        {
            return await primary();
        }
        catch (InvalidOperationException primaryError)
            when (_fallback is not null && !cancellationToken.IsCancellationRequested)
        {
            try
            {
                return await secondary(_fallback);
            }
            catch (Exception fallbackError) when (fallbackError is not OperationCanceledException)
            {
                throw new InvalidOperationException(
                    $"{primaryError.Message} Резервне джерело (GitHub): {fallbackError.Message}",
                    fallbackError);
            }
        }
    }

    private async Task<IReadOnlyList<string>> GetNamesAsync(
        string endpoint,
        CancellationToken cancellationToken)
    {
        Exception? lastError = null;

        foreach (var baseUrl in BaseUrls.Where(x => !string.IsNullOrWhiteSpace(x)))
        {
            try
            {
                using var response = await _httpClient.GetAsync(
                    $"{baseUrl.TrimEnd('/')}/{endpoint}", cancellationToken);

                if (response.StatusCode == HttpStatusCode.NotFound)
                    continue;

                if (!response.IsSuccessStatusCode)
                {
                    lastError = new InvalidOperationException(
                        $"API повернув HTTP {(int)response.StatusCode} ({response.ReasonPhrase}).");
                    continue;
                }

                var result = await response.Content.ReadFromJsonAsync<List<string>>(
                    cancellationToken: cancellationToken);

                return result ?? new List<string>();
            }
            catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                lastError = new InvalidOperationException(
                    "API не відповів протягом 10 секунд.");
            }
            catch (HttpRequestException ex)
            {
                lastError = ex;
            }
        }

        throw CreateConnectionError(lastError);
    }

    private async Task<TResult> GetAsync<TResult, TDto>(
        string path,
        Func<TDto, TResult> mapper,
        string objectDescription,
        CancellationToken cancellationToken)
    {
        Exception? lastError = null;

        foreach (var baseUrl in BaseUrls.Where(x => !string.IsNullOrWhiteSpace(x)))
        {
            try
            {
                using var response = await _httpClient.GetAsync(
                    $"{baseUrl.TrimEnd('/')}/{path}", cancellationToken);

                if (response.StatusCode == HttpStatusCode.NotFound)
                {
                    lastError = new InvalidOperationException(
                        $"API не знайшов {objectDescription}. Перевірте ID (наприклад, amber або aquila-favonia).");
                    continue;
                }

                if (!response.IsSuccessStatusCode)
                {
                    lastError = new InvalidOperationException(
                        $"API повернув HTTP {(int)response.StatusCode} ({response.ReasonPhrase}).");
                    continue;
                }

                var dto = await response.Content.ReadFromJsonAsync<TDto>(
                    cancellationToken: cancellationToken);

                if (dto is null)
                    throw new InvalidOperationException(
                        $"API повернув порожню відповідь для {objectDescription}.");

                return mapper(dto);
            }
            catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                lastError = new InvalidOperationException(
                    "API не відповів протягом 10 секунд.");
            }
            catch (HttpRequestException ex)
            {
                lastError = ex;
            }
        }

        throw lastError as InvalidOperationException
              ?? CreateConnectionError(lastError);
    }

    private static InvalidOperationException CreateConnectionError(Exception? inner)
        => new(
            "Не вдалося підключитися до Genshin API. Перевірте Інтернет, " +
            "VPN/проксі або доступність genshin.jmp.blue.",
            inner);

    internal static Character MapCharacter(GenshinCharacterDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
            throw new InvalidOperationException("API не повернув ім'я персонажа.");

        var rarity = Math.Clamp(dto.Rarity, 1, 5);
        var abilities = (dto.SkillTalents ?? new())
            .Where(x => !string.IsNullOrWhiteSpace(x.Name))
            .Select(x => new Ability
            {
                Name = x.Name!,
                Description = x.Description ?? "",
                Damage = 40 + rarity * 20
            })
            .ToList();

        return new Character
        {
            Name = dto.Name,
            Description = dto.Description ?? "",
            Vision = dto.Vision ?? "Unknown",
            WeaponType = dto.Weapon ?? "Unknown",
            Nation = dto.Nation ?? "Unknown",
            Rarity = rarity,
            MaxHealth = 700 + rarity * 250,
            Health = 700 + rarity * 250,
            Damage = 80 + rarity * 15,
            MagicDamage = 100 + rarity * 20,
            Armor = 5 + rarity * 3,
            Resist = 0.05,
            Speed = 90 + rarity * 5,
            Abilities = abilities
        };
    }

    internal static Item MapItem(GenshinWeaponDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
            throw new InvalidOperationException("API не повернув назву зброї.");

        var rarity = Math.Clamp(dto.Rarity, 1, 5);

        return new Item
        {
            Name = dto.Name,
            Description = dto.Description ?? "",
            Type = dto.Type ?? "Unknown",
            Rarity = rarity,
            Power = 25 + rarity * 15
        };
    }
}
