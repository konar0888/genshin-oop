using Core.Interfaces;
using Core.Models;
using Core.Patterns;

namespace Core.Systems;

public class GameSystem
{
    private readonly IDisplayer _displayer;
    private readonly CharacterMediator _mediator = new();

    public List<Character> Characters { get; private set; }
    public List<Item> AvailableItems { get; private set; }

    public GameSystem(
        IDisplayer displayer,
        List<Character>? characters = null,
        List<Item>? availableItems = null)
    {
        _displayer = displayer;
        Characters = characters ?? new();
        AvailableItems = availableItems ?? new();
    }

    public void ShowCharacters()
    {
        if (Characters.Count == 0)
        {
            _displayer.DisplayText("База персонажів порожня.");
            return;
        }

        foreach (var character in Characters)
            _displayer.Display(character);
    }

    public void ShowItems()
    {
        if (AvailableItems.Count == 0)
        {
            _displayer.DisplayText("База зброї порожня.");
            return;
        }

        foreach (var item in AvailableItems)
        {
            _displayer.DisplayText(
                $"Зброя: {item.Name}, тип: {item.Type}, рідкість: {item.Rarity}★, сила: {item.Power}");
        }
    }

    public Character? CreateVirtualCharacter(string name)
    {
        var template = Characters.FirstOrDefault(
            x => x.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

        if (template is null)
            return null;

        var character = template.Clone();
        Characters.Add(character);
        return character;
    }

    public bool EquipItem(string characterName, string itemName)
    {
        var character = Characters.LastOrDefault(
            x => x.Name.Equals(characterName, StringComparison.OrdinalIgnoreCase));

        var item = AvailableItems.FirstOrDefault(
            x => x.Name.Equals(itemName, StringComparison.OrdinalIgnoreCase));

        if (character is null || item is null)
            return false;

        character.Equip(new Item
        {
            Name = item.Name,
            Description = item.Description,
            Type = item.Type,
            Rarity = item.Rarity,
            Power = item.Power
        });

        return true;
    }

    public bool DamageCharacter(string name, int damage)
    {
        var character = Characters.FirstOrDefault(
            x => x.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

        if (character is null)
        {
            _displayer.DisplayText("Персонажа не знайдено.");
            return false;
        }

        character.TakeDamage(damage);
        _displayer.DisplayText($"{character.Name} отримав {damage} шкоди.");
        return true;
    }

    public bool AttackCharacter(string attackerName, string targetName, IAttackStrategy strategy)
    {
        var attacker = Characters.LastOrDefault(x =>
            x.Name.Equals(attackerName, StringComparison.OrdinalIgnoreCase));
        var target = Characters.LastOrDefault(x =>
            x.Name.Equals(targetName, StringComparison.OrdinalIgnoreCase));

        if (attacker is null || target is null)
            return false;

        _mediator.Attack(attacker, target, strategy);
        return true;
    }
}
