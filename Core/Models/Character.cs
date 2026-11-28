using Core.Interfaces;
using Core.Patterns;

namespace Core.Models;

public class Character : IDisplayable
{
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string? ImageUrl { get; set; }
    public string? LocalImagePath { get; set; }
    public string? DisplayImage => LocalImagePath ?? ImageUrl;
    public string Vision { get; set; } = "";
    public string WeaponType { get; set; } = "";
    public string Nation { get; set; } = "";
    public int Rarity { get; set; }
    public int MaxHealth { get; set; } = 1000;
    private int _health = 1000;
    public event EventHandler<int>? HealthChanged;
    public int Health
    {
        get => _health;
        set
        {
            var next = Math.Clamp(value, 0, Math.Max(1, MaxHealth));
            if (_health == next) return;
            _health = next;
            HealthChanged?.Invoke(this, _health);
        }
    }
    public double Damage { get; set; } = 100;
    public double MagicDamage { get; set; } = 120;
    public double Armor { get; set; }
    public double Resist { get; set; }
    public double ResistancePenetration { get; set; }
    public double Speed { get; set; } = 100;
    public double DamageModifier { get; set; } = 1;
    public double DamageReduction { get; set; }
    public List<Item> Items { get; set; } = new();
    public List<Ability> Abilities { get; set; } = new();
    public Item? EquippedItem => Items.FirstOrDefault();
    public bool IsAlive => Health > 0;

    public Character Clone() => new()
    {
        Name = Name,
        Description = Description,
        ImageUrl = ImageUrl,
        LocalImagePath = LocalImagePath,
        Vision = Vision,
        WeaponType = WeaponType,
        Nation = Nation,
        Rarity = Rarity,
        MaxHealth = MaxHealth,
        Health = Health,
        Damage = Damage,
        MagicDamage = MagicDamage,
        Armor = Armor,
        Resist = Resist,
        ResistancePenetration = ResistancePenetration,
        Speed = Speed,
        DamageModifier = DamageModifier,
        DamageReduction = DamageReduction,
        Items = Items.Select(i => new Item { Name = i.Name, Description = i.Description, Type = i.Type, Rarity = i.Rarity, Power = i.Power }).ToList(),
        Abilities = Abilities.Select(a => new Ability { Name = a.Name, Description = a.Description, Damage = a.Damage }).ToList()
    };

    public CharacterMemento CreateMemento() => new(Health, Name);

    public void RestoreMemento(CharacterMemento memento)
    {
        ArgumentNullException.ThrowIfNull(memento);
        Health = memento.Health;
    }

    public void TakeDamage(int damage)
    {
        if (damage < 0) throw new ArgumentOutOfRangeException(nameof(damage));
        Health = Math.Max(0, Health - damage);
    }

    public void Equip(Item item)
    {
        ArgumentNullException.ThrowIfNull(item);
        Items.Clear();
        Items.Add(item);
    }

    public string ToDisplayString()
    {
        var result = new List<string>
        {
            $"=== {Name} ===",
            $"Рідкість: {Rarity}★",
            $"Стихія: {Vision}",
            $"Зброя: {WeaponType}",
            $"Нація: {Nation}",
            $"HP: {Health}/{MaxHealth}",
            $"Damage: {Damage:0.##}",
            $"Magic damage: {MagicDamage:0.##}",
            $"Armor: {Armor:0.##}",
            $"Resist: {Resist:P0}",
            $"Speed: {Speed:0.##}",
            $"Опис: {Description}",
            $"Графіка: {ImageUrl ?? "посилання відсутнє"}",
            $"Локальний файл: {LocalImagePath ?? "не завантажено"}"
        };
        if (EquippedItem is not null) result.Add($"Екіпіровано: {EquippedItem.Name} (+{EquippedItem.Power} сили)");
        if (Abilities.Count > 0)
        {
            result.Add("Здібності:");
            result.AddRange(Abilities.Select(a => $"  • {a.Name}: {a.Description} [шкода: {a.Damage}]") );
        }
        return string.Join(Environment.NewLine, result);
    }
}
