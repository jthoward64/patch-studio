// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Ier;

/// <summary>What an Item Equip Restrictor keyword restricts, by its editor ID's start (RestrictData.cpp:170-185).</summary>
/// <param name="Prefix">The start, through the first colon.</param>
/// <param name="RecordTypes">The records whose keyword IER asks about: equipped items and spells, picked up items, or cast spells (Hooks.cpp, Manager.cpp:65-90, 161).</param>
internal sealed record IerKind(string Prefix, IReadOnlySet<string> RecordTypes)
{
    public static readonly IerKind Equip = new("RestrictEquip:", new HashSet<string> { "Armor", "Weapon", "Ammunition", "Spell" });
    public static readonly IerKind PickUp = new("RestrictPickUp:", ItemTypes.Inventory);
    public static readonly IerKind Cast = new("RestrictCast:", new HashSet<string> { "Spell" });

    public static IReadOnlyList<IerKind> All { get; } = [Equip, PickUp, Cast];

    public string Category => Prefix switch
    {
        "RestrictEquip:" => Strings.CategoryEquip,
        "RestrictPickUp:" => Strings.CategoryPickUp,
        _ => Strings.CategoryCast,
    };

    /// <param name="who">The actors it allows, described.</param>
    public string Describe(string who) => Prefix switch
    {
        "RestrictEquip:" => Strings.FormatEquipDescription(who),
        "RestrictPickUp:" => Strings.FormatPickUpDescription(who),
        _ => Strings.FormatCastDescription(who),
    };

    /// <summary>The kind an editor ID names; null for a keyword IER ignores.</summary>
    public static IerKind? Of(string editorId) => All.FirstOrDefault(k => editorId.StartsWith(k.Prefix, StringComparison.Ordinal));
}
