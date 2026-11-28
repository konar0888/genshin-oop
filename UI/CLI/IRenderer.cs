using Core.Interfaces;

namespace UI.CLI;

public interface IRenderer
{
    void Render(string text);
    void Render(IDisplayable item);
    void RenderTable(string title, IEnumerable<string[]> rows);
}
