using Core.Models;
using Core.Patterns;
using Core.Systems;

namespace Tests;

public class BattleSystemTests
{
    [Fact]
    public void PhysicalAttack_AppliesArmorAndResistance()
    {
        var attacker = new Character { Name = "Hero", Damage = 100, DamageModifier = 1 };
        var target = new Character { Name = "Enemy", MaxHealth = 500, Health = 500, Armor = 20, Resist = 0.25 };
        var result = new CharacterMediator().Attack(attacker, target, new BasicAttackStrategy());
        Assert.Equal(60, result.AppliedDamage);
        Assert.Equal(440, target.Health);
    }

    [Fact]
    public void MagicalAttack_IgnoresArmorAndUsesResistancePenetration()
    {
        var attacker = new Character { Name = "Mage", MagicDamage = 100, ResistancePenetration = 0.2 };
        var target = new Character { Name = "Enemy", MaxHealth = 500, Health = 500, Armor = 90, Resist = 0.5 };
        var result = new CharacterMediator().Attack(attacker, target, new AbilityAttackStrategy());
        Assert.Equal(70, result.AppliedDamage);
    }

    [Fact]
    public void TurnBasedGame_UsesSpeedAndStoresHistory()
    {
        var fast = new Character { Name = "Fast", MaxHealth = 500, Health = 500, Speed = 200, Damage = 10 };
        var slow = new Character { Name = "Slow", MaxHealth = 500, Health = 500, Speed = 100, Damage = 10 };
        var game = new TurnBasedGame(fast, slow);
        Assert.Same(fast, game.CurrentActor);
        game.ExecuteAction(fast, slow, new BasicAttackStrategy());
        Assert.Same(fast, game.CurrentActor);
        game.ExecuteAction(fast, slow, new BasicAttackStrategy());
        Assert.Same(slow, game.CurrentActor);
        game.ExecuteAction(slow, fast, new BasicAttackStrategy());
        Assert.Equal(3, game.History.Count);
        Assert.Equal(2, game.TurnNumber);
    }
}
