using Core.Models;
using Infra;

namespace Tests;

public class RepositoryMapperTests
{
    [Fact]
    public void ToDataAndFromData_PreservesCharacterAndItem()
    {
        var characters = new List<Character>
        {
            new Character
            {
                Name = "Amber",
                Description = "A description",
                Vision = "Pyro",
                WeaponType = "Bow",
                Nation = "Mondstadt",
                Rarity = 4,
                Health = 1700,
                Items = new()
                {
                    new Item
                    {
                        Name = "Bow",
                        Type = "Bow",
                        Rarity = 4,
                        Power = 85
                    }
                },
                Abilities = new()
                {
                    new Ability
                    {
                        Name = "Skill",
                        Description = "Fire",
                        Damage = 120
                    }
                }
            }
        };

        var items = new List<Item>
        {
            new Item { Name = "Bow", Type = "Bow", Rarity = 4, Power = 85 }
        };

        var documents = new List<Document>
        {
            new Document
            {
                Title = "Test",
                Paragraphs = new() { new Paragraph { Text = "Hello" } }
            }
        };

        var data = RepositoryMapper.ToData(characters, items, documents);
        var restored = RepositoryMapper.FromData(data);

        Assert.Equal("Amber", restored.Item1[0].Name);
        Assert.Equal("Pyro", restored.Item1[0].Vision);
        Assert.Equal("Bow", restored.Item1[0].EquippedItem!.Name);
        Assert.Equal(85, restored.Item2[0].Power);
        Assert.Equal("Hello", restored.Item3[0].Paragraphs[0].Text);
    }
}
