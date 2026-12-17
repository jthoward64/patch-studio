// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Vanilla;

/// <summary>Vanilla keywords a Skyrim item's own data and name call for, its material aside.</summary>
/// <remarks>A keyword whose exclusive group the record already has one of is not suggested.</remarks>
internal sealed partial class SkyrimSuggestions(string patcher, IReadOnlyList<KeywordTrait> traits, Func<FormKey, string?> editorId)
    : KeywordSuggestions(patcher, new RecipeInfo("suggest", Strings.RecipeName, Strings.RecipeSkyrimDescription), traits)
{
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

    private static readonly IReadOnlySet<string> Types = new HashSet<string>([.. ItemTypes.ArmorAndWeapon, .. VendorItems.RecordTypes]);

    public override IReadOnlySet<string> RecordTypes => Types;

    protected override IEnumerable<string> EditorIds =>
    [
        .. Weights, .. BySlot.SelectMany(s => new[] { s.Armor, s.Clothing }), .. Jewelry.Select(j => j.Keyword), .. Vendors,
        .. Kinds.Select(k => k.Keyword), "WeapTypeWarhammer", Warmth.Warm, .. VendorItems.EditorIds,
    ];

    protected override IEnumerable<(string EditorId, string Reason)> Candidates(IRecordContext record, bool running) => record.Record switch
    {
        IArmorGetter armor =>
        [
            .. Armor(armor, (BipedObjectFlag)BipedSlotFlags.Of(record.BipedSlots ?? new HashSet<int>())),
            .. Warmth.WarmBy(record) is { } reason ? [(Warmth.Warm, reason)] : Array.Empty<(string, string)>(),
        ],
        IWeaponGetter weapon => Weapon(weapon, record.Name),
        _ => VendorItems.For(record, editorId),
    };

    private static IEnumerable<(string EditorId, string Reason)> Armor(IArmorGetter armor, BipedObjectFlag slots)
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
        yield return piece.Keyword is not null ? ("VendorItemJewelry", Strings.ReasonJewelry) : clothing ? ("VendorItemClothing", Strings.ReasonClothing) : ("VendorItemArmor", Strings.ReasonArmor);
    }

    private static IEnumerable<(string EditorId, string Reason)> Weapon(IWeaponGetter weapon, string? name)
    {
        var animation = weapon.Data?.AnimationType;
        var kind = animation == WeaponAnimationType.TwoHandAxe && name is not null && HammerWords().IsMatch(name)
            ? "WeapTypeWarhammer"
            : Kinds.FirstOrDefault(k => k.Animation == animation).Keyword;
        if (kind is not null)
        {
            yield return (kind, Strings.FormatReasonAnimationType(animation));
        }
        yield return animation == WeaponAnimationType.Staff ? ("VendorItemStaff", Strings.ReasonStaff) : ("VendorItemWeapon", Strings.ReasonWeapon);
    }

    [GeneratedRegex(@"\b(hammer|warhammer|maul)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex HammerWords();
}
