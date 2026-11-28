using System.Text.RegularExpressions;

namespace UI.CLI;

public sealed class ArgsParser
{
    private static readonly Regex TokenPattern = new("\\\"(?<quoted>[^\\\"]*)\\\"|'(?<single>[^']*)'|(?<plain>\\S+)", RegexOptions.Compiled);

    public CommandArgs Parse(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            throw new ArgumentException("Команда порожня.");

        var tokens = TokenPattern.Matches(raw).Select(m =>
            m.Groups["quoted"].Success ? m.Groups["quoted"].Value :
            m.Groups["single"].Success ? m.Groups["single"].Value : m.Groups["plain"].Value).ToList();

        if (tokens.Count == 0) throw new ArgumentException("Команда порожня.");
        var positionals = new List<string>();
        var options = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);

        for (var i = 1; i < tokens.Count; i++)
        {
            var token = tokens[i];
            if (token.StartsWith("--", StringComparison.Ordinal) && token.Length > 2)
            {
                var pair = token[2..].Split('=', 2);
                string? value = pair.Length == 2 ? pair[1] : null;
                if (value is null && i + 1 < tokens.Count && !tokens[i + 1].StartsWith("--"))
                    value = tokens[++i];
                options[pair[0]] = value;
            }
            else positionals.Add(token);
        }

        return new CommandArgs(tokens[0].ToLowerInvariant(), positionals, options);
    }
}
