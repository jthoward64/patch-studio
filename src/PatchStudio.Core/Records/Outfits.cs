// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Import;
using PatchStudio.Core.Patching;

namespace PatchStudio.Core.Records;

public static class Outfits
{
    /// <summary>Every outfit with items, as the load order and then runtime frameworks and the project's Edits leave it, in label order.</summary>
    public static IReadOnlyList<OutfitGroup> Of(ProjectSession session)
    {
        if (session.Records.FindKind("Outfit") is not { } kind)
        {
            return [];
        }
        var reader = RecordReaders.For(session.Records.Data.Source.Release);
        var given = session.Replay.Edits.Select(e => e.Edit).ToLookup(e => e.Target);
        // an item given out to an outfit joins it, the only change outfits take
        IEnumerable<FormKey> Given(IRecordContext outfit) =>
            given[outfit.FormKey].Concat(session.Baseline(outfit).Select(e => e.Edit)).Select(e => e.Change).OfType<DistributeItem>().Select(d => d.Item);
        return
        [
            .. session.Contexts(kind, session.Records.Catalog(kind).Records)
                .Select(o => new OutfitGroup(o.FormKey, o.EditorId ?? o.FormKey.ToString(), reader.Contents(o.Record).Select(e => e.Item).Concat(Given(o)).ToHashSet()))
                .Where(o => o.Items.Count > 0)
                .OrderBy(o => o.Label, StringComparer.OrdinalIgnoreCase),
        ];
    }
}
