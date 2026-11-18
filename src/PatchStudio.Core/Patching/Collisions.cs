// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;

namespace PatchStudio.Core.Patching;

public static class Collisions
{
    private static readonly Dictionary<string, string> Wording = new(StringComparer.Ordinal)
    {
        ["keyword"] = "added and removed",
        ["slot"] = "slot added and removed",
        ["name"] = "named differently",
        ["field"] = "set to different values",
        ["link"] = "linked to different records",
        ["flag"] = "flag turned both on and off",
        ["attach"] = "attach parent slot added and removed",
        ["entry"] = "list entry added and removed",
        ["property"] = "object mod property added and removed",
    };

    /// <returns>Changes to one part of a record that disagree: added and removed, or set to different values.</returns>
    public static IReadOnlyList<Collision> Find(IEnumerable<AppliedEdit> edits) =>
    [
        .. edits
            .Where(e => !Combines(e.Edit.Change))
            .Select(e => (Applied: e, Part: ChangeParts.Of(e.Edit.Change)))
            .Where(p => p.Part is not null)
            .GroupBy(p => (p.Applied.Edit.Target, Part: p.Part!.Value))
            .Where(g => g.Select(p => Outcome(p.Applied.Edit.Change)).Distinct().Count() > 1)
            .Select(g => new Collision([.. g.Select(p => p.Applied)], Wording[g.Key.Part.Kind])),
    ];

    // these build on what the part holds rather than decide it
    private static bool Combines(Change change) => change is AddToField or MultiplyField or AddNameTag;

    // where an entry lands in its list is not a disagreement about whether it is there
    private static Change Outcome(Change change) => change is AddEntry add ? add with { Rank = 0 } : change;
}
