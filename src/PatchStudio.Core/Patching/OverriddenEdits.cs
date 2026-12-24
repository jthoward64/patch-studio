// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;

namespace PatchStudio.Core.Patching;

/// <summary>A layer's Edits that do nothing in the end, as a later layer decides the same part of the record again.</summary>
public static class OverriddenEdits
{
    public static IReadOnlyList<AppliedEdit> Of(ReplayResult replay, string layer)
    {
        List<AppliedEdit> found = [];
        foreach (var record in replay.ByLayer[layer].Select(e => e.Edit.Target).Distinct())
        {
            var on = replay.AllOn[record].ToList();
            var plugin = replay.EditsOn[record].Count();
            // the parts layers other than this one decide again, from the last Edit back, each with the change deciding it and whether a framework makes that
            Dictionary<ChangePart, (Change Change, bool Framework)> decided = [];
            var start = found.Count;
            for (var i = on.Count - 1; i >= 0; i--)
            {
                var part = ChangeParts.Of(on[i].Edit.Change);
                if (on[i].Origin.Own()?.Layer != layer)
                {
                    if (part is { } given && !BuildsOn(on[i].Edit.Change))
                    {
                        decided[given] = (on[i].Edit.Change, i >= plugin);
                    }
                }
                // a framework finds what a plugin already did done, so its same change leaves the plugin's counting
                else if (part is { } own && decided.TryGetValue(own, out var by) && !(by.Framework && i < plugin && by.Change == on[i].Edit.Change))
                {
                    found.Add(on[i]);
                }
            }
            found.Reverse(start, found.Count - start);
        }
        return found;
    }

    /// <summary>Whether the change builds on the value before it, so leaves the change that gave that value counting.</summary>
    public static bool BuildsOn(Change change) => change is AddToField or MultiplyField or AddNameTag;
}
