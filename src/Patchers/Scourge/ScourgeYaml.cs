// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;

namespace PatchStudio.Patchers.Scourge;

/// <summary>A SCOURGE YAML file giving each set's NPCs its Globals, NPCs by FormID and plugin as the shipped DLL finds them.</summary>
internal static class ScourgeYaml
{
    public static IEnumerable<string> Lines(IReadOnlyList<ScourgeSet> sets)
    {
        foreach (var set in sets)
        {
            yield return $"{set.Name}:";
            yield return "  GlobalVariables:";
            yield return $"    String: {set.Name}";
            yield return "  Forms:";
            foreach (var npc in set.Npcs)
            {
                var id = $"FormID: {npc.FormKey.ID.ToString("X", CultureInfo.InvariantCulture)}";
                if (npc.EditorId is { Length: > 0 } editorId)
                {
                    yield return $"    - EditorID: {Quoted(editorId)}";
                    yield return $"      {id}";
                }
                else
                {
                    yield return $"    - {id}";
                }
                yield return $"      Plugin: {Quoted(npc.FormKey.ModKey.FileName)}";
            }
            var mults = set.Ranges.Where(r => r.Value.Mult != 1).OrderBy(r => r.Key).ToList();
            if (mults.Count > 0)
            {
                yield return "  ActorValues:";
                foreach (var (stat, range) in mults)
                {
                    yield return $"    {ScourgeStats.Name(stat)}:";
                    yield return $"      Mult: {range.Mult.ToString("R", CultureInfo.InvariantCulture)}";
                }
            }
            yield return "";
        }
    }

    private static string Quoted(string text) => $"'{text.Replace("'", "''", StringComparison.Ordinal)}'";
}
