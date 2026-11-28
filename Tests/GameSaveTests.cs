using Core.Models;
using Data;
using Infra;

namespace Tests;

public class GameSaveTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "oop-saves-" + Guid.NewGuid());

    private static Character Make(string name, double speed) => new()
    {
        Name = name,
        MaxHealth = 500,
        Health = 500,
        Damage = 100,
        Armor = 10,
        Speed = speed
    };

    private GameSessionService NewService(FakeDisplayer? output = null) =>
        new(new GameSaveRepository(_dir), output ?? new FakeDisplayer());

    [Fact]
    public void Start_DoesNotChangeCatalogCharacters()
    {
        var a = Make("A", 120);
        var b = Make("B", 100);
        var service = NewService();

        service.Start(a, b);
        service.Act("hit");

        Assert.Equal(500, a.Health);
        Assert.Equal(500, b.Health);
        Assert.Equal(410, service.Second!.Health);
    }

    [Fact]
    public void Start_RestoresFullHealthForWoundedCharacter()
    {
        var wounded = Make("A", 120);
        wounded.Health = 0;
        var service = NewService();

        service.Start(wounded, Make("B", 100));

        Assert.True(service.IsRunning);
        Assert.Equal(500, service.First!.Health);
    }

    [Fact]
    public void SaveAndLoad_RestoresHealthTurnAndHistory()
    {
        var service = NewService();
        service.Start(Make("A", 120), Make("B", 100));
        service.Act("hit");
        service.Act("hit");
        service.Act("hit");
        var hpA = service.First!.Health;
        var hpB = service.Second!.Health;
        var turn = service.Session!.TurnNumber;
        var actor = service.Session.CurrentActor.Name;
        Assert.NotNull(service.Save());

        var restored = NewService();
        Assert.True(restored.Load());

        Assert.Equal(hpA, restored.First!.Health);
        Assert.Equal(hpB, restored.Second!.Health);
        Assert.Equal(turn, restored.Session!.TurnNumber);
        Assert.Equal(3, restored.Session.History.Count);
        Assert.Equal(actor, restored.Session.CurrentActor.Name);
    }

    [Fact]
    public void Load_WithoutSaves_ReturnsFalse()
    {
        Assert.False(NewService().Load());
    }

    [Fact]
    public void Save_WithoutGame_ReturnsNull()
    {
        Assert.Null(NewService().Save());
    }

    [Fact]
    public void FinishedBattle_RaisesFinishedEvent()
    {
        var service = NewService();
        string? result = null;
        service.Finished += r => result = r;
        var strong = Make("Strong", 120);
        strong.Damage = 1000;

        service.Start(strong, Make("Weak", 100));
        service.Act("hit");

        Assert.False(service.IsRunning);
        Assert.NotNull(result);
        Assert.Contains("Strong", result);
    }

    [Fact]
    public void ListSaves_NewestFirst()
    {
        var service = NewService();
        service.Start(Make("A", 120), Make("B", 100));
        var first = service.Save();
        Thread.Sleep(20);
        service.Act("hit");
        var second = service.Save();

        var list = service.ListSaves();

        Assert.Equal(2, list.Count);
        Assert.Equal(second, list[0]);
        Assert.Equal(first, list[1]);
    }

    public void Dispose()
    {
        if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
    }
}
