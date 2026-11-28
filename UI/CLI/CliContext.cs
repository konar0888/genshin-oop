using Core.Systems;
using Data;
using Infra;

namespace UI.CLI;

public sealed class CliContext
{
    public GameSystem Game { get; set; }
    public TextSystem Text { get; set; }
    public GenshinApiClient Api { get; }
    public JsonRepository Repository { get; }
    public IRenderer Renderer { get; }
    public List<string> GameResults { get; } = new();
    public PortraitCache Portraits { get; } = new();
    public GameSaveRepository Saves { get; } = new();
    public GameSessionService Battle { get; }

    public CliContext(GameSystem game, TextSystem text, GenshinApiClient api,
        JsonRepository repository, IRenderer renderer)
    {
        Game = game; Text = text; Api = api; Repository = repository; Renderer = renderer;
        Battle = new GameSessionService(Saves, new RendererDisplayer(renderer));
        Battle.Finished += result =>
        {
            GameResults.Add(result);
            AutoSave();
        };
    }

    public void Save()
    {
        var data = RepositoryMapper.ToData(Game.Characters, Game.AvailableItems, Text.Documents);
        data.GameResults = GameResults.ToList();
        Repository.Save(data);
        Renderer.Render($"Дані та результати гри збережено у {Repository.FilePath}.");
    }

    public void AutoSave()
    {
        var data = RepositoryMapper.ToData(Game.Characters, Game.AvailableItems, Text.Documents);
        data.GameResults = GameResults.ToList();
        Repository.Save(data);
    }

    public void Load()
    {
        var data = Repository.Load();
        var loaded = RepositoryMapper.FromData(data);
        Game = new GameSystem(new RendererDisplayer(Renderer), loaded.Item1, loaded.Item2);
        Text = new TextSystem(new RendererDisplayer(Renderer), loaded.Item3);
        GameResults.Clear(); GameResults.AddRange(data.GameResults ?? new());
        Renderer.Render($"Дані завантажено з {Repository.FilePath}. Персонажів: {Game.Characters.Count}; зброї: {Game.AvailableItems.Count}; документів: {Text.Documents.Count}; результатів гри: {GameResults.Count}.");
    }
}
