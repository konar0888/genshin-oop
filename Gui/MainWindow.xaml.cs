using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using Core.Models;
using Core.Systems;
using Data;
using Infra;
using Microsoft.Win32;

namespace Gui;

public partial class MainWindow : Window
{
    private const string ImageBaseUrl = "https://genshin.jmp.blue";

    private readonly GenshinApiClient _api = new(fallback: new GitHubGenshinSource());
    private readonly GuiDisplayer _displayer;
    private readonly PortraitCache _portraits = new();
    private readonly GameSaveRepository _saves = new();
    private readonly GameSessionService _battle;
    private readonly ICollectionView _view;
    private JsonRepository _repository;
    private GameSystem _game;
    private List<Document> _documents = new();
    private List<string> _gameResults = new();

    public ObservableCollection<Character> Cards { get; } = new();

    public MainWindow()
    {
        InitializeComponent();

        _displayer = new GuiDisplayer(SetStatus);
        _battle = new GameSessionService(_saves, new GuiDisplayer(AppendLog));
        _battle.Finished += result =>
        {
            _gameResults.Add(result);
            SaveRepository();
        };
        _game = new GameSystem(_displayer);
        _repository = new JsonRepository(FindRepositoryPath());

        _view = CollectionViewSource.GetDefaultView(Cards);
        _view.Filter = FilterCharacter;
        CardsList.ItemsSource = _view;

        Loaded += async (_, _) =>
        {
            LoadRepository();
            await EnsurePortraitsAsync();
            await LoadIdsAsync();
        };
    }

