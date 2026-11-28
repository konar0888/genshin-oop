using Core.Models;
using Core.Systems;

namespace Tests;

public class GameSystemTests
{
    private static GameSystem CreateSystem(FakeDisplayer displayer)
    {
        return new GameSystem(
            displayer,
            new List<Character>
            {
                new Character
                {
                    Name = "Amber",
                    Health = 100,
                    Rarity = 4,
                    Vision = "Pyro",
                    WeaponType = "Bow"
                }
            },
            new List<Item>
            {
                new Item
                {
                    Name = "Test Bow",
                    Type = "Bow",
                    Rarity = 4,
                    Power = 80
                }
            });
    }

    [Fact]
    public void CreateVirtualCharacter_CreatesCopy()
    {
        var displayer = new FakeDisplayer();
        var system = CreateSystem(displayer);

        var character = system.CreateVirtualCharacter("Amber");

        Assert.NotNull(character);
        Assert.Equal(2, system.Characters.Count);
        Assert.NotSame(system.Characters[0], character);
        Assert.Equal("Amber", character!.Name);
    }

    [Fact]
    public void CreateVirtualCharacter_UnknownTemplate_ReturnsNull()
    {
        var displayer = new FakeDisplayer();
        var system = CreateSystem(displayer);

        var character = system.CreateVirtualCharacter("Unknown");

        Assert.Null(character);
        Assert.Single(system.Characters);
    }

    [Fact]
    public void EquipItem_EquipsWeaponToVirtualCharacter()
    {
        var displayer = new FakeDisplayer();
        var system = CreateSystem(displayer);
        system.CreateVirtualCharacter("Amber");

        var success = system.EquipItem("Amber", "Test Bow");

        Assert.True(success);
        Assert.Equal("Test Bow", system.Characters.Last().EquippedItem!.Name);
    }

    [Fact]
    public void DamageCharacter_UpdatesHealth()
    {
        var displayer = new FakeDisplayer();
        var system = CreateSystem(displayer);

        var success = system.DamageCharacter("Amber", 20);

        Assert.True(success);
        Assert.Equal(80, system.Characters[0].Health);
    }
}
