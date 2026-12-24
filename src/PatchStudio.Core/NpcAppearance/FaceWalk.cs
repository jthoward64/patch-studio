// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Games;
using PatchStudio.Core.Modlists.Reading;
using PatchStudio.Core.Records;

namespace PatchStudio.Core.NpcAppearance;

/// <summary>The appearance records one face mod gives, reached from its faces' linked fields.</summary>
/// <param name="Versions">Each record the faces take a version of.</param>
/// <param name="Links">The records each of <paramref name="Versions"/> links to that the walk went on to.</param>
/// <param name="Missing">The records linked to that no plugin of the modlist has.</param>
/// <param name="Read">The plugins it read.</param>
internal sealed record FaceWalk(
    IReadOnlyDictionary<FormKey, IMajorRecord> Versions, IReadOnlyDictionary<FormKey, IReadOnlyList<FormKey>> Links, IReadOnlySet<FormKey> Missing, IReadOnlySet<ModKey> Read)
{
    /// <param name="reader">Opens the plugins.</param>
    /// <param name="chains">Each appearance record's type and the plugins that have it, in load order.</param>
    /// <param name="appearance">The game's appearance table.</param>
    /// <param name="giving">The plugin whose version of a record the faces take, of those having it; null to leave the record as it is.</param>
    /// <param name="from">The records the faces link to.</param>
    public static FaceWalk Of(
        PluginReader reader, IReadOnlyDictionary<FormKey, (RecordKind Kind, IReadOnlyList<ModKey> Plugins)> chains, INpcAppearance appearance, Func<IReadOnlyList<ModKey>, ModKey> giving,
        IEnumerable<FormKey> from)
    {
        var versions = new Dictionary<FormKey, IMajorRecord>();
        var links = new Dictionary<FormKey, IReadOnlyList<FormKey>>();
        var missing = new HashSet<FormKey>();
        var read = new HashSet<ModKey>();
        var raceLists = new HashSet<FormKey>();
        var seen = new HashSet<FormKey>();
        var frontier = from.Where(seen.Add).ToList();
        while (frontier.Count > 0)
        {
            var wanted = new List<(ModKey Plugin, RecordKind Kind, FormKey Record)>();
            foreach (var key in frontier)
            {
                if (!chains.TryGetValue(key, out var chain))
                {
                    missing.Add(key);
                }
                else if (giving(chain.Plugins) is { IsNull: false } plugin)
                {
                    wanted.Add((plugin, chain.Kind, key));
                }
            }
            read.UnionWith(wanted.Select(w => w.Plugin));
            var next = new List<FormKey>();
            foreach (var ((_, key), version) in PluginVersions.Copies(reader, wanted).OrderBy(v => v.Key.Record))
            {
                versions[key] = version;
                List<FormKey> onward = raceLists.Contains(key) ? [] : [.. appearance.Links(version).Where(l => !l.IsNull)];
                if (appearance.RaceList(version) is { } list)
                {
                    raceLists.Add(list);
                    onward.Add(list);
                }
                links[key] = onward;
                next.AddRange(onward.Where(seen.Add));
            }
            frontier = next;
        }
        return new FaceWalk(versions, links, missing, read);
    }

    /// <summary>The records reached from these, themselves among them.</summary>
    public IEnumerable<FormKey> Through(IEnumerable<FormKey> from)
    {
        var seen = new HashSet<FormKey>();
        var stack = new Stack<FormKey>(from);
        while (stack.TryPop(out var key))
        {
            if (seen.Add(key))
            {
                foreach (var link in Links.GetValueOrDefault(key) ?? [])
                {
                    stack.Push(link);
                }
            }
        }
        return seen;
    }
}
