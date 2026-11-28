namespace Core.Interfaces;

public interface IRepositoryState
{
    List<Core.Models.Character> Characters { get; set; }
    List<Core.Models.Document> Documents { get; set; }
}