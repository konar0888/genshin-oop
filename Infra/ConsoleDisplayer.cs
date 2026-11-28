using Core.Interfaces;

namespace Infra;

public class ConsoleDisplayer : IDisplayer
{
    public void Display(IDisplayable item) => Console.WriteLine(item.ToDisplayString());
    public void DisplayText(string text) => Console.WriteLine(text);
}