namespace UI.CLI;

public interface ICommand
{
    string Name { get; }
    string Description { get; }
    Task ExecuteAsync(CommandArgs args, CliContext context, CancellationToken cancellationToken = default);
}
