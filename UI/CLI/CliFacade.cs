using Core.Interfaces;

namespace UI.CLI;

public sealed class CliFacade
{
    private readonly ArgsParser _parser;
    private readonly IRenderer _renderer;
    private readonly Dictionary<string, (ICommand Command, string Category)> _commands = new(StringComparer.OrdinalIgnoreCase);
    private readonly CliContext _context;

    public CliFacade(CliContext context, IRenderer renderer, ArgsParser? parser = null)
    { _context = context; _renderer = renderer; _parser = parser ?? new ArgsParser(); }

    public void UseStrategy(ICommandStrategy strategy)
    {
        foreach (var command in strategy.GetCommands())
        {
            if (!_commands.TryAdd(command.Name, (command, strategy.Category)))
                throw new InvalidOperationException($"Команда '{command.Name}' вже зареєстрована.");
        }
    }

    public async Task<bool> ExecCommandAsync(string raw, CancellationToken cancellationToken = default)
    {
        CommandArgs args;
        try { args = _parser.Parse(raw); }
        catch (Exception ex) { _renderer.Render($"Помилка вводу: {ex.Message}"); return false; }

        if (args.Name is "help" or "--help" or "-h") { DisplayHelp(); return true; }
        if (!_commands.TryGetValue(args.Name, out var entry))
        { _renderer.Render($"Невідома команда '{args.Name}'. Введіть help."); return false; }

        try { await entry.Command.ExecuteAsync(args, _context, cancellationToken); return true; }
        catch (OperationCanceledException) { _renderer.Render("Операцію скасовано."); return false; }
        catch (Exception ex) { _renderer.Render($"Помилка: {ex.Message}"); return false; }
    }

    public void Display(string text) => _renderer.Render(text);
    public void Display(IDisplayable item) => _renderer.Render(item);
    public void DisplayHelp()
    {
        _renderer.Render("Команди (аргументи з пробілами беріть у лапки): help — ця довідка; exit — вихід.");
        foreach (var group in _commands.Values.GroupBy(x => x.Category).OrderBy(x => x.Key))
        {
            _renderer.Render($"\n[{group.Key}]");
            foreach (var item in group.OrderBy(x => x.Command.Name))
                _renderer.Render($"  {item.Command.Name,-22} {item.Command.Description}");
        }
    }
}
