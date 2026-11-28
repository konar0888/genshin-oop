using Core.Interfaces;
using Core.Models;
using Core.Patterns;
using Core.Systems;
using Data;
using Data.Models;

namespace Infra;

public sealed class GameSessionService
{
    private readonly GameSaveRepository _saves;
    private readonly IDisplayer _output;

    public TurnBasedGame? Session { get; private set; }
    public Character? First { get; private set; }
    public Character? Second { get; private set; }
    public bool IsRunning => Session is not null && !Session.IsFinished;

    public event Action<string>? Finished;

    public GameSessionService(GameSaveRepository saves, IDisplayer output)
    {
        _saves = saves;
        _output = output;
    }

    public void Start(Character a, Character b)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);
        First = a.Clone();
        First.Health = First.MaxHealth;
        Second = b.Clone();
        Second.Health = Second.MaxHealth;
        Session = new TurnBasedGame(First, Second);
        _output.DisplayText($"Бій: {First.Name} проти {Second.Name}. Першим ходить той, хто швидший.");
        PrintStatus();
    }

    public void Act(string action)
    {
        if (Session is null || First is null || Second is null)
        {
            _output.DisplayText("Спочатку почніть гру або завантажте сейв.");
            return;
        }
        if (Session.IsFinished)
        {
            _output.DisplayText("Бій уже закінчився.");
            return;
        }

        IAttackStrategy strategy = action.Equals("ability", StringComparison.OrdinalIgnoreCase)
            ? new AbilityAttackStrategy()
            : new BasicAttackStrategy();
        var actor = Session.CurrentActor;
        var target = ReferenceEquals(actor, First) ? Second : First;
        var r = Session.ExecuteAction(actor, target, strategy);

        _output.DisplayText($"{r.Attacker} → {r.Target}: {r.AttackName}, шкода {r.AppliedDamage}. У {r.Target} лишилось {r.RemainingHealth} HP.");

        if (Session.IsFinished)
        {
            var text = Session.Winner is null ? "Нічия." : $"Переміг {Session.Winner.Name}!";
            _output.DisplayText(text);
            Finished?.Invoke($"{text} {First.Name}: {First.Health} HP; {Second.Name}: {Second.Health} HP; {DateTimeOffset.Now:g}");
        }
        else
        {
            PrintStatus();
        }
    }

    public void PrintStatus()
    {
        if (Session is null || First is null || Second is null) return;
        _output.DisplayText($"Хід {Session.TurnNumber}. {First.Name}: {First.Health}/{First.MaxHealth} | {Second.Name}: {Second.Health}/{Second.MaxHealth}. Зараз ходить {Session.CurrentActor.Name}.");
    }

    public void PrintHistory()
    {
        if (Session is null || Session.History.Count == 0)
        {
            _output.DisplayText("Історія порожня.");
            return;
        }
        foreach (var h in Session.History)
            _output.DisplayText($"Хід {h.TurnNumber}.{h.ActionNumber}: {h.Actor} → {h.Target}, {h.Action}, шкода {h.Damage}, HP цілі {h.TargetHealthAfter}");
    }

    public string? Save()
    {
        if (!IsRunning || First is null || Second is null)
        {
            _output.DisplayText("Немає активного бою, зберігати нічого.");
            return null;
        }
        var path = _saves.Save(new GameSaveData
        {
            First = RepositoryMapper.CharacterToData(First),
            Second = RepositoryMapper.CharacterToData(Second),
            TurnNumber = Session!.TurnNumber,
            ActionNumber = Session.ActionNumber,
            History = Session.History.ToList()
        });
        _output.DisplayText($"Збережено: {Path.GetFileName(path)}");
        return path;
    }

    public bool Load(string? path = null)
    {
        path ??= _saves.Latest();
        if (path is null)
        {
            _output.DisplayText("Сейвів ще немає.");
            return false;
        }
        var data = _saves.Load(path);
        First = RepositoryMapper.CharacterFromData(data.First);
        Second = RepositoryMapper.CharacterFromData(data.Second);
        Session = new TurnBasedGame(First, Second);
        Session.RestoreState(data.TurnNumber, data.ActionNumber, data.History);
        _output.DisplayText($"Завантажено сейв від {data.SavedAt:g}.");
        PrintStatus();
        return true;
    }

    public IReadOnlyList<string> ListSaves() => _saves.List();
}
