using System.Text;
using Core.Systems;
using Data;
using Infra;
using UI.CLI;

Console.OutputEncoding = Encoding.UTF8;
Console.InputEncoding = Encoding.UTF8;

var renderer = new ConsoleRenderer();
var displayer = new RendererDisplayer(renderer);
var repository = new JsonRepository("repository.json");
var context = new CliContext(
    new GameSystem(displayer),
    new TextSystem(displayer),
    new GenshinApiClient(fallback: new GitHubGenshinSource()),
    repository,
    renderer);

if (repository.Exists)
    context.Load();

var cli = new CliFacade(context, renderer);
cli.UseStrategy(new InfoStrategy());
cli.UseStrategy(new ActionStrategy());
cli.UseStrategy(new InfrastructureStrategy());

if (args.Length > 0 && !args[0].Equals("--interactive", StringComparison.OrdinalIgnoreCase) && !args[0].Equals("-i", StringComparison.OrdinalIgnoreCase))
{
    var commandTokens = args[0] is "--command" or "-c" ? args.Skip(1) : args.AsEnumerable();
    var rawCommand = string.Join(" ", commandTokens.Select(x => x.Any(char.IsWhiteSpace) ? $"\"{x}\"" : x));
    await cli.ExecCommandAsync(rawCommand);
    return;
}

renderer.Render("GENSHIN: КАТАЛОГ ПЕРСОНАЖІВ І ТЕКСТОВА ГРА");
if (args.Length == 0)
{
    renderer.Render("Оберіть режим роботи:");
    renderer.Render("1 — інтерактивний командний режим");
    renderer.Render("2 — виконати одну команду");
    renderer.Render("0 — вихід");
    Console.Write("Режим: ");
    var mode = Console.ReadLine();
    if (mode == "0") return;
    if (mode == "2")
    {
        Console.Write("Команда: ");
        var command = Console.ReadLine();
        if (!string.IsNullOrWhiteSpace(command)) await cli.ExecCommandAsync(command);
        return;
    }
    if (mode != "1") { renderer.Render("Невідомий режим."); return; }
}
renderer.Render("Інтерактивний режим. Введіть help для списку команд, exit для виходу.");

while (true)
{
    Console.Write("cli> ");
    var line = Console.ReadLine();
    if (line is null) break;
    if (line.Trim().Equals("exit", StringComparison.OrdinalIgnoreCase) || line.Trim().Equals("quit", StringComparison.OrdinalIgnoreCase)) break;
    if (string.IsNullOrWhiteSpace(line)) continue;
    await cli.ExecCommandAsync(line);
}
