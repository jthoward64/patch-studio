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
            var on = replay.EditsOn[record].ToList();
            // the parts layers other than this one decide again, from the last Edit back
            HashSet<ChangePart> decided = [];
            var start = found.Count;
            for (var i = on.Count - 1; i >= 0; i--)
            {
                var part = ChangeParts.Of(on[i].Edit.Change);
                if (on[i].Origin.Own()?.Layer != layer)
                {
                    if (part is { } given && !BuildsOn(on[i].Edit.Change))
                    {
                        decided.Add(given);
                    }
                }
                else if (part is { } own && decided.Contains(own))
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
