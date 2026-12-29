// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml.Linq;
using Mutagen.Bethesda;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Projects;

namespace PatchStudio.BodySlide;

/// <summary>What a modlist has for BodySlide: its outfits, their groups, and presets.</summary>
public sealed class BodySlideData
{
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<GameData, BodySlideData> Known = [];

    private readonly ILookup<string, Outfit> _named;
    private readonly Dictionary<OutfitId, Outfit> _byId;
    private readonly IReadOnlyDictionary<string, IReadOnlySet<string>> _groups;
    private readonly ILookup<BodyType?, Outfit> _made;

    private BodySlideData(string folder, IReadOnlyList<Outfit> outfits, IReadOnlyDictionary<string, IReadOnlySet<string>> groups, IReadOnlyList<Preset> presets)
    {
        (Folder, Outfits, _groups, Presets) = (folder, outfits, groups, presets);
        _named = outfits.ToLookup(o => o.Id.Name, StringComparer.Ordinal);
        _byId = outfits.ToDictionary(o => o.Id);
        _made = outfits.ToLookup(o => o.Body);
    }

    /// <summary>The folder BodySlide keeps its projects in, relative to the data folder.</summary>
    public string Folder { get; }

    /// <summary>Every outfit, by file and name.</summary>
    public IReadOnlyList<Outfit> Outfits { get; }

    /// <summary>The names of the groups.</summary>
    public IEnumerable<string> Groups => _groups.Keys;

    /// <summary>The bodies it has outfits for.</summary>
    public IEnumerable<BodyType> Bodies => _made.Select(b => b.Key).OfType<BodyType>().Order();

    /// <summary>Every preset, by name and file.</summary>
    public IReadOnlyList<Preset> Presets { get; }

    /// <summary>The files that could not be read, relative to the data folder.</summary>
    public IReadOnlyList<string> Unreadable { get; private init; } = [];

    /// <summary>The outfits left out, as their output would be written nowhere or outside the data folder.</summary>
    public IReadOnlyList<OutfitId> Unusable { get; private init; } = [];

    /// <returns>The outfit; null when the modlist does not have it.</returns>
    public Outfit? Find(OutfitId id) => _byId.GetValueOrDefault(id);

    /// <returns>The preset; null when the modlist does not have it.</returns>
    public Preset? Find(PresetId? id) => Presets.FirstOrDefault(p => p.Id == id);

    /// <returns>Whether there is such a group.</returns>
    public bool Has(string group) => _groups.ContainsKey(group);

    /// <returns>The outfits of a group; none for one that is not there.</returns>
    public IEnumerable<Outfit> In(string group) => _groups.TryGetValue(group, out var members) ? members.SelectMany(m => _named[m]) : [];

    /// <returns>The outfits made for a body, whichever groups they are in.</returns>
    public IEnumerable<Outfit> In(BodyType body) => _made[body];

    /// <returns>The outfits of the groups and body types chosen, each once.</returns>
    public IEnumerable<Outfit> In(OutfitChoices choices)
    {
        ArgumentNullException.ThrowIfNull(choices);
        return choices.Groups.SelectMany(In).Concat(choices.Bodies.SelectMany(In)).DistinctBy(o => o.Id);
    }

    /// <returns>The folder BodySlide keeps its projects in for a game, relative to the data folder.</returns>
    public static string FolderOf(GameRelease release) => release.ToCategory() == GameCategory.Skyrim ? "CalienteTools/BodySlide" : "Tools/BodySlide";

