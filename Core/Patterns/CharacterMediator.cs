using Core.Models;

namespace Core.Patterns;

public sealed class CharacterMediator
{
    public DamageResult Attack(Character attacker, Character target, IAttackStrategy strategy)
    {
        ArgumentNullException.ThrowIfNull(attacker);
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(strategy);
        if (!attacker.IsAlive) throw new InvalidOperationException("Персонаж, який атакує, переможений.");
        if (!target.IsAlive) throw new InvalidOperationException("Ціль уже переможена.");
        var rawDamage = Math.Max(0, strategy.GetBaseDamage(attacker) * attacker.DamageModifier);
        var defense = strategy.DamageType == DamageType.Physical ? Math.Max(0, target.Armor) : 0;
        var afterDefense = Math.Max(0, rawDamage - defense);
        var effectiveResist = Math.Clamp(target.Resist - attacker.ResistancePenetration, 0, 1);
        var finalDamage = afterDefense * (1 - effectiveResist) * (1 - Math.Clamp(target.DamageReduction, 0, 1));
        var appliedDamage = Math.Max(0, (int)Math.Round(finalDamage, MidpointRounding.AwayFromZero));
        target.TakeDamage(appliedDamage);
        return new DamageResult(attacker.Name, target.Name, strategy.Name, rawDamage, afterDefense, appliedDamage, target.Health, DateTimeOffset.UtcNow);
    }
}
