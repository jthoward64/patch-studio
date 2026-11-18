// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Flm;

/// <summary>The form types a collection may name, in the order FLM scans them, each with the record type it scans
/// (FormType.hpp:7-28, Manipulator.hpp:1048-1070).</summary>
internal static class FlmFormTypes
{
    /// <summary>Each lower-case form type and the record type scanned for it; <c>magiceffect</c> scans armor.</summary>
    public static IReadOnlyList<(string FormType, string RecordType)> Scanned { get; } =
    [
        ("armor", "Armor"),
        ("weapon", "Weapon"),
        ("ammo", "Ammunition"),
        ("magiceffect", "Armor"),
        ("alchemyitem", "Ingestible"),
        ("scroll", "Scroll"),
        ("location", "Location"),
        ("ingredient", "Ingredient"),
        ("book", "Book"),
        ("misc", "MiscItem"),
        ("key", "Key"),
        ("soulgem", "SoulGem"),
        ("activator", "Activator"),
        ("flora", "Flora"),
        ("furniture", "Furniture"),
        ("race", "Race"),
        ("talkingactivator", "TalkingActivator"),
        ("enchantment", "ObjectEffect"),
        ("npc", "Npc"),
        ("spell", "Spell"),
    ];

    /// <summary>The record type scanned for a form type; null for one FLM does not take.</summary>
    public static string? RecordType(string formType) => Scanned.FirstOrDefault(s => s.FormType == formType).RecordType;
}