    /// <summary>Reads the sliders of an outfit's own project, which are too many to keep for each.</summary>
    /// <param name="data">The modlist's data.</param>
    /// <param name="outfit">The outfit.</param>
    /// <returns>Those the user can move, as the outfit orders them.</returns>
    internal static IReadOnlyList<Slider> SlidersOf(GameData data, OutfitId outfit)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(outfit);
        return data.TryGet($"{FolderOf(data.Source.Release)}/SliderSets/{outfit.File}", out var file) && SliderXml.Read(() => data.OpenRead(file), "SliderSetInfo") is { } root
            ? OutfitReader.Sliders(root, outfit.Name) : [];
    }

    /// <summary>Reads it once for the data, as <see cref="Read"/>.</summary>
    public static BodySlideData Of(GameData data) => Known.GetValue(data, static d => Read(d));

    /// <summary>Reads it from the files that win in the modlist, loose ones only, as BodySlide reads no archives.</summary>
    public static BodySlideData Read(GameData data)
    {
        ArgumentNullException.ThrowIfNull(data);
        var folder = FolderOf(data.Source.Release);
        var sets = Files(data, $"{folder}/SliderSets", "SliderSetInfo", ".osp", ".xml");
        var groups = Files(data, $"{folder}/SliderGroups", "SliderGroups", ".xml");
        var presets = Files(data, $"{folder}/SliderPresets", "SliderPresets", ".xml");
        var members = Members(groups);
        var listed = members.SelectMany(g => g.Value.Select(m => (Member: m, Group: g.Key))).ToLookup(m => m.Member, m => m.Group, StringComparer.Ordinal);
        var reader = new OutfitReader(f => data.LoosePath(f) is not null, folder, data.Source.Release.ToCategory(), n => listed[n]);
        var outfits = sets.AsParallel().AsOrdered().Where(f => f.Root is not null).SelectMany(f => reader.Read(f.Name, f.Root!)).ToList();
        var links = new ProjectLinks([.. outfits.Select(o => o.Project)], f => data.LoosePath(f) is not null, folder);
        outfits.RemoveAll(o => links.IsPartOfBase(o.Project));
        return new(
            folder,
            [.. outfits.Where(o => o.Outfit is not null).Select(o => links.Linked(o.Outfit!, o.Project))],
            members,
            [.. presets.Where(f => f.Root is not null).SelectMany(f => PresetReader.Read(f.Name, f.Root!)).OrderBy(p => p.Id.Name, StringComparer.OrdinalIgnoreCase)])
        {
            Unreadable = [.. sets.Concat(groups).Concat(presets).Where(f => f.Root is null).Select(f => f.Path)],
            Unusable = [.. outfits.Where(o => o.Outfit is null).Select(o => o.Project.Id)],
        };
    }

    private static SortedDictionary<string, IReadOnlySet<string>> Members(IEnumerable<SliderFile> files)
    {
        var groups = new SortedDictionary<string, IReadOnlySet<string>>(StringComparer.Ordinal);
        foreach (var group in files.SelectMany(f => f.Root?.Elements("Group").Where(g => g.Attribute("name") is not null)
            // the last of a name in a file counts, those of several files add up
            .GroupBy(g => (string)g.Attribute("name")!, StringComparer.Ordinal).Select(g => g.Last()) ?? []))
        {
            var name = (string)group.Attribute("name")!;
            var members = group.Elements("Member").Select(m => (string?)m.Attribute("name")).OfType<string>();
            groups[name] = new HashSet<string>(groups.TryGetValue(name, out var before) ? before.Concat(members) : members, StringComparer.Ordinal);
        }
        return groups;
    }

    private static List<SliderFile> Files(GameData data, string folder, string root, params string[] extensions) =>
        [.. data.FilesUnder(folder)
            .Where(f => extensions.Contains(Path.GetExtension(f), StringComparer.OrdinalIgnoreCase) && data.LoosePath(f) is not null)
            .Order(StringComparer.OrdinalIgnoreCase)
            .AsParallel().AsOrdered()
            .Select(f => new SliderFile(f, f[(folder.Length + 1)..], data.TryGet(f, out var file) ? SliderXml.Read(() => data.OpenRead(file), root) : null))];

    private sealed record SliderFile(string Path, string Name, XElement? Root);
}
