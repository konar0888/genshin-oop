namespace Core.Models;

public sealed record DamageResult(
    string Attacker,
    string Target,
    string AttackName,
    double RawDamage,
    double AfterDefense,
    int AppliedDamage,
    int RemainingHealth,
    DateTimeOffset Timestamp);
