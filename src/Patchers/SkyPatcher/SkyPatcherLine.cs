// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.SkyPatcher;

/// <summary>One item line as SkyPatcher's <c>compileRule</c> and <c>runProgram</c> match it (<c>armor.cpp</c>, <c>formfilter.cpp</c>).</summary>
internal sealed class SkyPatcherLine
{
    private SkyPatcherLine() { }

    public required RuleSource Source { get; init; }

    /// <summary>Records named outright, patched without further checks; by form, or by editor ID.</summary>
    public required IReadOnlyList<string> Objects { get; init; }

    public required IReadOnlyList<string> ObjectsExcluded { get; init; }

    public required IReadOnlyList<FormKey> All { get; init; }

    public required IReadOnlyList<FormKey> Any { get; init; }

    /// <summary>Whether <c>filterByKeywords</c> was given, resolved or not.</summary>
    public required bool AllListed { get; init; }

    /// <summary>Whether <c>filterByKeywordsOr</c> was given, resolved or not.</summary>
    public required bool AnyListed { get; init; }

    public required IReadOnlyList<FormKey> None { get; init; }

    public required IReadOnlyList<string> EditorIdAll { get; init; }

    public required IReadOnlyList<string> EditorIdAny { get; init; }

    public required IReadOnlyList<string> EditorIdNone { get; init; }

    public required IReadOnlyList<string> NameAll { get; init; }

    public required IReadOnlyList<string> NameAny { get; init; }

    public required IReadOnlyList<string> NameNone { get; init; }

    public required IReadOnlyList<string> ModNames { get; init; }

    public required bool Gated { get; init; }

    public required IReadOnlyList<FormKey> Add { get; init; }

    public required IReadOnlyList<FormKey> Remove { get; init; }

    public required IReadOnlyDictionary<RecordField, double> Fields { get; init; }

    /// <summary>Biped slots added to the armor and its addons, before <see cref="SlotsRemove"/>.</summary>
    public required IReadOnlyList<int> SlotsAdd { get; init; }

    public required IReadOnlyList<int> SlotsRemove { get; init; }

    public string? Name { get; init; }

    /// <summary>Keys ignored here: actions not reproduced, or filters this folder never reads.</summary>
    public required IReadOnlyList<string> Ignored { get; init; }

