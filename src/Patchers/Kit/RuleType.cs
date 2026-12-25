// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.Kit;

public enum RuleDistribution
{
    None,
    LeveledList,
    Container,
    Npc,

    /// <summary>A plain list of forms, such as an outfit's.</summary>
    FormsToAdd,
}

/// <summary>How a line-based runtime patcher handles one record type: its folder, filter key and the actions it parses.</summary>
/// <param name="Folder">The folder under the patcher's root.</param>
/// <param name="Filter">The key naming records by form.</param>
/// <param name="Switch">The <c>[Patcher]</c> switch that enables the folder; off when missing.</param>
/// <param name="AddsKeywords">Parses <c>keywordsToAdd</c>.</param>
/// <param name="RemovesKeywords">Parses <c>keywordsToRemove</c>.</param>
/// <param name="Names">Parses <c>fullName</c>.</param>
/// <param name="Fields">The key for each field it sets.</param>
/// <param name="Distribution">How items are added to it.</param>
/// <param name="FormList">Parses <c>formsToAdd</c> for form lists.</param>
/// <param name="Excluded">The key excluding records by form, if the type has one.</param>
/// <param name="BipedSlots">Parses <c>bipedSlotsToAdd</c> and <c>bipedSlotsToRemove</c>, which change an armor and its addons.</param>
/// <param name="Links">The key for each link it sets.</param>
/// <param name="Flags">The keys it turns flags on and off with.</param>
/// <param name="FlagSwitches">Switch keys that turn a flag on, written <c>key=true</c>; they cannot turn it off.</param>
/// <param name="Feature">A <c>[Features]</c> switch the folder also needs, beside its own.</param>
/// <param name="Properties">How it adds and removes object mod properties, when it does.</param>
/// <param name="AttachParentSlots">Parses <c>attachParentSlotKeywordsToAdd</c> and <c>attachParentSlotKeywordsToRemove</c>.</param>
/// <param name="KeywordKeys">The keys it adds and removes keywords with, when not <c>keywordsToAdd</c> and <c>keywordsToRemove</c>.</param>
/// <param name="Reaches">Whether the patcher is known to reach a record of the type; null for every one.</param>
/// <param name="Entries">The keys for each list of the record it puts forms in and takes them out of.</param>
/// <param name="KeywordFilters">Reads <c>filterByKeywords</c>, <c>filterByKeywordsOr</c> and <c>filterByKeywordsExcluded</c> as the record's keywords, scanning every record of the type when no positive filter is given.</param>
/// <param name="SlotKey">The key a rule line lists biped slots under for a record taking one of them; null where it has none.</param>
/// <param name="SlotKeyIsGroup">
/// Whether <paramref name="SlotKey"/> is a filter group of its own, which a record passes by passing it or the keyword group, rather than a test on top of the keywords.
/// </param>
/// <param name="WholeFields">The fields whose keys are read as whole numbers, cutting a fraction off, and so are written rounded.</param>
public sealed record RuleType(
    string Folder,
    string Filter,
    string Switch,
    bool AddsKeywords = false,
    bool RemovesKeywords = false,
    bool Names = false,
    IReadOnlyDictionary<RecordField, string>? Fields = null,
    RuleDistribution Distribution = RuleDistribution.None,
    bool FormList = false,
    string? Excluded = null,
    bool BipedSlots = false,
    IReadOnlyDictionary<RecordLink, LinkKey>? Links = null,
    FlagKeys? Flags = null,
    KeywordKeys? KeywordKeys = null,
    bool AttachParentSlots = false,
    ObjectModPropertyKeys? Properties = null,
    IReadOnlyDictionary<RecordFlagKind, string>? FlagSwitches = null,
    string? Feature = null,
    Func<Contract.IRecordContext, bool>? Reaches = null,
    IReadOnlyDictionary<Contract.RecordList, EntryKeys>? Entries = null,
    bool KeywordFilters = false,
    string? SlotKey = null,
    bool SlotKeyIsGroup = false,
    IReadOnlyList<RecordField>? WholeFields = null)
{
    /// <summary>The key setting a field in <see cref="Fields"/> to the value, rounded as a plugin stores it where the key takes a whole number.</summary>
    public string Setting(RecordField field, double value) =>
        $"{Fields![field]}={(WholeFields?.Contains(field) == true ? Math.Round(value, MidpointRounding.AwayFromZero) : value).ToString(CultureInfo.InvariantCulture)}";

    /// <summary>Field keys by field, for <see cref="Fields"/>.</summary>
    public static IReadOnlyDictionary<RecordField, string> FieldKeys(params (string Key, RecordField Field)[] fields) => fields.ToDictionary(f => f.Field, f => f.Key);
}
