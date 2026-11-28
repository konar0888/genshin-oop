namespace Core.Interfaces;

public interface IDisplayer
{
    void Display(IDisplayable item);
    void DisplayText(string text);
}