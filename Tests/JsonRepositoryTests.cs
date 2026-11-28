using Data;
using Data.Models;

namespace Tests;

public class JsonRepositoryTests
{
    [Fact]
    public void SaveAndLoad_PreservesRepositoryData()
    {
        var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var filePath = Path.Combine(directory, "repository.json");
        var repository = new JsonRepository(filePath);
        var expected = new RepositoryData
        {
            Characters = new()
            {
                new CharacterData { Name = "Arden", Health = 750, MaxHealth = 1000, ImageUrl = "https://example.com/arden.png" }
            },
            Items = new() { new ItemData { Name = "Sword", Power = 50 } },
            Documents = new() { new DocumentData { Title = "Notes", Paragraphs = new() { "First", "Second" } } },
            GameResults = new() { "Arden won" }
        };

        try
        {
            repository.Save(expected);
            var actual = repository.Load();

            Assert.True(repository.Exists);
            Assert.Equal("Arden", actual.Characters[0].Name);
            Assert.Equal(750, actual.Characters[0].Health);
            Assert.Equal("https://example.com/arden.png", actual.Characters[0].ImageUrl);
            Assert.Equal("Sword", actual.Items[0].Name);
            Assert.Equal("Second", actual.Documents[0].Paragraphs[1]);
            Assert.Equal("Arden won", actual.GameResults[0]);
        }
        finally
        {
            if (Directory.Exists(directory))
                Directory.Delete(directory, true);
        }
    }

    [Fact]
    public void Load_WhenFileDoesNotExist_ReturnsEmptyRepository()
    {
        var filePath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "repository.json");
        var repository = new JsonRepository(filePath);

        var data = repository.Load();

        Assert.Empty(data.Characters);
        Assert.Empty(data.Items);
        Assert.Empty(data.Documents);
        Assert.Empty(data.GameResults);
    }
}
