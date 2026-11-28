using Core.Models;

namespace Tests;

public class CharacterTests
{
    [Fact]
    public void TakeDamage_ReducesHealth()
    {
        var character = new Character { Name = "Amber", Health = 100 };

        character.TakeDamage(35);

        Assert.Equal(65, character.Health);
    }

    [Fact]
    public void TakeDamage_DoesNotMakeHealthNegative()
    {
        var character = new Character { Name = "Amber", Health = 50 };

        character.TakeDamage(100);

        Assert.Equal(0, character.Health);
    }

    [Fact]
    public void TakeDamage_RejectsNegativeDamage()
    {
        var character = new Character { Name = "Amber", Health = 50 };

        Assert.Throws<ArgumentOutOfRangeException>(() => character.TakeDamage(-1));
    }

    [Fact]
    public void Equip_ReplacesPreviousItem()
    {
        var character = new Character { Name = "Amber" };
        character.Equip(new Item { Name = "Bow A", Power = 20 });
        character.Equip(new Item { Name = "Bow B", Power = 40 });

        Assert.Single(character.Items);
        Assert.Equal("Bow B", character.EquippedItem!.Name);
    }

    [Fact]
    public void ToDisplayString_ContainsMainCharacterData()
    {
        var character = new Character
        {
            Name = "Amber",
            Health = 100,
            Rarity = 4,
            Vision = "Pyro",
            WeaponType = "Bow",
            Nation = "Mondstadt"
        };

        var result = character.ToDisplayString();

        Assert.Contains("Amber", result);
        Assert.Contains("100", result);
        Assert.Contains("Pyro", result);
        Assert.Contains("Mondstadt", result);
    }
}
