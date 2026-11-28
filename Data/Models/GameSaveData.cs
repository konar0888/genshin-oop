using Core.Models;

namespace Data.Models;

public class GameSaveData
{
    public CharacterData First { get; set; } = new();
    public CharacterData Second { get; set; } = new();
    public int TurnNumber { get; set; } = 1;
    public int ActionNumber { get; set; }
    public List<TurnRecord> History { get; set; } = new();
    public DateTimeOffset SavedAt { get; set; }
}
