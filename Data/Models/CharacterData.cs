namespace Data.Models;

public class CharacterData
{
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string? ImageUrl { get; set; }
    public string? LocalImagePath { get; set; }
    public string Vision { get; set; } = "";
    public string WeaponType { get; set; } = "";
    public string Nation { get; set; } = "";
    public int Rarity { get; set; }
    public int Health { get; set; }
    public int MaxHealth { get; set; } = 1000;
    public double Damage { get; set; } = 100;
    public double MagicDamage { get; set; } = 120;
    public double Armor { get; set; }
    public double Resist { get; set; }
    public double ResistancePenetration { get; set; }
    public double Speed { get; set; } = 100;
    public double DamageModifier { get; set; } = 1;
    public double DamageReduction { get; set; }
    public List<ItemData> Items { get; set; } = new();
    public List<AbilityData> Abilities { get; set; } = new();
}

public class ItemData
{
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string Type { get; set; } = "";
    public int Rarity { get; set; }
    public int Power { get; set; }
}

public class AbilityData
{
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public int Damage { get; set; }
}
