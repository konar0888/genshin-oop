namespace UI.CLI;

public interface ICommandStrategy
{
    string Category { get; }
    IEnumerable<ICommand> GetCommands();
}
