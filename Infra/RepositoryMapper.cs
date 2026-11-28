using Core.Models;
using Data.Models;

namespace Infra;

public static class RepositoryMapper
{
    public static RepositoryData ToData(
        List<Character> characters,
        List<Item> items,
        List<Document> documents)
    {
        return new RepositoryData
        {
            Characters = characters.Select(CharacterToData).ToList(),
            Items = items.Select(ItemToData).ToList(),
            Documents = documents.Select(d => new DocumentData
            {
                Title = d.Title,
                Paragraphs = d.Paragraphs.Select(p => p.Text).ToList()
            }).ToList()
        };
    }

    public static (List<Character>, List<Item>, List<Document>) FromData(RepositoryData data)
    {
        var characters = data.Characters.Select(CharacterFromData).ToList();
        var items = data.Items.Select(ItemFromData).ToList();
        var documents = data.Documents.Select(d => new Document
        {
            Title = d.Title,
            Paragraphs = d.Paragraphs.Select(p => new Paragraph { Text = p }).ToList()
        }).ToList();

        return (characters, items, documents);
    }

    public static CharacterData CharacterToData(Character c) => new()
    {
        Name = c.Name,
        Description = c.Description,
        ImageUrl = c.ImageUrl,
        LocalImagePath = c.LocalImagePath,
        Vision = c.Vision,
        WeaponType = c.WeaponType,
        Nation = c.Nation,
        Rarity = c.Rarity,
        Health = c.Health,
        MaxHealth = c.MaxHealth,
        Damage = c.Damage,
        MagicDamage = c.MagicDamage,
        Armor = c.Armor,
        Resist = c.Resist,
        ResistancePenetration = c.ResistancePenetration,
        Speed = c.Speed,
        DamageModifier = c.DamageModifier,
        DamageReduction = c.DamageReduction,
        Items = c.Items.Select(ItemToData).ToList(),
        Abilities = c.Abilities.Select(a => new AbilityData
        {
            Name = a.Name,
            Description = a.Description,
            Damage = a.Damage
        }).ToList()
    };

    public static Character CharacterFromData(CharacterData c) => new()
    {
        Name = c.Name,
        Description = c.Description,
        ImageUrl = c.ImageUrl,
        LocalImagePath = c.LocalImagePath,
        Vision = c.Vision,
        WeaponType = c.WeaponType,
        Nation = c.Nation,
        Rarity = c.Rarity,
        MaxHealth = Math.Max(c.MaxHealth, c.Health),
        Health = c.Health,
        Damage = c.Damage,
        MagicDamage = c.MagicDamage,
        Armor = c.Armor,
        Resist = c.Resist,
        ResistancePenetration = c.ResistancePenetration,
        Speed = c.Speed,
        DamageModifier = c.DamageModifier,
        DamageReduction = c.DamageReduction,
        Items = c.Items.Select(ItemFromData).ToList(),
        Abilities = c.Abilities.Select(a => new Ability
        {
            Name = a.Name,
            Description = a.Description,
            Damage = a.Damage
        }).ToList()
    };

    private static ItemData ItemToData(Item item) => new()
    {
        Name = item.Name,
        Description = item.Description,
        Type = item.Type,
        Rarity = item.Rarity,
        Power = item.Power
    };

    private static Item ItemFromData(ItemData item) => new()
    {
        Name = item.Name,
        Description = item.Description,
        Type = item.Type,
        Rarity = item.Rarity,
        Power = item.Power
    };
}
