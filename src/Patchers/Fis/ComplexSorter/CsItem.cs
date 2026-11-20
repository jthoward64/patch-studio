// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Fis.ComplexSorter;

/// <summary>What Complex Sorter's rules read from an armor or weapon.</summary>
/// <param name="RecordType">The record's signature, such as <c>ARMO</c>.</param>
/// <param name="EditorId">Its editor ID.</param>
/// <param name="Name">Its name; empty when it has none.</param>
/// <param name="Keywords">Its keywords' editor IDs.</param>
/// <param name="Slots">Its biped slots, by number from 30.</param>
/// <param name="IsArmor">Complex Sorter's <c>recordIsArmor</c>: an armor rating with <c>ObjectTypeArmor</c> or <c>ArmorTypeHat</c>, or resistances above 2.</param>
/// <param name="AnimationType">A weapon's animation type as xEdit names it; empty for armor.</param>
/// <param name="NamingRule">The editor ID of its instance naming rule; null when it has none.</param>
/// <param name="NonPlayable">Whether its record flags make it non-playable.</param>
/// <param name="Master">The base name of the plugin that defines it.</param>
/// <param name="Winner">The base name of the plugin whose version wins.</param>
internal sealed record CsItem(
    string RecordType,
    string EditorId,
    string Name,
    IReadOnlySet<string> Keywords,
    IReadOnlySet<int> Slots,
    bool IsArmor,
    string AnimationType,
    string? NamingRule,
    bool NonPlayable,
    string Master,
    string Winner)
{
    /// <summary>The plugins whose own rule files apply, winner first.</summary>
    public IEnumerable<string> Sources => Winner == Master ? [Winner] : [Winner, Master];
}