    /// <returns>The line; null with a reason when a filter cannot be reproduced.</returns>
    public static SkyPatcherLine? Parse(string text, RuleSource source, RuleType type, IModlistContext modlist, out string? unsupported)
    {
        unsupported = null;
        var clauses = new SkyPatcherClauses(text);
        var known = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "keywordsToAdd", "fullName" };
        if (type.RemovesKeywords)
        {
            known.Add("keywordsToRemove");
        }
        if (type.BipedSlots)
        {
            known.UnionWith(["bipedSlotsToAdd", "bipedSlotsToRemove"]);
        }
        known.UnionWith(type.Fields?.Values ?? []);
        var ignored = new List<string>();
        foreach (var key in clauses.Keys.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (SkyPatcherFilters.Parses(type.Folder, key))
            {
                if (!SkyPatcherFilters.Reproduces(type.Filter, key))
                {
                    unsupported = $"filters this reproduction does not evaluate ({key})";
                    return null;
                }
            }
            else if (!known.Contains(key))
            {
                ignored.Add(key);
            }
        }
        var gates = clauses.List("hasPlugins");
        var gatesAny = clauses.List("hasPluginsOr");
        var all = Keywords(clauses.List("filterByKeywords"), modlist);
        var any = Keywords(clauses.List("filterByKeywordsOr"), modlist);
        var fields = new Dictionary<RecordField, double>();
        foreach (var (field, key) in type.Fields ?? new Dictionary<RecordField, string>())
        {
            if (clauses.Value(key) is { } value && double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number))
            {
                fields[field] = number;
            }
        }
        return new SkyPatcherLine
        {
            Source = source,
            Objects = clauses.List(type.Filter),
            ObjectsExcluded = clauses.List(type.Filter + "Excluded"),
            All = all,
            Any = any,
            AllListed = clauses.List("filterByKeywords").Count > 0,
            AnyListed = clauses.List("filterByKeywordsOr").Count > 0,
            None = Keywords(clauses.List("filterByKeywordsExcluded"), modlist),
            EditorIdAll = Lower(clauses.List("filterByEditorIdContains")),
            EditorIdAny = Lower(clauses.List("filterByEditorIdContainsOr")),
            EditorIdNone = Lower(clauses.List("filterByEditorIdContainsExcluded")),
            NameAll = Lower(clauses.List("filterByNameContains")),
            NameAny = Lower(clauses.List("filterByNameContainsOr")),
            NameNone = Lower(clauses.List("filterByNameContainsExcluded")),
            ModNames = clauses.List("filterByModNames"),
            Gated = (gates.Count > 0 && !gates.All(p => Loaded(p, modlist))) || (gatesAny.Count > 0 && !gatesAny.Any(p => Loaded(p, modlist))),
            Add = Keywords(clauses.List("keywordsToAdd"), modlist),
            Remove = type.RemovesKeywords ? Keywords(clauses.List("keywordsToRemove"), modlist) : [],
            Fields = fields,
            SlotsAdd = type.BipedSlots ? Slots(clauses.List("bipedSlotsToAdd")) : [],
            SlotsRemove = type.BipedSlots ? Slots(clauses.List("bipedSlotsToRemove")) : [],
            Name = clauses.Tilde("fullName"),
            Ignored = ignored,
        };
    }

    /// <param name="record">The record.</param>
    /// <param name="has">Whether the record carries a keyword now.</param>
    public bool Matches(IRecordContext record, Func<FormKey, bool> has)
    {
        if (Gated)
        {
            return false;
        }
        if (Objects.Any(o => Names(o, record)))
        {
            return true;
        }
        var positives = AllListed || AnyListed || EditorIdAll.Count + EditorIdAny.Count + NameAll.Count + NameAny.Count > 0;
        if (Objects.Count > 0 && !positives)
        {
            return false;
        }
        // filterByModNames is an exact, case-sensitive match on the plugin that creates the record
        if (ModNames.Count > 0 && !ModNames.Contains(record.FormKey.ModKey.FileName.String, StringComparer.Ordinal))
        {
            return false;
        }
        var editorId = KidLower(record.EditorId);
        var name = KidLower(record.Name);
        var found =
            KeywordsHold(has)
            || Strings(EditorIdAll, EditorIdAny, editorId)
            || Strings(NameAll, NameAny, name)
            || (Objects.Count == 0 && !positives);
        return found
            && !None.Any(has)
            && !ObjectsExcluded.Any(o => Names(o, record))
            && !EditorIdNone.Any(n => editorId.Contains(n, StringComparison.Ordinal))
            && !NameNone.Any(n => name.Contains(n, StringComparison.Ordinal));
    }

    // a given AND or OR list holds only through keywords that resolved; with none resolved it holds for nothing
    private bool KeywordsHold(Func<FormKey, bool> has) =>
        (AllListed || AnyListed)
        && (!AllListed || (All.Count > 0 && All.All(has)))
        && (!AnyListed || Any.Any(has));

    private static bool Strings(IReadOnlyList<string> all, IReadOnlyList<string> any, string text) =>
        (all.Count > 0 || any.Count > 0)
        && (all.Count == 0 || all.All(n => text.Contains(n, StringComparison.Ordinal)))
        && (any.Count == 0 || any.Any(n => text.Contains(n, StringComparison.Ordinal)));

    private static bool Names(string reference, IRecordContext record) =>
        Form(reference) is { } form ? form == record.FormKey : string.Equals(reference, record.EditorId, StringComparison.OrdinalIgnoreCase);

    private static IReadOnlyList<FormKey> Keywords(IReadOnlyList<string> references, IModlistContext modlist) =>
        [.. references.Select(r => Form(r) is { } form ? (modlist.KeywordEditorId(form) is not null ? form : null) : modlist.FindKeyword(r)).OfType<FormKey>()];

    // Plugin|hex, masked to a local ID as SkyPatcher masks it
    private static FormKey? Form(string reference) =>
        reference.Split('|') is [var plugin, var id]
        && uint.TryParse(id.Trim().Replace("0x", "", StringComparison.OrdinalIgnoreCase), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var local)
        && ModKey.TryFromNameAndExtension(plugin.Trim()) is { } key
            ? new FormKey(key, local & 0xFFFFFF)
            : null;

    private static IReadOnlyList<int> Slots(IReadOnlyList<string> entries) => [.. entries.Select(RuleSlots.Read).OfType<int>()];

    private static bool Loaded(string plugin, IModlistContext modlist) => ModKey.TryFromNameAndExtension(plugin) is { } key && modlist.IsActive(key);

    private static IReadOnlyList<string> Lower(IReadOnlyList<string> texts) => [.. texts.Select(KidLower)];

    private static string KidLower(string? text) => SkyPatcherText.Lower(text ?? "");
}
