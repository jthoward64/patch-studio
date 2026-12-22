// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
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

/// <summary>SCOURGE's Global sets, read as the load order leaves them, named <c>SCOURGE_set_stat_field</c>, with those of a plugin a project's
/// layer is written to over them.</summary>
internal sealed class ScourgeGlobals(IModlistContext modlist)
{
    private static readonly string[] GlobalTypes = ["GlobalFloat", "GlobalInt", "GlobalShort"];

    private readonly ConcurrentDictionary<string, IReadOnlyDictionary<NpcStat, ScourgeFields>> _sets = new(StringComparer.Ordinal);

    // by editor ID, from plugins laid over the data folder that the load order cannot list yet
    private readonly Lazy<IReadOnlyDictionary<string, double>> _written = new(() => Written(modlist));

    /// <summary>What every rolled value of the stat is multiplied by; 1 where the load order has no such Global.</summary>
    public double Mult(NpcStat stat) => Value(ScourgeStats.GlobalMult(stat)) ?? 1;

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
        _written.Value.TryGetValue(editorId, out var written) ? written
        : GameEditorIds.For(modlist).Find(editorId) is { } form ? Value(form)
        : null;

    private double? Value(FormKey form) =>
        GlobalTypes.FirstOrDefault(t => modlist.IsRecordType(form, t) == true) is { } type
            ? Data(modlist.Record(form, type)?.Record)
            : null;

    private static double? Data(IMajorRecordGetter? global) => global switch
    {
        IGlobalFloatGetter { Data: { } value } => Floats.Shortest(value),
        IGlobalIntGetter value => value.Data,
        IGlobalShortGetter value => value.Data,
        _ => null,
    };

    private static Dictionary<string, double> Written(IModlistContext modlist)
    {
        var values = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        foreach (var path in modlist.FilesUnder("", nested: false).Where(p => ModKey.TryFromNameAndExtension(p, out _) && modlist.Installed(p) is null))
        {
            using var stream = modlist.OpenFile(path);
            if (stream is null)
            {
                continue;
            }
            using var plugin = Fallout4Mod.CreateFromBinaryOverlay(stream, Fallout4Release.Fallout4, ModKey.FromNameAndExtension(path));
            foreach (var global in plugin.Globals)
            {
                if (global.EditorID is { } editorId && Data(global) is { } value)
                {
                    values[editorId] = value;
                }
            }
        }
        return values;
    }
}
