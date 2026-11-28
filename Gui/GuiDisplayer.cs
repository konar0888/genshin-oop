using Core.Interfaces;

namespace Gui;

public sealed class GuiDisplayer : IDisplayer
{
    private readonly Action<string> _sink;

    public GuiDisplayer(Action<string> sink) => _sink = sink;

    public void Display(IDisplayable item) => _sink(item.ToDisplayString());
    public void DisplayText(string text) => _sink(text);
}
