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
        foreach (var edits in replay.ByLayer[layer].GroupBy(e => e.Edit.Target))
        {
            List<AppliedEdit> on = [.. replay.EditsOn[edits.Key]];
            foreach (var edit in edits)
            {
                var at = on.IndexOf(edit);
                if (at >= 0 && ChangeParts.Of(edit.Edit.Change) is { } part && on.Skip(at + 1).Any(later => later.Origin.Own()?.Layer != layer && Decides(later.Edit.Change, part)))
                {
                    found.Add(edit);
                }
            }
        }
        return found;
    }

    /// <summary>Whether the change builds on the value before it, so leaves the change that gave that value counting.</summary>
    public static bool BuildsOn(Change change) => change is AddToField or MultiplyField or AddNameTag;

    private static bool Decides(Change change, ChangePart part) => !BuildsOn(change) && ChangeParts.Of(change) == part;
}
