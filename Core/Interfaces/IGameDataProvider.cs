using Core.Models;

namespace Core.Interfaces;

public interface IGameDataProvider
{
    Task<IReadOnlyList<string>> GetCharacterNamesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<string>> GetItemNamesAsync(CancellationToken cancellationToken = default);
    Task<Character> GetCharacterAsync(string id, CancellationToken cancellationToken = default);
    Task<Item> GetItemAsync(string id, CancellationToken cancellationToken = default);
}
