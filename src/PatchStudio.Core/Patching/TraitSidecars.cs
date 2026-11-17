// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Layout;

namespace PatchStudio.Core.Patching;

public static class TraitSidecars
{
    /// <summary>What a sidecar picks for the records, when it picks the same for all of them; a pick that throws counts as none.</summary>
    public static string? Pick(TraitSidecar sidecar, IEnumerable<IRecordContext> records)
    {
        var picks = records.Select(r => Untrusted.Try(() => sidecar.Pick(r))).Distinct(StringComparer.Ordinal).ToList();
        return picks is [{ } pick] ? pick : null;
    }
}
