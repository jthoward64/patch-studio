// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.Scourge;

/// <summary>The fields of a stat's Globals SCOURGE reads; it never reads <c>Influence</c>.</summary>
internal enum ScourgeField
{
    Enable,
    Min,
    Max,
    Bias,
}

/// <summary>A plugin of the sets' Globals, a float each, named as SCOURGE looks them up.</summary>
internal static class ScourgeGlobalsPlugin
{
    /// <returns>The plugin, and the form each set's stat field is.</returns>
    public static (Fallout4Mod Plugin, IReadOnlyDictionary<(string Set, NpcStat Stat, ScourgeField Field), FormKey> Globals) Of(ModKey plugin, IReadOnlyList<ScourgeSet> sets)
    {
        var mod = new Fallout4Mod(plugin, Fallout4Release.Fallout4);
        var globals = new Dictionary<(string, NpcStat, ScourgeField), FormKey>();
        foreach (var set in sets)
        {
            foreach (var (stat, range) in set.Ranges.OrderBy(r => ScourgeStats.Name(r.Key), StringComparer.Ordinal))
            {
                foreach (var field in Enum.GetValues<ScourgeField>())
                {
                    var global = new GlobalFloat(mod)
                    {
                        EditorID = $"SCOURGE_{set.Name}_{ScourgeStats.Name(stat)}_{field}",
                        Data = (float)Value(range, field),
                    };
                    mod.Globals.Add(global);
                    globals[(set.Name, stat, field)] = global.FormKey;
                }
            }
        }
        return (mod, globals);
    }

    public static double Value(StatRange range, ScourgeField field) => field switch
    {
        ScourgeField.Enable => range.Enabled ? 1 : 0,
        ScourgeField.Min => range.Min,
        ScourgeField.Max => range.Max,
        ScourgeField.Bias => range.Bias,
        _ => throw new ArgumentOutOfRangeException(nameof(field)),
    };
}
