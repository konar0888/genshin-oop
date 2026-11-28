using Core.Interfaces;

namespace UI.CLI;

public sealed class RendererDisplayer : IDisplayer
{
    private readonly IRenderer _renderer;
    public RendererDisplayer(IRenderer renderer) => _renderer = renderer;
    public void Display(IDisplayable item) => _renderer.Render(item);
    public void DisplayText(string text) => _renderer.Render(text);
}
