// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Vanilla;

/// <summary>Vanilla keywords a Skyrim armor or weapon's own data and name call for.</summary>
/// <remarks>A keyword whose exclusive group the record already has one of is not suggested.</remarks>
internal sealed partial class SkyrimSuggestions(string patcher, IReadOnlyList<KeywordTrait> traits)
    : KeywordSuggestions(patcher, new RecipeInfo("suggest", Strings.RecipeName, Strings.RecipeSkyrimDescription), traits)
{
    private readonly IReadOnlyList<(KeywordTrait Trait, Regex Named)> _armorMaterials = Materials(traits, "ArmorMaterial");
    private readonly IReadOnlyList<(KeywordTrait Trait, Regex Named)> _weaponMaterials = Materials(traits, "WeapMaterial");

    private static readonly (BipedObjectFlag Slot, string Armor, string Clothing)[] BySlot =
    [
        (BipedObjectFlag.Shield, "ArmorShield", "ArmorShield"),
        (BipedObjectFlag.Body, "ArmorCuirass", "ClothingBody"),
        (BipedObjectFlag.Head, "ArmorHelmet", "ClothingHead"),
        (BipedObjectFlag.Hair, "ArmorHelmet", "ClothingHead"),
        (BipedObjectFlag.Hands, "ArmorGauntlets", "ClothingHands"),
        (BipedObjectFlag.Feet, "ArmorBoots", "ClothingFeet"),
    ];

    private static readonly (BipedObjectFlag Slot, string Keyword)[] Jewelry =
        [(BipedObjectFlag.Amulet, "ClothingNecklace"), (BipedObjectFlag.Ring, "ClothingRing"), (BipedObjectFlag.Circlet, "ClothingCirclet")];

    private static readonly string[] Weights = ["ArmorHeavy", "ArmorLight", "ArmorClothing", "ArmorJewelry"];

    private static readonly string[] Vendors = ["VendorItemJewelry", "VendorItemClothing", "VendorItemArmor", "VendorItemStaff", "VendorItemWeapon"];

    private static readonly (WeaponAnimationType Animation, string Keyword)[] Kinds =
    [
        (WeaponAnimationType.OneHandSword, "WeapTypeSword"),
        (WeaponAnimationType.OneHandDagger, "WeapTypeDagger"),
        (WeaponAnimationType.OneHandAxe, "WeapTypeWarAxe"),
        (WeaponAnimationType.OneHandMace, "WeapTypeMace"),
        (WeaponAnimationType.TwoHandSword, "WeapTypeGreatsword"),
        (WeaponAnimationType.TwoHandAxe, "WeapTypeBattleaxe"),
        (WeaponAnimationType.Bow, "WeapTypeBow"),
        (WeaponAnimationType.Staff, "WeapTypeStaff"),
    ];

    public override IReadOnlySet<string> RecordTypes => ItemTypes.ArmorAndWeapon;

    protected override IEnumerable<string> EditorIds =>
    [
        .. Weights, .. BySlot.SelectMany(s => new[] { s.Armor, s.Clothing }), .. Jewelry.Select(j => j.Keyword), .. Vendors,
        .. Kinds.Select(k => k.Keyword), "WeapTypeWarhammer", .. _armorMaterials.Concat(_weaponMaterials).Select(m => m.Trait.Info.Name),
    ];

    protected override IEnumerable<(string EditorId, string Reason)> Candidates(IRecordContext record, bool running) => record.Record switch
    {
        IArmorGetter armor => Armor(armor, running ? record.Name : null, (BipedObjectFlag)BipedSlotFlags.Of(record.BipedSlots ?? new HashSet<int>())),
        IWeaponGetter weapon => Weapon(weapon, record.Name, running),
        _ => [],
    };

    // with a name, the material it names too
    private IEnumerable<(string EditorId, string Reason)> Armor(IArmorGetter armor, string? name, BipedObjectFlag slots)
    {
        var type = armor.BodyTemplate?.ArmorType;
        var clothing = type == ArmorType.Clothing;
        var slot = BySlot.FirstOrDefault(s => slots.HasFlag(s.Slot));
        // a jewelry slot beside an armor piece's is part of that piece
        var piece = slot.Armor is null ? Jewelry.FirstOrDefault(j => slots.HasFlag(j.Slot)) : default;
        if (clothing && piece.Keyword is not null)
        {
            yield return ("ArmorJewelry", Strings.FormatReasonCoversSlot(piece.Slot));
        }
        else if (type is { } weight)
        {
            yield return (weight switch { ArmorType.HeavyArmor => "ArmorHeavy", ArmorType.LightArmor => "ArmorLight", _ => "ArmorClothing" }, Strings.FormatReasonArmorType(weight));
        }
        if (slot.Armor is not null)
        {
            yield return (clothing ? slot.Clothing : slot.Armor, Strings.FormatReasonCoversSlot(slot.Slot));
        }
        if (piece.Keyword is not null)
        {
            yield return (piece.Keyword, Strings.FormatReasonCoversSlot(piece.Slot));
        }
        if (Material(_armorMaterials, name, type) is { } material)
        {
            yield return material;
        }
        yield return piece.Keyword is not null ? ("VendorItemJewelry", Strings.ReasonJewelry) : clothing ? ("VendorItemClothing", Strings.ReasonClothing) : ("VendorItemArmor", Strings.ReasonArmor);
    }

    private IEnumerable<(string EditorId, string Reason)> Weapon(IWeaponGetter weapon, string? name, bool running)
    {
        var animation = weapon.Data?.AnimationType;
        var kind = animation == WeaponAnimationType.TwoHandAxe && name is not null && HammerWords().IsMatch(name)
            ? "WeapTypeWarhammer"
            : Kinds.FirstOrDefault(k => k.Animation == animation).Keyword;
        if (kind is not null)
        {
            yield return (kind, Strings.FormatReasonAnimationType(animation));
        }
        if (running && Material(_weaponMaterials, name, null) is { } material)
        {
            yield return material;
        }
        yield return animation == WeaponAnimationType.Staff ? ("VendorItemStaff", Strings.ReasonStaff) : ("VendorItemWeapon", Strings.ReasonWeapon);
    }

    // the longest material named in the name, as a whole phrase; a DLC material's light or heavy variant must match the armor type
    private static (string EditorId, string Reason)? Material(IReadOnlyList<(KeywordTrait Trait, Regex Named)> materials, string? name, ArmorType? type)
    {
        if (name is null)
        {
            return null;
        }
        var upper = name.ToUpperInvariant();
        foreach (var (trait, named) in materials)
        {
            if (Variant(trait.Info.Name, type) && named.IsMatch(upper))
            {
                return (trait.Info.Name, Strings.FormatReasonNameContains(trait.Info.DisplayName));
            }
        }
        return null;
    }

    // a family's materials with what finds each in an upper-case name, the longest phrase first
    private static List<(KeywordTrait Trait, Regex Named)> Materials(IReadOnlyList<KeywordTrait> traits, string family) =>
    [
        .. traits.Where(t => t.Info.Name.Contains(family, StringComparison.Ordinal))
            .Select(t => (Trait: t, Phrase: Phrase(t.Info.DisplayName)))
            .OrderByDescending(t => t.Phrase.Length)
            .Select(t => (t.Trait, Patterns.Of($@"\b{Regex.Escape(t.Phrase)}\b", RegexOptions.CultureInvariant))),
    ];

    private static string Phrase(string displayName) =>
        displayName.ToUpperInvariant().Replace(" LIGHT", "", StringComparison.Ordinal).Replace(" HEAVY", "", StringComparison.Ordinal);

    private static bool Variant(string editorId, ArmorType? type) =>
        (!editorId.EndsWith("Light", StringComparison.Ordinal) || type == ArmorType.LightArmor)
        && (!editorId.EndsWith("Heavy", StringComparison.Ordinal) || type == ArmorType.HeavyArmor);

    [GeneratedRegex(@"\b(hammer|warhammer|maul)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex HammerWords();
}