    private static string FindRepositoryPath()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, "repository.json");
            if (File.Exists(candidate))
                return candidate;
            directory = directory.Parent;
        }
        return Path.Combine(Environment.CurrentDirectory, "repository.json");
    }

    private void LoadRepository()
    {
        try
        {
            if (!_repository.Exists)
            {
                _game = new GameSystem(_displayer);
                _documents = new();
                _gameResults = new();
                RefreshCards();
                SetStatus($"Файл {_repository.FilePath} ще не створено. Завантажте персонажів з API та збережіть.");
                return;
            }

            var data = _repository.Load();
            var (characters, items, documents) = RepositoryMapper.FromData(data);
            _game = new GameSystem(_displayer, characters, items);
            _documents = documents;
            _gameResults = data.GameResults ?? new();
            RefreshCards();
            SetStatus($"Дані завантажено з {_repository.FilePath}.");
        }
        catch (Exception ex)
        {
            ShowError("Не вдалося завантажити дані", ex);
        }
    }

    private async Task EnsurePortraitsAsync()
    {
        var changed = false;
        foreach (var ch in _game.Characters.ToList())
        {
            if (ch.LocalImagePath is not null && File.Exists(ch.LocalImagePath)) continue;
            var path = await _portraits.GetOrDownloadAsync(ch.Name, ch.ImageUrl);
            if (path == ch.LocalImagePath) continue;
            ch.LocalImagePath = path;
            changed = true;
        }
        if (changed)
        {
            RefreshCards();
            SetStatus("Портрети збережено в кеш: " + _portraits.Folder);
        }
    }

    private async Task LoadIdsAsync()
    {
        SetBusy(true, "Отримання списку персонажів з API…");
        try
        {
            var ids = await _api.GetCharacterNamesAsync();
            IdBox.ItemsSource = ids;
            SetStatus($"API доступне. Персонажів для завантаження: {ids.Count}.");
        }
        catch (Exception ex)
        {
            SetStatus($"API недоступне: {Describe(ex)}");
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void RefreshCards()
    {
        Cards.Clear();
        foreach (var character in _game.Characters)
            Cards.Add(character);
        UpdateCounters();
    }

    private void UpdateCounters()
    {
        var visible = _view?.Cast<object>().Count() ?? Cards.Count;
        CountText.Text = $"Показано: {visible} з {Cards.Count}";
        EmptyText.Visibility = Cards.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        RefreshGameLists();
    }

    private bool FilterCharacter(object obj)
    {
        if (obj is not Character character)
            return false;

        var query = SearchBox.Text.Trim();
        if (query.Length == 0)
            return true;

        return character.Name.Contains(query, StringComparison.OrdinalIgnoreCase)
               || character.Vision.Contains(query, StringComparison.OrdinalIgnoreCase)
               || character.Nation.Contains(query, StringComparison.OrdinalIgnoreCase)
               || character.WeaponType.Contains(query, StringComparison.OrdinalIgnoreCase);
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_view is null) return;
        _view.Refresh();
        UpdateCounters();
    }

    private async void Fetch_Click(object sender, RoutedEventArgs e)
    {
        var id = IdBox.Text.Trim().ToLowerInvariant();
        if (id.Length == 0)
        {
            SetStatus("Вкажіть ID персонажа, наприклад amber.");
            return;
        }

        SetBusy(true, $"Завантаження '{id}'…");
        try
        {
            var character = await _api.GetCharacterAsync(id);
            character.ImageUrl ??= $"{ImageBaseUrl}/characters/{Uri.EscapeDataString(id)}/icon-big";

            var existing = _game.Characters.FirstOrDefault(
                x => x.Name.Equals(character.Name, StringComparison.OrdinalIgnoreCase));
            if (existing is not null)
            {
                CardsList.SelectedItem = existing;
                CardsList.ScrollIntoView(existing);
                SetStatus($"{character.Name} вже є в каталозі.");
                return;
            }

            character.LocalImagePath = await _portraits.GetOrDownloadAsync(id, character.ImageUrl);
            _game.Characters.Add(character);
            Cards.Add(character);
            UpdateCounters();
            CardsList.SelectedItem = character;
            CardsList.ScrollIntoView(character);
            SaveRepository();
            SetStatus($"Завантажено {character.Name}. Каталог збережено.");
        }
        catch (Exception ex)
        {
            ShowError("Не вдалося завантажити персонажа", ex);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async void RefreshIds_Click(object sender, RoutedEventArgs e) => await LoadIdsAsync();

    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (CardsList.SelectedItem is not Character character)
        {
            SetStatus("Спочатку оберіть картку.");
            return;
        }

        var answer = MessageBox.Show(this, $"Видалити {character.Name} з каталогу?", "Підтвердження",
            MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (answer != MessageBoxResult.Yes)
            return;

        _game.Characters.Remove(character);
        Cards.Remove(character);
        UpdateCounters();
        SaveRepository();
        SetStatus($"{character.Name} видалено. Каталог збережено.");
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (SaveRepository())
            SetStatus($"Збережено у {_repository.FilePath}.");
    }

    private bool SaveRepository()
    {
        try
        {
            var data = RepositoryMapper.ToData(_game.Characters, _game.AvailableItems, _documents);
            data.GameResults = _gameResults.ToList();
            _repository.Save(data);
            return true;
        }
        catch (Exception ex)
        {
            ShowError("Не вдалося зберегти дані", ex);
            return false;
        }
    }

    private void AppendLog(string text)
    {
        GameLog.AppendText(text + Environment.NewLine);
        GameLog.ScrollToEnd();
        UpdateGameButtons();
    }

    private void UpdateGameButtons()
    {
        var running = _battle.IsRunning;
        HitButton.IsEnabled = running;
        AbilityButton.IsEnabled = running;
        SaveGameButton.IsEnabled = running;
    }

    private void RefreshGameLists()
    {
        var firstSelected = FirstBox.SelectedItem;
        var secondSelected = SecondBox.SelectedItem;
        FirstBox.ItemsSource = _game.Characters.ToList();
        SecondBox.ItemsSource = _game.Characters.ToList();
        FirstBox.SelectedItem = firstSelected;
        SecondBox.SelectedItem = secondSelected;
        SavesBox.ItemsSource = _battle.ListSaves().Select(Path.GetFileName).ToList();
        if (SavesBox.Items.Count > 0 && SavesBox.SelectedIndex < 0)
            SavesBox.SelectedIndex = 0;
        UpdateGameButtons();
    }

    private void StartGame_Click(object sender, RoutedEventArgs e)
    {
        if (FirstBox.SelectedItem is not Character a || SecondBox.SelectedItem is not Character b || ReferenceEquals(a, b))
        {
            SetStatus("Оберіть двох різних персонажів.");
            return;
        }
        GameLog.Clear();
        _battle.Start(a, b);
    }

    private void Hit_Click(object sender, RoutedEventArgs e) => _battle.Act("hit");
    private void Ability_Click(object sender, RoutedEventArgs e) => _battle.Act("ability");
    private void History_Click(object sender, RoutedEventArgs e) => _battle.PrintHistory();

    private void SaveGame_Click(object sender, RoutedEventArgs e)
    {
        _battle.Save();
        RefreshGameLists();
        if (SavesBox.Items.Count > 0) SavesBox.SelectedIndex = 0;
    }

    private void LoadSave_Click(object sender, RoutedEventArgs e)
    {
        if (SavesBox.SelectedItem is not string name)
        {
            SetStatus("Оберіть сейв зі списку.");
            return;
        }
        TryLoadSave(Path.Combine(_saves.Folder, name));
    }

    private void Continue_Click(object sender, RoutedEventArgs e) => TryLoadSave(null);

    private void TryLoadSave(string? path)
    {
        try
        {
            GameLog.Clear();
            _battle.Load(path);
        }
        catch (Exception ex)
        {
            ShowError("Не вдалося завантажити сейв", ex);
        }
        UpdateGameButtons();
    }

    private async void Open_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Оберіть файл бази",
            Filter = "JSON (*.json)|*.json|Усі файли (*.*)|*.*",
            FileName = Path.GetFileName(_repository.FilePath),
            InitialDirectory = Path.GetDirectoryName(_repository.FilePath)
        };

        if (dialog.ShowDialog(this) != true)
            return;

        _repository = new JsonRepository(dialog.FileName);
        LoadRepository();
        await EnsurePortraitsAsync();
    }

    private void SetBusy(bool busy, string? message = null)
    {
        Toolbar.IsEnabled = !busy;
        Cursor = busy ? System.Windows.Input.Cursors.Wait : null;
        if (message is not null)
            SetStatus(message);
    }

    private void SetStatus(string text) => StatusText.Text = text;

    private static string Describe(Exception ex)
    {
        var root = ex;
        while (root.InnerException is not null)
            root = root.InnerException;
        return ReferenceEquals(root, ex) ? ex.Message : $"{ex.Message} Причина: {root.GetType().Name}: {root.Message}";
    }

    private void ShowError(string title, Exception ex)
    {
        var text = Describe(ex);
        SetStatus($"{title}: {text}");
        MessageBox.Show(this, text, title, MessageBoxButton.OK, MessageBoxImage.Error);
    }
}
