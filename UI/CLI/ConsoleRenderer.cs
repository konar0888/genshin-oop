using Core.Interfaces;

namespace UI.CLI;

public sealed class ConsoleRenderer : IRenderer
{
    public void Render(string text) => Console.WriteLine(text);
    public void Render(IDisplayable item) => Console.WriteLine(item.ToDisplayString());

    public void RenderTable(string title, IEnumerable<string[]> rows)
    {
        Console.WriteLine($"\n=== {title} ===");
        foreach (var row in rows) Console.WriteLine(string.Join(" | ", row));
    }
}
