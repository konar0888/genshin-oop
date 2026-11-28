using System.Text.Json;
using Data.Models;

namespace Data;

public sealed class GameSaveRepository
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public string Folder { get; }

    public GameSaveRepository(string? folder = null)
    {
        Folder = folder ?? Path.Combine(AppContext.BaseDirectory, "saves");
        Directory.CreateDirectory(Folder);
    }

    public string Save(GameSaveData data)
    {
        ArgumentNullException.ThrowIfNull(data);
        data.SavedAt = DateTimeOffset.Now;
        var path = Path.Combine(Folder, $"save_{data.SavedAt:yyyyMMdd_HHmmss_fff}.json");
        File.WriteAllText(path, JsonSerializer.Serialize(data, Options));
        return path;
    }

    public GameSaveData Load(string path)
    {
        var json = File.ReadAllText(path);
        return JsonSerializer.Deserialize<GameSaveData>(json, Options)
               ?? throw new InvalidOperationException("Файл сейву пошкоджений.");
    }

    public IReadOnlyList<string> List() =>
        Directory.EnumerateFiles(Folder, "save_*.json")
            .OrderByDescending(File.GetLastWriteTimeUtc)
            .ToList();

    public string? Latest() => List().FirstOrDefault();
}
