// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Patching;
using PatchStudio.ViewModels.Traits;
using PatchStudio.ViewModels.Traits.Entries;

namespace PatchStudio.ViewModels.Projects;

internal static class EntriesSelections
{
    /// <returns>The NPCs among the records as the session leaves them, with what can be added; <see cref="EntriesSelection.None"/> when none is one.</returns>
    public static EntriesSelection Of(ProjectSession session, IReadOnlyList<IRecordContext> records)
    {
        List<(IRecordContext, NpcEntries)> npcs = [.. records.Select(r => (Record: r, Entries: session.Entries(r))).Where(n => n.Entries is not null).Select(n => (n.Record, n.Entries!))];
        if (npcs.Count == 0)
        {
            return EntriesSelection.None;
        }
        IEnumerable<FormKey> forms = [.. npcs.SelectMany(n => n.Item2.Entries.Select(e => e.Form)), .. npcs.SelectMany(n => n.Item2.Outfits.Select(o => o.Form)).OfType<FormKey>()];
        return new EntriesSelection(
            npcs, FormNames.Of(session, forms.Distinct()), session.Patchers.TraitName,
            Enum.GetValues<NpcEntryKind>().ToDictionary(k => k, k => EntryChoices.Of(session, k)),
            LinkChoices.Of(LinkTargets.Of(session, RecordLink.DefaultOutfit, records)));
    }
}
