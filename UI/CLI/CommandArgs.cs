namespace UI.CLI;

public sealed class CommandArgs
{
    public string Name { get; }
    public IReadOnlyList<string> Positionals { get; }
    public IReadOnlyDictionary<string, string?> Options { get; }

    public CommandArgs(string name, IReadOnlyList<string> positionals,
        IReadOnlyDictionary<string, string?> options)
    {
        Name = name;
        Positionals = positionals;
        Options = options;
    }

    public string? GetOption(string name) => Options.TryGetValue(name, out var value) ? value : null;
    public string? Get(int index) => index >= 0 && index < Positionals.Count ? Positionals[index] : null;
}
