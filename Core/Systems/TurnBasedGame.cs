using Core.Models;
using Core.Patterns;

namespace Core.Systems;

public sealed class TurnBasedGame
{
    private readonly CharacterMediator _mediator = new();
    private readonly List<Character> _participants;
    private readonly List<TurnRecord> _history = new();
    private int _turnNumber;
    private int _actionNumber;

    public IReadOnlyList<Character> Participants => _participants;
    public IReadOnlyList<TurnRecord> History => _history;
    public int TurnNumber => _turnNumber;
    public int ActionNumber => _actionNumber;
    public bool IsFinished => _participants.Count(x => x.IsAlive) <= 1;
    public Character? Winner => IsFinished ? _participants.FirstOrDefault(x => x.IsAlive) : null;
    public Character CurrentActor => GetActionOrder()[_actionNumber % GetActionOrder().Count];

    public TurnBasedGame(Character first, Character second)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);
        if (ReferenceEquals(first, second)) throw new ArgumentException("Потрібні два різні персонажі.");
        if (!first.IsAlive || !second.IsAlive) throw new ArgumentException("Учасники повинні бути живими.");
        _participants = new List<Character> { first, second };
        _turnNumber = 1;
    }

    public DamageResult ExecuteAction(Character actor, Character target, IAttackStrategy strategy)
    {
        if (IsFinished) throw new InvalidOperationException("Гра вже завершена.");
        if (!_participants.Contains(actor) || !_participants.Contains(target) || ReferenceEquals(actor, target))
            throw new ArgumentException("Некоректні учасники бою.");
        if (!ReferenceEquals(actor, CurrentActor)) throw new InvalidOperationException("Зараз не хід цього персонажа.");
        var result = _mediator.Attack(actor, target, strategy);
        _history.Add(new TurnRecord(_turnNumber, _actionNumber + 1, actor.Name, target.Name, strategy.Name,
            result.AppliedDamage, result.RemainingHealth, result.Timestamp));
        Advance();
        return result;
    }

    public IReadOnlyList<Character> GetActionOrder()
    {
        var living = _participants.Where(x => x.IsAlive).OrderByDescending(x => x.Speed).ToList();
        if (living.Count == 0) return _participants;
        return living.SelectMany(x => Enumerable.Repeat(x, Math.Max(1, (int)(x.Speed / 100)))).ToList();
    }

    public void RestoreHistory(IEnumerable<TurnRecord> records)
    {
        _history.Clear();
        _history.AddRange(records);
        if (_history.Count > 0)
        {
            _turnNumber = _history.Max(x => x.TurnNumber);
            _actionNumber = _history.Last().ActionNumber % Math.Max(1, GetActionOrder().Count);
        }
    }

    public void RestoreState(int turnNumber, int actionNumber, IEnumerable<TurnRecord> history)
    {
        _history.Clear();
        _history.AddRange(history);
        _turnNumber = Math.Max(1, turnNumber);
        _actionNumber = Math.Max(0, actionNumber);
    }

    private void Advance()
    {
        var order = GetActionOrder();
        if (_actionNumber + 1 >= order.Count)
        {
            _turnNumber++;
            _actionNumber = 0;
        }
        else
        {
            _actionNumber++;
        }
    }
}
