using System.Text.Json;
using Data.Models;

namespace Data;

public class JsonRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    private readonly string _filePath;

    public JsonRepository(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            throw new ArgumentException("Шлях до файлу не може бути порожнім.", nameof(filePath));

        _filePath = Path.GetFullPath(filePath);
    }

    public string FilePath => _filePath;
    public bool Exists => File.Exists(_filePath);

    public void Save(RepositoryData data)
    {
        ArgumentNullException.ThrowIfNull(data);

        var directory = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        var json = JsonSerializer.Serialize(data, JsonOptions);
        var temporaryPath = _filePath + ".tmp";

        try
        {
            File.WriteAllText(temporaryPath, json);
            File.Move(temporaryPath, _filePath, true);
        }
        finally
        {
            if (File.Exists(temporaryPath))
                File.Delete(temporaryPath);
        }
    }

    public RepositoryData Load()
    {
        if (!File.Exists(_filePath))
            return new RepositoryData();

        var json = File.ReadAllText(_filePath);
        var data = JsonSerializer.Deserialize<RepositoryData>(json, JsonOptions)
                   ?? new RepositoryData();

        data.Characters ??= new();
        data.Items ??= new();
        data.Documents ??= new();
        data.GameResults ??= new();

        return data;
    }
}
