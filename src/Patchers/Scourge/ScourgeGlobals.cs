// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using Mutagen.Bethesda.Fallout4;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Scourge;

/// <summary>A stat's Globals in one set, each null where the load order has none.</summary>
internal sealed record ScourgeFields(double? Enable, double? Min, double? Max, double? Bias)
{
    public static ScourgeFields None { get; } = new(null, null, null, null);

    /// <summary>These, each Global this set lacks kept from <paramref name="earlier"/> (BuildValueList).</summary>
    public ScourgeFields Over(ScourgeFields earlier) => new(Enable ?? earlier.Enable, Min ?? earlier.Min, Max ?? earlier.Max, Bias ?? earlier.Bias);

    /// <summary>The range rolled; null without both a minimum and a maximum, which leaves the stat alone (RecalculateStats).</summary>
    /// <param name="stat">The stat, as Scale is enabled only at exactly 1.</param>
    /// <param name="mult">The matching filter's multiplier.</param>
    /// <param name="excluded">Whether the actor carries the stat's exclusion keyword.</param>
    public StatRange? Range(NpcStat stat, double mult, bool excluded) =>
        Min is { } min && Max is { } max
            ? new StatRange(min, max, Bias ?? 0.5, mult, !excluded && Enable is { } enable && (stat == NpcStat.Scale ? enable == 1 : enable != 0))
            : null;
}

/// <summary>SCOURGE's Global sets, read as the load order leaves them, named <c>SCOURGE_set_stat_field</c>.</summary>
internal sealed class ScourgeGlobals(IModlistContext modlist)
{
    private static readonly string[] GlobalTypes = ["GlobalFloat", "GlobalInt", "GlobalShort"];

    private readonly ConcurrentDictionary<string, IReadOnlyDictionary<NpcStat, ScourgeFields>> _sets = new(StringComparer.Ordinal);

    /// <summary>Each stat's Globals in the set.</summary>
    public IReadOnlyDictionary<NpcStat, ScourgeFields> Of(string set) => _sets.GetOrAdd(set, Read);

    /// <summary>Whether the load order has any Global of the set.</summary>
    public bool Has(string set) => Of(set).Values.Any(f => f != ScourgeFields.None);

    private IReadOnlyDictionary<NpcStat, ScourgeFields> Read(string set) =>
        ScourgeStats.All.ToDictionary(s => s, s =>
        {
            var name = $"SCOURGE_{set}_{ScourgeStats.Name(s)}_";
            return new ScourgeFields(Value(name + "Enable"), Value(name + "Min"), Value(name + "Max"), Value(name + "Bias"));
        });

    private double? Value(string editorId) =>
        GameEditorIds.For(modlist).Find(editorId) is { } form
        && GlobalTypes.FirstOrDefault(t => modlist.IsRecordType(form, t) == true) is { } type
            ? modlist.Record(form, type)?.Record switch
            {
                IGlobalFloatGetter { Data: { } value } => Floats.Shortest(value),
                IGlobalIntGetter value => value.Data,
                IGlobalShortGetter value => value.Data,
                _ => null,
            }
            : null;
}
