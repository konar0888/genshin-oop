namespace Data.Models;

public class RepositoryData
{
    public List<CharacterData> Characters { get; set; } = new();
    public List<ItemData> Items { get; set; } = new();
    public List<DocumentData> Documents { get; set; } = new();
    public List<string> GameResults { get; set; } = new();
}
