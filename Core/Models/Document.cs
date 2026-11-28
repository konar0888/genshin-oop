namespace Core.Models;

public class Document
{
    public string Title { get; set; } = "";
    public List<Paragraph> Paragraphs { get; set; } = new();

    public string ToStructuredText()
    {
        return string.Join(Environment.NewLine + Environment.NewLine,
            Paragraphs.Select(p => p.Text));
    }
}
