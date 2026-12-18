// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Games;
using PatchStudio.Core.Import;

namespace PatchStudio.Core.Records.Sets;

/// <param name="Armor">The armor asked about.</param>
/// <param name="Pieces">The armors of its set, copies of them such as enchanted ones included, it among them.</param>
/// <param name="Missing">Of the head, torso, arms and legs, those no piece of the set takes a slot of.</param>
public sealed record ArmorSet(FormKey Armor, IReadOnlySet<FormKey> Pieces, IReadOnlyList<SlotGroupKind> Missing);

/// <summary>The sets of armors made to be worn together, worked out afresh from one mod's armors at a time.</summary>
public static class ArmorSets
{
    private static readonly SlotGroupKind[] Body = [SlotGroupKind.Head, SlotGroupKind.Torso, SlotGroupKind.Arms, SlotGroupKind.Legs];

    /// <summary>Each armor's set among the armors its mod adds.</summary>
    /// <param name="records">The modlist's records.</param>
    /// <param name="modOf">The mod installing a data file, such as a plugin; null where no mod manager gives one, the plugin then being a mod alone.</param>
    /// <param name="armors">The armors asked about.</param>
    public static IReadOnlyList<ArmorSet> Of(RecordResolver records, Func<string, string?> modOf, IReadOnlyList<RecordSummary> armors)
    {
        var kind = records.Kind("Armor");
        var reader = RecordReaders.For(records.Data.Source.Release);
        string Mod(ModKey plugin) => modOf(plugin.FileName.String) ?? plugin.FileName.String;
        var mods = armors.Select(a => Mod(a.Origin)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var added = records.Catalog(kind).Records.Where(r => mods.Contains(Mod(r.Origin))).ToList();
        var read = records.Records(kind, added);
        var templates = read.Select(r => (r.Key, Template: reader.Template(r.Value))).Where(t => t.Template is not null).ToDictionary(t => t.Key, t => t.Template!.Value);
        var pieces = Pieces(records, reader, added.Where(a => !templates.ContainsKey(a.FormKey)), read);

        Dictionary<FormKey, IReadOnlyList<FormKey>> setOf = [];
        foreach (var set in pieces.GroupBy(p => Mod(p.Key.ModKey), StringComparer.OrdinalIgnoreCase).SelectMany(m => SetGrouping.Group([.. m])))
        {
            foreach (var piece in set)
            {
                setOf[piece] = set;
            }
        }
        var copies = templates.ToLookup(t => t.Value, t => t.Key);
        var slots = pieces.ToDictionary(p => p.Key, p => BipedSlotMask.Of(read[p.Key]) ?? new HashSet<int>());
        var groups = BipedSlotGroups.For(records.Data.Source.Release).Where(g => Body.Contains(g.Kind)).ToList();

        return
        [
            .. armors.Select(a =>
            {
                var own = templates.GetValueOrDefault(a.FormKey, a.FormKey);
                var set = setOf.TryGetValue(own, out var found) ? found : [own];
                var taken = set.SelectMany(p => slots.GetValueOrDefault(p) ?? new HashSet<int>()).ToHashSet();
                return new ArmorSet(
                    a.FormKey,
                    set.Concat(set.SelectMany(p => copies[p])).Append(a.FormKey).ToHashSet(),
                    [.. groups.Where(g => !g.Slots.Overlaps(taken)).Select(g => g.Kind)]);
            }),
        ];
    }

    // the playable named armors, creature skins left out
    private static List<SetPiece> Pieces(RecordResolver records, IRecordReader reader, IEnumerable<RecordSummary> armors, IReadOnlyDictionary<FormKey, IMajorRecordGetter> read)
    {
        var chosen = armors.Where(a => !string.IsNullOrWhiteSpace(a.Name) && read.ContainsKey(a.FormKey) && KnownGames.Of(read[a.FormKey]).Playable(read[a.FormKey]) != false).ToList();
        var addonKind = records.Kind("ArmorAddon");
        var catalog = records.Catalog(addonKind);
        var addons = records.Records(addonKind, chosen.SelectMany(a => reader.Addons(read[a.FormKey])).Distinct().Select(catalog.Find).OfType<RecordSummary>());
        var keywords = records.Catalog(records.Kind("Keyword"));
        List<SetPiece> pieces = [];
        foreach (var armor in chosen)
        {
            var record = read[armor.FormKey];
            HashSet<string> meshes =
            [
                .. reader.Addons(record).Select(addons.GetValueOrDefault).OfType<IMajorRecordGetter>().SelectMany(reader.WorldModels).Select(Normal),
            ];
            if (meshes.Count > 0 && meshes.All(m => m.StartsWith("ACTORS\\", StringComparison.Ordinal)))
            {
                continue;
            }
            HashSet<string> materials =
            [
                .. (RecordKeywords.Of(record) ?? new HashSet<FormKey>()).Select(k => keywords.Find(k)?.EditorId).OfType<string>().Where(k => SetWords.Material(k) is not null),
            ];
            pieces.Add(new SetPiece(armor.FormKey, armor.Name!.Trim(), armor.EditorId ?? "", KnownGames.Of(record).BipedSlotFlags(record) ?? 0, meshes, materials));
        }
        return pieces;
    }

    private static string Normal(string path)
    {
        var normal = path.Replace('/', '\\').ToUpperInvariant();
        return normal.StartsWith("MESHES\\", StringComparison.Ordinal) ? normal["MESHES\\".Length..] : normal;
    }
}
