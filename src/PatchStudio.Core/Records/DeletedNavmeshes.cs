// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Health;

namespace PatchStudio.Core.Records;

internal static class DeletedNavmeshes
{
    /// <summary>The navmeshes among the deleted records that no later plugin brings back, except those the game's own plugins delete.</summary>
    /// <param name="records">The modlist's records.</param>
    /// <param name="deleted">The records plugins delete.</param>
    public static IReadOnlyList<DeletedNavmesh> Of(RecordResolver records, IReadOnlyList<DeletedRecord> deleted)
    {
        var kind = records.Kind("NavigationMesh");
        List<DeletedRecord> navmeshes = [.. deleted.Where(d => d.RecordType == kind.Name && !records.Data.LoadOrder.Official.Contains(d.Plugin))];
        if (navmeshes.Count == 0)
        {
            return [];
        }
        var winners = records.Catalog(kind);
        navmeshes.RemoveAll(d => winners.Find(d.Record)?.Plugin != d.Plugin);
        if (navmeshes.Count == 0)
        {
            return [];
        }
        var links = records.LinksAsync().Result;
        return [.. navmeshes.Select(d => new DeletedNavmesh(d.Plugin, d.Record, [.. links.Of(d.Record).Select(l => new RecordSubject(l.Record, l.Kind))]))];
    }
}
