using Core.Interfaces;

namespace Tests;

public sealed class FakeDisplayer : IDisplayer
{
    public List<string> Messages { get; } = new();

    public void Display(IDisplayable item) => Messages.Add(item.ToDisplayString());

    public void DisplayText(string text) => Messages.Add(text);
}
