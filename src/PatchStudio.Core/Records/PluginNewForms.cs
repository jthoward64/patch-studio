// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Reading;

namespace PatchStudio.Core.Records;

/// <summary>The records each active plugin makes anew.</summary>
public static class PluginNewForms
{
    /// <summary>Each active plugin's new records, in load order; one that cannot be read is left out.</summary>
    /// <param name="data">The modlist's data.</param>
    public static IReadOnlyList<NewForms> Of(GameData data)
    {
        ArgumentNullException.ThrowIfNull(data);
        var reader = new PluginReader(data);
        return [.. data.LoadOrder.Active.AsParallel().AsOrdered().Select(p => Untrusted.Run(() =>
        {
            using var mod = reader.Open(p.ModKey);
            var ids = mod.EnumerateMajorRecords().Select(r => r.FormKey).Where(f => f.ModKey == p.ModKey).Select(f => f.ID).ToList();
            return new NewForms(p.ModKey, ids.Count, ids.Count == 0 ? null : ids.Min(), ids.Count == 0 ? null : ids.Max());
        }).TryGet(out var forms, out _) ? forms : null).OfType<NewForms>()];
    }
}
