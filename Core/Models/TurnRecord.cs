namespace Core.Models;

public sealed record TurnRecord(
    int TurnNumber,
    int ActionNumber,
    string Actor,
    string Target,
    string Action,
    int Damage,
    int TargetHealthAfter,
    DateTimeOffset Timestamp);
