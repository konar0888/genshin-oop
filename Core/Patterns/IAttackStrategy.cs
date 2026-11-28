using Core.Models;

namespace Core.Patterns;

public interface IAttackStrategy
{
    string Name { get; }
    DamageType DamageType { get; }
    double GetBaseDamage(Character attacker);
}

public enum DamageType
{
    Physical,
    Magical
}

public sealed class BasicAttackStrategy : IAttackStrategy
{
    public string Name => "Звичайна атака";
    public DamageType DamageType => DamageType.Physical;
    public double GetBaseDamage(Character attacker) => attacker.Damage + (attacker.EquippedItem?.Power ?? 0);
}

public sealed class AbilityAttackStrategy : IAttackStrategy
{
    private readonly int _abilityIndex;
    public AbilityAttackStrategy(int abilityIndex = 0) => _abilityIndex = abilityIndex;
    public string Name => "Здібність";
    public DamageType DamageType => DamageType.Magical;
    public double GetBaseDamage(Character attacker) => attacker.Abilities.ElementAtOrDefault(_abilityIndex)?.Damage ?? attacker.MagicDamage;
}
