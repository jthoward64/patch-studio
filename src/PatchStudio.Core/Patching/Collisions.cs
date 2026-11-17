// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;

namespace PatchStudio.Core.Patching;

public static class Collisions
{
    /// <returns>Keywords both added and removed, and names or fields set to different values.</returns>
    public static IReadOnlyList<Collision> Find(IEnumerable<AppliedEdit> edits)
    {
        var list = edits.ToList();
        var keyword = list.Where(e => e.Edit is AddKeyword or RemoveKeyword)
            .GroupBy(e => (e.Edit.Target, Keyword: e.Edit is AddKeyword a ? a.Keyword : ((RemoveKeyword)e.Edit).Keyword))
            .Where(g => g.Any(e => e.Edit is AddKeyword) && g.Any(e => e.Edit is RemoveKeyword))
            .Select(g => new Collision([.. g], "added and removed"));
        var names = list.Where(e => e.Edit is SetName).GroupBy(e => e.Edit.Target)
            .Where(g => g.Select(e => ((SetName)e.Edit).Name).Distinct(StringComparer.Ordinal).Count() > 1)
            .Select(g => new Collision([.. g], "named differently"));
        var fields = list.Where(e => e.Edit is SetField).GroupBy(e => (e.Edit.Target, ((SetField)e.Edit).Field))
            .Where(g => g.Select(e => ((SetField)e.Edit).Value).Distinct().Count() > 1)
            .Select(g => new Collision([.. g], "set to different values"));
        return [.. keyword, .. names, .. fields];
    }
}
