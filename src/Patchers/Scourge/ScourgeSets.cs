// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Scourge;

/// <summary>A Global set the export writes: the ranges it gives, and the NPCs given exactly those.</summary>
/// <param name="Name">The string its Globals are named with, <c>SCOURGE_name_stat_field</c>.</param>
/// <param name="Title">What its MCM page is called: the races, or failing one, the NPCs it covers.</param>
/// <param name="Ranges">Every stat it sets, as each of its NPCs ends up with it.</param>
/// <param name="Npcs">The NPCs its filter names.</param>
internal sealed record ScourgeSet(string Name, string Title, IReadOnlyDictionary<NpcStat, StatRange> Ranges, IReadOnlyList<IRecordContext> Npcs);

/// <summary>The Global sets for NPCs' ranges: one per distinct combination, named from the plugin and the race the NPCs share, or a short hash.</summary>
internal static class ScourgeSets
{
    private const int Listed = 3;

    /// <param name="plugin">The written plugin's name, without extension.</param>
    /// <param name="ranges">Every stat range each NPC ends up with.</param>
    /// <param name="modlist">Finds the NPCs' races.</param>
    public static IReadOnlyList<ScourgeSet> Of(string plugin, IReadOnlyDictionary<IRecordContext, IReadOnlyDictionary<NpcStat, StatRange>> ranges, IModlistContext modlist)
    {
        var stem = new string([.. plugin.Where(char.IsAsciiLetterOrDigit)]);
        var groups = ranges.Where(r => r.Value.Count > 0).GroupBy(r => Key(r.Value), StringComparer.Ordinal)
            .Select(g => (g.Key, Ranges: g.First().Value, Npcs: g.Select(r => r.Key).OrderBy(n => n.FormKey.ToString(), StringComparer.Ordinal).ToList()))
            .OrderBy(g => g.Key, StringComparer.Ordinal)
            .ToList();
        var races = groups.ToDictionary(g => g.Key, g => g.Npcs.Select(n => n.Link(RecordLink.Race)).Distinct().ToList(), StringComparer.Ordinal);
        string? OneRace(string key) => races[key] is [{ } race] && modlist.Record(race, "Race")?.EditorId is { Length: > 0 } editorId ? editorId : null;
        var shared = groups.Select(g => OneRace(g.Key)).OfType<string>().GroupBy(r => r, StringComparer.OrdinalIgnoreCase).Where(r => r.Count() > 1).Select(r => r.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return [.. groups.Select(g => new ScourgeSet(
            $"{stem}_{(OneRace(g.Key) is { } race && !shared.Contains(race) ? new string([.. race.Where(char.IsAsciiLetterOrDigit)]) : Hash(g.Key))}",
            Title([.. races[g.Key].OfType<FormKey>().Select(r => modlist.Record(r, "Race")).OfType<IRecordContext>()], g.Npcs),
            g.Ranges,
            g.Npcs))];
    }

    private static string Title(List<IRecordContext> races, List<IRecordContext> npcs)
    {
        var named = (races.Count > 0 ? races : npcs).Select(r => r.Name ?? r.EditorId ?? r.FormKey.ToString()).Distinct(StringComparer.Ordinal).ToList();
        var listed = Punctuation.List(named.Take(Listed));
        return named.Count > Listed ? $"{listed} +{(named.Count - Listed).ToString(CultureInfo.InvariantCulture)}" : listed;
    }

    private static string Key(IReadOnlyDictionary<NpcStat, StatRange> ranges) =>
        string.Join(';', ranges.OrderBy(r => r.Key).Select(r => string.Create(CultureInfo.InvariantCulture, $"{r.Key}:{r.Value.Min:R},{r.Value.Max:R},{r.Value.Bias:R},{r.Value.Mult:R},{r.Value.Enabled}")));

    private static string Hash(string key) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key)).AsSpan(0, 3));
}
