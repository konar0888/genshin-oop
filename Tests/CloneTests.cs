using Core.Models;

namespace Tests;

public class CloneTests
{
    private static Character MakeAmber() => new()
    {
        Name = "Amber",
        MaxHealth = 1200,
        Health = 900,
        Damage = 140,
        Speed = 110,
        Items = { new Item { Name = "Bow", Power = 50 } },
        Abilities = { new Ability { Name = "Baron Bunny", Damage = 120 } }
    };

    [Fact]
    public void Clone_CopiesAllStats()
    {
        var original = MakeAmber();

        var copy = original.Clone();

        Assert.NotSame(original, copy);
        Assert.Equal("Amber", copy.Name);
        Assert.Equal(1200, copy.MaxHealth);
        Assert.Equal(900, copy.Health);
        Assert.Equal(140, copy.Damage);
        Assert.Equal(110, copy.Speed);
        Assert.Equal("Bow", copy.EquippedItem?.Name);
        Assert.Equal("Baron Bunny", copy.Abilities[0].Name);
    }

    [Fact]
    public void Clone_DamageToCopy_DoesNotChangeOriginal()
    {
        var original = MakeAmber();
        var copy = original.Clone();

        copy.TakeDamage(500);

        Assert.Equal(400, copy.Health);
        Assert.Equal(900, original.Health);
    }

    [Fact]
    public void Clone_ListsAreIndependent()
    {
        var original = MakeAmber();
        var copy = original.Clone();

        copy.Items[0].Power = 999;
        copy.Abilities.Clear();

        Assert.Equal(50, original.Items[0].Power);
        Assert.Single(original.Abilities);
    }
}
