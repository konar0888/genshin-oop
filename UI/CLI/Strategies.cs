using Core.Models;
using Core.Patterns;

namespace UI.CLI;

public sealed class InfoStrategy : ICommandStrategy
{
    public string Category => "Інформаційні команди";
    public IEnumerable<ICommand> GetCommands() => new ICommand[]
    {
        new DelegateCommand("characters", "список персонажів у локальній базі", (_, c, _) => { c.Game.ShowCharacters(); return Task.CompletedTask; }),
        new DelegateCommand("items", "список доступної зброї", (_, c, _) => { c.Game.ShowItems(); return Task.CompletedTask; }),
        new DelegateCommand("show", "деталі персонажа: show \"Amber\"", (a, c, _) =>
        {
            var name = a.Get(0) ?? a.GetOption("name");
            var character = c.Game.Characters.LastOrDefault(x => x.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
            if (character is null) c.Renderer.Render("Персонажа не знайдено.");
            else c.Renderer.Render(character);
            return Task.CompletedTask;
        }),
        new DelegateCommand("documents", "переглянути текстові документи", (_, c, _) => { c.Text.ShowDocuments(); return Task.CompletedTask; }),
        new DelegateCommand("status", "загальна статистика локальної бази", (_, c, _) =>
        { c.Renderer.Render($"Персонажів: {c.Game.Characters.Count}; зброї: {c.Game.AvailableItems.Count}; документів: {c.Text.Documents.Count}; результатів гри: {c.GameResults.Count}."); return Task.CompletedTask; }),
        new DelegateCommand("game-results", "переглянути збережену історію ігор", (_, c, _) =>
        { if (c.GameResults.Count == 0) c.Renderer.Render("Історія ігор порожня."); else foreach (var result in c.GameResults) c.Renderer.Render(result); return Task.CompletedTask; })
    };
}

public sealed class ActionStrategy : ICommandStrategy
{
    public string Category => "Трансформативні дії";
    public IEnumerable<ICommand> GetCommands() => new ICommand[]
    {
        new DelegateCommand("create-character", "створити персонажа через діалог", (_, c, _) =>
        {
            var name = Ask("Ім'я"); if (string.IsNullOrWhiteSpace(name)) return Task.CompletedTask;
            if (c.Game.Characters.Any(x => x.Name.Equals(name, StringComparison.OrdinalIgnoreCase))) { c.Renderer.Render("Персонаж з таким ім'ям уже існує."); return Task.CompletedTask; }
            var character = new Character { Name = name, Description = Ask("Опис") ?? "Створений користувачем", Vision = Ask("Стихія") ?? "Unknown", WeaponType = Ask("Тип зброї") ?? "Unknown", Nation = Ask("Нація") ?? "Unknown", Rarity = ReadInt("Рідкість (1-5)", 4, 1, 5), MaxHealth = 1000, Health = 1000, Damage = 100, MagicDamage = 120, Armor = 10, Resist = 0.1, Speed = 100, ImageUrl = Ask("URL графіки (можна порожньо)") };
            c.Game.Characters.Add(character); c.AutoSave(); c.Renderer.Render($"Персонажа '{name}' створено і збережено."); return Task.CompletedTask;
        }),
        new DelegateCommand("virtual", "створити копію персонажа: virtual \"Amber\"", (a, c, _) =>
        { var name = a.Get(0) ?? a.GetOption("name"); if (string.IsNullOrWhiteSpace(name)) { c.Renderer.Render("Вкажіть ім'я шаблону."); return Task.CompletedTask; } var result = c.Game.CreateVirtualCharacter(name); c.Renderer.Render(result is null ? "Шаблон не знайдено." : $"Створено копію {result.Name}."); return Task.CompletedTask; }),
        new DelegateCommand("equip", "екіпірувати зброю: equip \"Amber\" \"Aquila Favonia\"", (a, c, _) =>
        { var ok = c.Game.EquipItem(a.Get(0) ?? a.GetOption("character") ?? "", a.Get(1) ?? a.GetOption("item") ?? ""); c.Renderer.Render(ok ? "Зброю екіпіровано." : "Персонажа або зброю не знайдено."); return Task.CompletedTask; }),
        new DelegateCommand("damage", "завдати шкоди: damage \"Amber\" 100", (a, c, _) =>
        { if (!int.TryParse(a.Get(1) ?? a.GetOption("amount"), out var amount) || amount < 0) { c.Renderer.Render("Вкажіть невід'ємну кількість шкоди."); return Task.CompletedTask; } c.Game.DamageCharacter(a.Get(0) ?? a.GetOption("character") ?? "", amount); return Task.CompletedTask; }),
        new DelegateCommand("attack", "атака: attack \"Amber\" \"Hilichurl\" [basic|ability]", (a, c, _) =>
        { var mode = a.Get(2) ?? a.GetOption("mode") ?? "basic"; IAttackStrategy strategy = mode.Equals("ability", StringComparison.OrdinalIgnoreCase) ? new AbilityAttackStrategy() : new BasicAttackStrategy(); var ok = c.Game.AttackCharacter(a.Get(0) ?? a.GetOption("attacker") ?? "", a.Get(1) ?? a.GetOption("target") ?? "", strategy); c.Renderer.Render(ok ? "Атаку виконано." : "Персонажа-атакувальника або ціль не знайдено."); return Task.CompletedTask; }),
        new DelegateCommand("game", "почати покрокову гру: game \"Hero\" \"Enemy\"", async (a, c, ct) => await RunGameAsync(a, c, ct)),
        new DelegateCommand("delete", "видалити персонажа з каталогу: delete \"Amber\"", (a, c, _) =>
        {
            var name = a.Get(0) ?? a.GetOption("name");
            var character = c.Game.Characters.LastOrDefault(x => x.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
            if (character is null)
            {
                c.Renderer.Render("Персонажа не знайдено.");
                return Task.CompletedTask;
            }
            c.Game.Characters.Remove(character);
            c.AutoSave();
            c.Renderer.Render($"{character.Name} видалено. Каталог збережено.");
            return Task.CompletedTask;
        }),
        new DelegateCommand("continue", "продовжити гру з останнього сейву", (_, c, ct) =>
            c.Battle.Load() ? GameLoop(c, ct) : Task.CompletedTask),
        new DelegateCommand("saves", "список сейвів гри", (_, c, _) =>
        {
            var list = c.Battle.ListSaves();
            if (list.Count == 0) c.Renderer.Render("Сейвів немає.");
            for (var i = 0; i < list.Count; i++)
                c.Renderer.Render($"{i + 1}. {Path.GetFileName(list[i])}");
            return Task.CompletedTask;
        }),
        new DelegateCommand("load-game", "завантажити сейв за номером: load-game 2", (a, c, ct) =>
        {
            var list = c.Battle.ListSaves();
            if (!int.TryParse(a.Get(0), out var n) || n < 1 || n > list.Count)
            {
                c.Renderer.Render("Вкажіть номер зі списку saves.");
                return Task.CompletedTask;
            }
            return c.Battle.Load(list[n - 1]) ? GameLoop(c, ct) : Task.CompletedTask;
        }),
        new DelegateCommand("document-add", "створити документ через діалог", (_, c, _) =>
        { var title = Ask("Назва документа"); if (string.IsNullOrWhiteSpace(title)) return Task.CompletedTask; var paragraphs = new List<string>(); while (true) { var p = Ask("Абзац (порожньо — завершити)"); if (string.IsNullOrWhiteSpace(p)) break; paragraphs.Add(p); } c.Text.AddDocument(title, paragraphs.ToArray()); c.AutoSave(); c.Renderer.Render("Документ створено і збережено."); return Task.CompletedTask; })
    };

    private static string? Ask(string label) { Console.Write($"{label}: "); return Console.ReadLine(); }
    private static int ReadInt(string label, int fallback, int min, int max) { Console.Write($"{label} [{fallback}]: "); return int.TryParse(Console.ReadLine(), out var n) ? Math.Clamp(n, min, max) : fallback; }

    private static async Task RunGameAsync(CommandArgs args, CliContext c, CancellationToken ct)
    {
        if (c.Game.Characters.Count < 2)
        {
            c.Renderer.Render("Для гри потрібно щонайменше два персонажі. Завантажте їх командою fetch-character.");
            return;
        }

        Character? first;
        Character? second;
        var heroName = args.Get(0) ?? args.GetOption("hero");
        var enemyName = args.Get(1) ?? args.GetOption("enemy");

        if (string.IsNullOrWhiteSpace(heroName) || string.IsNullOrWhiteSpace(enemyName))
        {
            for (var i = 0; i < c.Game.Characters.Count; i++)
                c.Renderer.Render($"{i + 1}. {c.Game.Characters[i].Name} ({c.Game.Characters[i].MaxHealth} HP)");
            Console.Write("Номер першого персонажа: ");
            if (!int.TryParse(Console.ReadLine(), out var firstIndex) || firstIndex < 1 || firstIndex > c.Game.Characters.Count) return;
            Console.Write("Номер другого персонажа: ");
            if (!int.TryParse(Console.ReadLine(), out var secondIndex) || secondIndex < 1 || secondIndex > c.Game.Characters.Count || firstIndex == secondIndex) return;
            first = c.Game.Characters[firstIndex - 1];
            second = c.Game.Characters[secondIndex - 1];
        }
        else
        {
            first = c.Game.Characters.FirstOrDefault(x => x.Name.Equals(heroName, StringComparison.OrdinalIgnoreCase));
            second = c.Game.Characters.LastOrDefault(x => x.Name.Equals(enemyName, StringComparison.OrdinalIgnoreCase));
        }

        if (first is null || second is null || ReferenceEquals(first, second))
        {
            c.Renderer.Render("Оберіть двох різних персонажів із локальної бази.");
            return;
        }

        c.Battle.Start(first, second);
        await GameLoop(c, ct);
    }

    private static Task GameLoop(CliContext c, CancellationToken ct)
    {
        c.Renderer.Render("Дії: hit, ability, history, save, quit.");
        while (c.Battle.IsRunning)
        {
            ct.ThrowIfCancellationRequested();
            Console.Write($"{c.Battle.Session!.CurrentActor.Name}> ");
            var action = (Console.ReadLine() ?? "quit").Trim().ToLowerInvariant();
            switch (action)
            {
                case "hit":
                case "ability":
                    c.Battle.Act(action);
                    break;
                case "history":
                    c.Battle.PrintHistory();
                    break;
                case "save":
                    c.Battle.Save();
                    break;
                case "quit":
                    c.Battle.Save();
                    c.Renderer.Render("Вихід з бою. Продовжити можна командою continue.");
                    return Task.CompletedTask;
                default:
                    c.Renderer.Render("Невідома дія.");
                    break;
            }
        }
        c.Renderer.Render("Результат бою записано в repository.json (команда game-results).");
        return Task.CompletedTask;
    }

}

public sealed class InfrastructureStrategy : ICommandStrategy
{
    public string Category => "Інфраструктурні команди";
    public IEnumerable<ICommand> GetCommands() => new ICommand[]
    {
        new DelegateCommand("refresh", "оновити перелік доступних персонажів/зброї з API", async (_, c, ct) =>
        { var chars = await c.Api.GetCharacterNamesAsync(ct); var items = await c.Api.GetItemNamesAsync(ct); c.Renderer.Render($"API доступне. Персонажів: {chars.Count}; одиниць зброї: {items.Count}."); c.Renderer.RenderTable("Доступні ID персонажів", chars.Select(x => new[] { x })); c.Renderer.RenderTable("Доступні ID зброї", items.Select(x => new[] { x })); c.Renderer.Render("Для додавання персонажа використайте fetch-character <id>, зброї — fetch-item <id>."); }),
        new DelegateCommand("fetch-character", "завантажити персонажа з API: fetch-character amber", async (a, c, ct) =>
        { var id = a.Get(0) ?? a.GetOption("id"); if (string.IsNullOrWhiteSpace(id)) { c.Renderer.Render("Вкажіть ID персонажа."); return; } var item = await c.Api.GetCharacterAsync(id, ct); if (c.Game.Characters.Any(x => x.Name.Equals(item.Name, StringComparison.OrdinalIgnoreCase))) { c.Renderer.Render($"{item.Name} уже є в каталозі. Копію для бою можна зробити командою virtual."); return; } item.ImageUrl ??= $"https://genshin.jmp.blue/characters/{Uri.EscapeDataString(id)}/icon-big"; item.LocalImagePath = await c.Portraits.GetOrDownloadAsync(id, item.ImageUrl, ct); c.Game.Characters.Add(item); c.AutoSave(); c.Renderer.Render($"Завантажено {item.Name}. Каталог збережено."); }),
        new DelegateCommand("fetch-item", "завантажити зброю з API: fetch-item aquila-favonia", async (a, c, ct) =>
        { var id = a.Get(0) ?? a.GetOption("id"); if (string.IsNullOrWhiteSpace(id)) { c.Renderer.Render("Вкажіть ID зброї."); return; } var item = await c.Api.GetItemAsync(id, ct); c.Game.AvailableItems.Add(item); c.AutoSave(); c.Renderer.Render($"Завантажено {item.Name}. Каталог збережено."); }),
        new DelegateCommand("save", "зберегти базу, документи та результати гри", (_, c, _) => { c.Save(); return Task.CompletedTask; }),
        new DelegateCommand("load", "завантажити базу, документи та результати гри", (_, c, _) => { c.Load(); return Task.CompletedTask; })
    };
}
