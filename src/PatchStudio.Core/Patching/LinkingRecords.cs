// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Core.Records;

namespace PatchStudio.Core.Patching;

/// <summary>The winning records that link to a form, from the session's link index.</summary>
/// <param name="Records">Those that are not placed references.</param>
/// <param name="Placing">The placed references whose base object it is.</param>
/// <param name="Placed">Every placed reference linking to it, as its base object or otherwise.</param>
/// <param name="Unread">What the index could not read, so may link to it unseen.</param>
public sealed record LinkingRecords(
    IReadOnlyList<LinkingRecord> Records, IReadOnlyList<IndexedReference> Placing, IReadOnlyList<IndexedReference> Placed, IReadOnlyList<UnreadLinks> Unread)
{
    /// <summary>How many records the scope takes in.</summary>
    /// <param name="everything">Every placed reference linking to the form, rather than those placing it.</param>
    public int Count(bool everything) => Records.Count + (everything ? Placed : Placing).Count;

    /// <summary>The records linking to a form, reading the link and reference indexes the first time.</summary>
    public static async Task<LinkingRecords> FindAsync(ProjectSession session, FormKey form)
    {
        var links = await session.Records.LinksAsync().ConfigureAwait(false);
        var references = await session.Records.ReferencesAsync().ConfigureAwait(false);
        var linking = links.Of(form);
        var placed = linking.Where(l => session.Records.PlacedKinds.Any(k => k.Name == l.Kind)).ToHashSet();
        return new LinkingRecords(
            [.. linking.Except(placed)], references.Of(form), [.. placed.Select(l => references.Find(l.Record)).OfType<IndexedReference>()], links.Unread);
    }

    /// <summary>The records the scope takes in, read for editing; any no longer in the load order are left out.</summary>
    /// <param name="session">The session.</param>
    /// <param name="everything">Every placed reference linking to the form, rather than those placing it.</param>
    public IReadOnlyList<IRecordContext> Contexts(ProjectSession session, bool everything) =>
    [
        .. Records.GroupBy(r => r.Kind).SelectMany(g => session.Records.FindKind(g.Key) is { } kind
            ? session.Contexts(kind, g.Select(r => session.Catalog(kind).Find(r.Record)).OfType<RecordSummary>())
            : []),
        .. (everything ? Placed : Placing).GroupBy(r => r.Kind).SelectMany(g => session.Contexts(session.Records.PlacedKind(g.Key), g.Select(r => r.Summary))),
    ];
}
