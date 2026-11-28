using Core.Interfaces;
using Core.Models;

namespace Core.Systems;

public class TextSystem
{
    private readonly IDisplayer _displayer;
    public List<Document> Documents { get; private set; }

    public TextSystem(IDisplayer displayer, List<Document>? documents = null)
    {
        _displayer = displayer;
        Documents = documents ?? new();
    }

    public void AddDocument(string title, params string[] paragraphs)
    {
        Documents.Add(new Document
        {
            Title = title,
            Paragraphs = paragraphs.Select(x => new Paragraph { Text = x }).ToList()
        });
    }

    public void ShowDocuments()
    {
        foreach (var document in Documents)
        {
            _displayer.DisplayText($"Документ: {document.Title}");
            foreach (var paragraph in document.Paragraphs)
                _displayer.DisplayText(paragraph.Text);
        }
    }
}