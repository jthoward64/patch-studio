// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Import;
using PatchStudio.Core.Patching;

namespace PatchStudio.Core.Records;

/// <param name="Outfit">The outfit.</param>
/// <param name="Label">Its editor ID, or its form key when it has none.</param>
/// <param name="Items">What it lists directly; leveled lists among them are not opened.</param>
public sealed record OutfitGroup(FormKey Outfit, string Label, IReadOnlySet<FormKey> Items);

public static class Outfits
{
    /// <summary>Every outfit with items, as the load order leaves it, in label order.</summary>
    public static IReadOnlyList<OutfitGroup> Of(ProjectSession session)
    {
        if (session.Records.Kinds.FirstOrDefault(k => k.Name == "Outfit") is not { } kind)
        {
            return [];
        }
        var reader = RecordReaders.For(session.Records.Data.Source.Release);
        return
        [
            .. session.Contexts(kind, session.Records.Catalog(kind).Records)
                .Select(o => new OutfitGroup(o.FormKey, o.EditorId ?? o.FormKey.ToString(), reader.Contents(o.Record).Select(e => e.Item).ToHashSet()))
                .Where(o => o.Items.Count > 0)
                .OrderBy(o => o.Label, StringComparer.OrdinalIgnoreCase),
        ];
    }
}
