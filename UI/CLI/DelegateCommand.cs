namespace UI.CLI;

public sealed class DelegateCommand : ICommand
{
    private readonly Func<CommandArgs, CliContext, CancellationToken, Task> _action;
    public string Name { get; }
    public string Description { get; }

    public DelegateCommand(string name, string description,
        Func<CommandArgs, CliContext, CancellationToken, Task> action)
    { Name = name; Description = description; _action = action; }

    public Task ExecuteAsync(CommandArgs args, CliContext context, CancellationToken cancellationToken = default)
        => _action(args, context, cancellationToken);
}
