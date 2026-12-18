// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Games;
using PatchStudio.Core.Import;

namespace PatchStudio.Core.Records.Sets;

/// <summary>The armors the mods of some armors add, read once and grouped into sets.</summary>
internal sealed class ModArmors
{
    private readonly Func<ModKey, string> _mod;

    private ModArmors(
        GameRelease release, Func<ModKey, string> mod, IReadOnlyDictionary<FormKey, IMajorRecordGetter> read, IReadOnlyDictionary<FormKey, FormKey> templates,
        IReadOnlyList<SetPiece> pieces)
    {
        Release = release;
        _mod = mod;
        Read = read;
        Templates = templates;
        Pieces = pieces.ToDictionary(p => p.Key);
        Sets = [.. pieces.GroupBy(p => mod(p.Key.ModKey), StringComparer.OrdinalIgnoreCase).SelectMany(m => SetGrouping.Group([.. m]))];
    }

    public GameRelease Release { get; }

    /// <summary>Every armor of the mods read, copies included.</summary>
    public IReadOnlyDictionary<FormKey, IMajorRecordGetter> Read { get; }

    /// <summary>Each copy, such as an enchanted armor, and the armor it copies.</summary>
    public IReadOnlyDictionary<FormKey, FormKey> Templates { get; }

    /// <summary>The playable named armors that are not copies, creature skins left out.</summary>
    public IReadOnlyDictionary<FormKey, SetPiece> Pieces { get; }

    /// <summary>Each mod's sets, every piece in one, in the order <see cref="SetGrouping"/> gives.</summary>
    public IReadOnlyList<IReadOnlyList<FormKey>> Sets { get; }

    /// <param name="records">The modlist's records.</param>
    /// <param name="modOf">The mod installing a data file, such as a plugin; null where no mod manager gives one, the plugin then being a mod alone.</param>
    /// <param name="armors">Armors whose mods to read.</param>
    public static ModArmors Of(RecordResolver records, Func<string, string?> modOf, IEnumerable<RecordSummary> armors)
    {
        var kind = records.Kind("Armor");
        var reader = RecordReaders.For(records.Data.Source.Release);
        string Mod(ModKey plugin) => modOf(plugin.FileName.String) ?? plugin.FileName.String;
        var mods = armors.Select(a => Mod(a.Origin)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var added = records.Catalog(kind).Records.Where(r => mods.Contains(Mod(r.Origin))).ToList();
        var read = records.Records(kind, added);
        var templates = read.Select(r => (r.Key, Template: reader.Template(r.Value))).Where(t => t.Template is not null).ToDictionary(t => t.Key, t => t.Template!.Value);
        return new ModArmors(records.Data.Source.Release, Mod, read, templates, Chosen(records, reader, added.Where(a => !templates.ContainsKey(a.FormKey)), read));
    }

    /// <returns>The mod adding the armor.</returns>
    public string ModOf(FormKey armor) => _mod(armor.ModKey);

    // the playable named armors, creature skins left out
    private static List<SetPiece> Chosen(RecordResolver records, IRecordReader reader, IEnumerable<RecordSummary> armors, IReadOnlyDictionary<FormKey, IMajorRecordGetter> read)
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
