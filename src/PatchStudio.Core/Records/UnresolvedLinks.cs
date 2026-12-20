// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Reading;

namespace PatchStudio.Core.Records;

/// <summary>The links of winning records to forms no active plugin gives.</summary>
public static class UnresolvedLinks
{
    private const uint None = 0xFFFFFF;
    private const uint FirstModId = 0x800;

    /// <summary>
    /// The index's unseen forms that are not a record of any type in their own active plugin, each with the winning records that link to it;
    /// leaves out the game's own masters' IDs below 0x800, which the engine defines, and the ID FFFFFF, which stands for none.
    /// </summary>
    /// <param name="data">The modlist's data.</param>
    /// <param name="index">The load order's links.</param>
    public static IReadOnlyList<UnresolvedLink> Of(GameData data, LinkIndex index)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(index);
        var active = data.LoadOrder.Active.Select(p => p.ModKey).ToHashSet();
        var reader = new PluginReader(data);
        var engine = Implicits.Get(data.Source.Release).Listings.ToHashSet();
        var gone = index.Unseen.Where(f => f.ID != None && !(f.ID < FirstModId && engine.Contains(f.ModKey))).GroupBy(f => f.ModKey).AsParallel().AsOrdered().SelectMany(IEnumerable<FormKey> (group) =>
        {
            if (!active.Contains(group.Key))
            {
                return group;
            }
            var forms = group.ToHashSet();
            // a plugin that cannot be read is not loaded, which the load order already tells
            var given = Untrusted.Run(() =>
            {
                using var mod = reader.Open(group.Key);
                return mod.EnumerateMajorRecords().Select(r => r.FormKey).Where(forms.Contains).ToHashSet();
            }).TryGet(out var read, out _) ? read : forms;
            return forms.Where(f => !given.Contains(f)).OrderBy(f => f.ToString(), StringComparer.Ordinal);
        }).ToList();
        return [.. gone.SelectMany(target => index.Of(target).Select(r => new UnresolvedLink(r.Record, r.Kind, target)))
            .OrderBy(l => l.Record.ToString(), StringComparer.Ordinal).ThenBy(l => l.Target.ToString(), StringComparer.Ordinal)];
    }
}
