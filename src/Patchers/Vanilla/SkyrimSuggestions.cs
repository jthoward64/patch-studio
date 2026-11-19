// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Vanilla;

/// <summary>Vanilla keywords a Skyrim armor or weapon's own data and name call for.</summary>
/// <remarks>A keyword whose exclusive group the record already has one of is not suggested.</remarks>
internal sealed partial class SkyrimSuggestions(IReadOnlyList<KeywordTrait> traits) : IRecipe
{
    private readonly Dictionary<string, KeywordTrait> _byName = traits.ToDictionary(t => t.Info.Name, StringComparer.Ordinal);

    public RecipeInfo Info { get; } = new("suggest", Strings.RecipeName, Strings.RecipeSkyrimDescription);

    public IEnumerable<string> TraitsFor(IRecordContext record) => Suggest(record, new HashSet<string>()).Select(s => s.Trait);

    public IEnumerable<Suggestion> Suggest(IRecordContext record, IReadOnlySet<string> dismissed) =>
        Candidates(record)
            .Where(c => _byName.TryGetValue(c.EditorId, out var trait) && !GroupPresent(trait, record) && !dismissed.Contains(Qualified(c.EditorId)))
            .DistinctBy(c => c.EditorId)
            .Select(c => new Suggestion(Qualified(c.EditorId), c.Reason));

    private static string Qualified(string editorId) => $"vanilla:{editorId}";

    // the record already has this keyword or another of its exclusive group
    private bool GroupPresent(KeywordTrait trait, IRecordContext record) =>
        trait.Info.ExclusiveGroup is { } group
            ? traits.Where(t => t.Info.ExclusiveGroup == group).Any(t => t.IsPresent(record))
            : trait.IsPresent(record);

    private IEnumerable<(string EditorId, string Reason)> Candidates(IRecordContext record) => record.Record switch
    {
        IArmorGetter armor => Armor(armor, record.Name, (BipedObjectFlag)BipedSlotFlags.Of(record.BipedSlots ?? new HashSet<int>())),
        IWeaponGetter weapon => Weapon(weapon, record.Name),
        _ => [],
    };

    private IEnumerable<(string EditorId, string Reason)> Armor(IArmorGetter armor, string? name, BipedObjectFlag slots)
    {
        var type = armor.BodyTemplate?.ArmorType;
        var clothing = type == ArmorType.Clothing;
        if (type is { } weight)
        {
            yield return (weight switch { ArmorType.HeavyArmor => "ArmorHeavy", ArmorType.LightArmor => "ArmorLight", _ => "ArmorClothing" }, Strings.FormatReasonArmorType(weight));
        }
        (BipedObjectFlag Slot, string Armor, string Clothing)[] bySlot =
        [
            (BipedObjectFlag.Shield, "ArmorShield", "ArmorShield"),
            (BipedObjectFlag.Body, "ArmorCuirass", "ClothingBody"),
            (BipedObjectFlag.Head, "ArmorHelmet", "ClothingHead"),
            (BipedObjectFlag.Hair, "ArmorHelmet", "ClothingHead"),
            (BipedObjectFlag.Hands, "ArmorGauntlets", "ClothingHands"),
            (BipedObjectFlag.Feet, "ArmorBoots", "ClothingFeet"),
        ];
        if (bySlot.FirstOrDefault(s => slots.HasFlag(s.Slot)) is { Armor: not null } slot)
        {
            yield return (clothing ? slot.Clothing : slot.Armor, Strings.FormatReasonCoversSlot(slot.Slot));
        }
        (BipedObjectFlag Slot, string Keyword)[] jewelry =
            [(BipedObjectFlag.Amulet, "ClothingNecklace"), (BipedObjectFlag.Ring, "ClothingRing"), (BipedObjectFlag.Circlet, "ClothingCirclet")];
        var piece = jewelry.FirstOrDefault(j => slots.HasFlag(j.Slot));
        if (piece.Keyword is not null && !slots.HasFlag(BipedObjectFlag.Body))
        {
            yield return (piece.Keyword, Strings.FormatReasonCoversSlot(piece.Slot));
        }
        if (Material("ArmorMaterial", name, type) is { } material)
        {
            yield return material;
        }
        yield return piece.Keyword is not null ? ("VendorItemJewelry", Strings.ReasonJewelry) : clothing ? ("VendorItemClothing", Strings.ReasonClothing) : ("VendorItemArmor", Strings.ReasonArmor);
    }

    private IEnumerable<(string EditorId, string Reason)> Weapon(IWeaponGetter weapon, string? name)
    {
        var animation = weapon.Data?.AnimationType;
        var kind = animation switch
        {
            WeaponAnimationType.OneHandSword => "WeapTypeSword",
            WeaponAnimationType.OneHandDagger => "WeapTypeDagger",
            WeaponAnimationType.OneHandAxe => "WeapTypeWarAxe",
            WeaponAnimationType.OneHandMace => "WeapTypeMace",
            WeaponAnimationType.TwoHandSword => "WeapTypeGreatsword",
            WeaponAnimationType.TwoHandAxe => name is not null && HammerWords().IsMatch(name) ? "WeapTypeWarhammer" : "WeapTypeBattleaxe",
            WeaponAnimationType.Bow => "WeapTypeBow",
            WeaponAnimationType.Staff => "WeapTypeStaff",
            _ => null,
        };
        if (kind is not null)
        {
            yield return (kind, Strings.FormatReasonAnimationType(animation));
        }
        if (Material("WeapMaterial", name, null) is { } material)
        {
            yield return material;
        }
        yield return animation == WeaponAnimationType.Staff ? ("VendorItemStaff", Strings.ReasonStaff) : ("VendorItemWeapon", Strings.ReasonWeapon);
    }

    // the longest material named in the name, as a whole phrase; a DLC material's light or heavy variant must match the armor type
    private (string EditorId, string Reason)? Material(string family, string? name, ArmorType? type)
    {
        if (name is null)
        {
            return null;
        }
        var lowered = name.ToUpperInvariant();
        return traits
            .Where(t => t.Info.Name.Contains(family, StringComparison.Ordinal))
            .Select(t => (Trait: t, Phrase: Phrase(t.Info.DisplayName)))
            .Where(t => Variant(t.Trait.Info.Name, type) && Patterns.Of($@"\b{Regex.Escape(t.Phrase)}\b", RegexOptions.CultureInvariant).IsMatch(lowered))
            .OrderByDescending(t => t.Phrase.Length)
            .Select(t => ((string EditorId, string Reason)?)(t.Trait.Info.Name, Strings.FormatReasonNameContains(t.Trait.Info.DisplayName)))
            .FirstOrDefault();
    }

    private static string Phrase(string displayName) =>
        displayName.ToUpperInvariant().Replace(" LIGHT", "", StringComparison.Ordinal).Replace(" HEAVY", "", StringComparison.Ordinal);

    private static bool Variant(string editorId, ArmorType? type) =>
        (!editorId.EndsWith("Light", StringComparison.Ordinal) || type == ArmorType.LightArmor)
        && (!editorId.EndsWith("Heavy", StringComparison.Ordinal) || type == ArmorType.HeavyArmor);

    [GeneratedRegex(@"\b(hammer|warhammer|maul)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex HammerWords();
}
