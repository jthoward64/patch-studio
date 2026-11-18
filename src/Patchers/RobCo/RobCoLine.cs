// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.RobCo;

/// <summary>One line of an item patcher, as <c>object_armors.cpp</c> and its siblings match and apply it.</summary>
internal sealed class RobCoLine
{
    private static readonly HashSet<string> MatchKeys =
        [with(StringComparer.OrdinalIgnoreCase), "filterByKeywords", "filterByKeywordsOr", "filterByKeywordsExcluded", "filterByModNames"];

    private RobCoLine() { }

    public RuleSource Source { get; private init; } = null!;

    public IReadOnlyList<FormKey> Forms { get; private init; } = [];

    public IReadOnlyList<FormKey> Excluded { get; private init; } = [];

    public IReadOnlyList<FormKey?> All { get; private init; } = [];

    public IReadOnlyList<FormKey?> Any { get; private init; } = [];

    public IReadOnlyList<FormKey> None { get; private init; } = [];

    public IReadOnlyList<string> ModNames { get; private init; } = [];

    public IReadOnlyList<FormKey> Add { get; private init; } = [];

    public IReadOnlyList<FormKey> Remove { get; private init; } = [];

    public IReadOnlyDictionary<RecordField, double> Fields { get; private init; } = new Dictionary<RecordField, double>();

    /// <summary>Biped slots added to the armor and its addons, before <see cref="SlotsRemove"/>.</summary>
    public IReadOnlyList<int> SlotsAdd { get; private init; } = [];

    public IReadOnlyList<int> SlotsRemove { get; private init; } = [];

    public string? Name { get; private init; }

    /// <summary>Keys the line sets that this reproduction ignores; filter keys among them RobCo Patcher ignores too.</summary>
    public IReadOnlyList<string> Ignored { get; private init; } = [];

    /// <returns>The line; null with a reason when a filter cannot be reproduced.</returns>
    public static RobCoLine? Parse(string line, RuleSource source, RuleType type, out string? unsupported)
    {
        unsupported = null;
        var keys = RobCoKeys.All(line).ToList();
        var known = new HashSet<string>(MatchKeys, StringComparer.OrdinalIgnoreCase) { type.Filter, "keywordsToAdd", "fullName" };
        if (type.Excluded is { } excludedKey)
        {
            known.Add(excludedKey);
        }
        if (type.RemovesKeywords)
        {
            known.Add("keywordsToRemove");
        }
        if (type.BipedSlots)
        {
            known.UnionWith(["bipedSlotsToAdd", "bipedSlotsToRemove"]);
        }
        known.UnionWith(type.Fields?.Values ?? []);
        // the weapon patcher reads this key as "none" when absent
        var unknown = keys.Where(k => !known.Contains(k) && !(k.Equals("filterByHasAmmoFromWeaponList", StringComparison.OrdinalIgnoreCase) && RobCoKeys.Value(line, k) is "none")).ToList();
        // a filter RobCo reads but this does not evaluate makes the line unknowable; one RobCo never reads is just ignored
        if (unknown.FirstOrDefault(k => k.StartsWith("filter", StringComparison.OrdinalIgnoreCase) && RobCoFormat.ParsesFilter(type, k)) is { } filter)
        {
            unsupported = $"filters this reproduction does not evaluate ({filter})";
            return null;
        }
        var fields = new Dictionary<RecordField, double>();
        foreach (var (field, key) in type.Fields ?? new Dictionary<RecordField, string>())
        {
            if (RobCoKeys.Value(line, key) is { } text && double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var number))
            {
                fields[field] = number;
            }
        }
        return new RobCoLine
        {
            Source = source,
            Forms = FormList(RobCoKeys.Value(line, type.Filter)),
            Excluded = type.Excluded is { } excluded ? FormList(RobCoKeys.Value(line, excluded)) : [],
            All = [.. RobCoKeys.List(RobCoKeys.Value(line, "filterByKeywords")).Select(Form)],
            Any = [.. RobCoKeys.List(RobCoKeys.Value(line, "filterByKeywordsOr")).Select(Form)],
            None = FormList(RobCoKeys.Value(line, "filterByKeywordsExcluded")),
            ModNames = RobCoKeys.List(RobCoKeys.Value(line, "filterByModNames")),
            Add = FormList(RobCoKeys.Value(line, "keywordsToAdd")),
            Remove = type.RemovesKeywords ? FormList(RobCoKeys.Value(line, "keywordsToRemove")) : [],
            Fields = fields,
            SlotsAdd = type.BipedSlots ? Slots(RobCoKeys.Value(line, "bipedSlotsToAdd")) : [],
            SlotsRemove = type.BipedSlots ? Slots(RobCoKeys.Value(line, "bipedSlotsToRemove")) : [],
            Name = RobCoKeys.FullName(line),
            Ignored = unknown,
        };
    }

    /// <param name="record">The record.</param>
    /// <param name="has">Whether the record carries a keyword now.</param>
    public bool Matches(FormKey record, Func<FormKey, bool> has)
    {
        if (ModNames.Count > 0 && !ModNames.Any(m => m.Equals(record.ModKey.FileName.String, StringComparison.OrdinalIgnoreCase)))
        {
            return false;
        }
        var found = Forms.Contains(record);
        // unresolved keywords are skipped; a list with none resolved does not hold
        var resolvedAll = All.OfType<FormKey>().ToList();
        var resolvedAny = Any.OfType<FormKey>().ToList();
        var all = All.Count == 0 || (resolvedAll.Count > 0 && resolvedAll.All(has));
        var any = Any.Count == 0 || resolvedAny.Any(has);
        if ((All.Count > 0 || Any.Count > 0) && all && any)
        {
            found = true;
        }
        if (Forms.Count == 0 && All.Count == 0 && Any.Count == 0)
        {
            found = true;
        }
        return found && !None.Any(has) && !Excluded.Contains(record);
    }

    private static IReadOnlyList<int> Slots(string? value) => [.. RobCoKeys.List(value).Select(RuleSlots.Read).OfType<int>()];

    private static IReadOnlyList<FormKey> FormList(string? value) => [.. RobCoKeys.List(value).Select(Form).OfType<FormKey>()];

    // Plugin|hex, masked to a local ID as RobCo masks it
    private static FormKey? Form(string reference) =>
        reference.Split('|') is [var plugin, var id]
        && uint.TryParse(id.Trim().Replace("0x", "", StringComparison.OrdinalIgnoreCase), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var local)
        && ModKey.TryFromNameAndExtension(plugin.Trim()) is { } key
            ? new FormKey(key, local & 0xFFFFFF)
            : null;
}
