// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Core.Patching;

/// <summary>How a layer's content differs between two replays, by record.</summary>
/// <param name="Gained">Records only the later replay's layer edits.</param>
/// <param name="Lost">Records only the earlier replay's layer edits.</param>
/// <param name="Changed">Records both edit, given other Edits.</param>
public sealed record LayerChange(IReadOnlySet<FormKey> Gained, IReadOnlySet<FormKey> Lost, IReadOnlySet<FormKey> Changed)
{
    public bool None => Gained.Count == 0 && Lost.Count == 0 && Changed.Count == 0;

    public static LayerChange Of(ReplayResult before, ReplayResult after, string layer)
    {
        var was = before.ByLayer[layer].ToLookup(e => e.Edit.Target, e => e.Edit);
        var now = after.ByLayer[layer].ToLookup(e => e.Edit.Target, e => e.Edit);
        HashSet<FormKey> gained = [.. now.Select(g => g.Key).Where(r => !was.Contains(r))];
        HashSet<FormKey> lost = [.. was.Select(g => g.Key).Where(r => !now.Contains(r))];
        HashSet<FormKey> changed = [.. now.Select(g => g.Key).Where(r => was.Contains(r) && !Same(was[r], now[r]))];
        return new LayerChange(gained, lost, changed);
    }

    // the same Edits as many times each, in any order
    private static bool Same(IEnumerable<Edit> a, IEnumerable<Edit> b)
    {
        var counts = a.CountBy(e => e).ToDictionary();
        foreach (var edit in b)
        {
            if (!counts.TryGetValue(edit, out var n) || n == 0)
            {
                return false;
            }
            counts[edit] = n - 1;
        }
        return counts.Values.All(n => n == 0);
    }
}
