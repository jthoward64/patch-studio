// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;

namespace PatchStudio.Core.Patching;

public static class Collisions
{
    /// <returns>Keywords or biped slots both added and removed, and names, fields or links set to different values.</returns>
    public static IReadOnlyList<Collision> Find(IEnumerable<AppliedEdit> edits)
    {
        var list = edits.ToList();
        var keyword = list.Where(e => e.Edit.Change is AddKeyword or RemoveKeyword)
            .GroupBy(e => (e.Edit.Target, Keyword: e.Edit.Change is AddKeyword a ? a.Keyword : ((RemoveKeyword)e.Edit.Change).Keyword))
            .Where(g => g.Any(e => e.Edit.Change is AddKeyword) && g.Any(e => e.Edit.Change is RemoveKeyword))
            .Select(g => new Collision([.. g], "added and removed"));
        var slots = list.Where(e => e.Edit.Change is AddBipedSlot or RemoveBipedSlot)
            .GroupBy(e => (e.Edit.Target, Slot: e.Edit.Change is AddBipedSlot a ? a.Slot : ((RemoveBipedSlot)e.Edit.Change).Slot))
            .Where(g => g.Any(e => e.Edit.Change is AddBipedSlot) && g.Any(e => e.Edit.Change is RemoveBipedSlot))
            .Select(g => new Collision([.. g], "slot added and removed"));
        var names = list.Where(e => e.Edit.Change is SetName).GroupBy(e => e.Edit.Target)
            .Where(g => g.Select(e => ((SetName)e.Edit.Change).Name).Distinct(StringComparer.Ordinal).Count() > 1)
            .Select(g => new Collision([.. g], "named differently"));
        var fields = list.Where(e => e.Edit.Change is SetField).GroupBy(e => (e.Edit.Target, ((SetField)e.Edit.Change).Field))
            .Where(g => g.Select(e => ((SetField)e.Edit.Change).Value).Distinct().Count() > 1)
            .Select(g => new Collision([.. g], "set to different values"));
        var links = list.Where(e => e.Edit.Change is SetLink).GroupBy(e => (e.Edit.Target, ((SetLink)e.Edit.Change).Link))
            .Where(g => g.Select(e => ((SetLink)e.Edit.Change).Value).Distinct().Count() > 1)
            .Select(g => new Collision([.. g], "linked to different records"));
        var flags = list.Where(e => e.Edit.Change is SetRecordFlag).GroupBy(e => (e.Edit.Target, ((SetRecordFlag)e.Edit.Change).Flag))
            .Where(g => g.Select(e => ((SetRecordFlag)e.Edit.Change).On).Distinct().Count() > 1)
            .Select(g => new Collision([.. g], "flag turned both on and off"));
        var attachSlots = list.Where(e => e.Edit.Change is AddAttachParentSlot or RemoveAttachParentSlot)
            .GroupBy(e => (e.Edit.Target, e.Edit.Change is AddAttachParentSlot add ? add.Slot : ((RemoveAttachParentSlot)e.Edit.Change).Slot))
            .Where(g => g.Any(e => e.Edit.Change is AddAttachParentSlot) && g.Any(e => e.Edit.Change is RemoveAttachParentSlot))
            .Select(g => new Collision([.. g], "attach parent slot added and removed"));
        var properties = list.Where(e => e.Edit.Change is AddObjectModProperty or RemoveObjectModProperty)
            .GroupBy(e => (e.Edit.Target, e.Edit.Change is AddObjectModProperty add ? add.Property : ((RemoveObjectModProperty)e.Edit.Change).Property))
            .Where(g => g.Any(e => e.Edit.Change is AddObjectModProperty) && g.Any(e => e.Edit.Change is RemoveObjectModProperty))
            .Select(g => new Collision([.. g], "object mod property added and removed"));
        var entries = list.Where(e => e.Edit.Change is AddEntry or RemoveEntry)
            .GroupBy(e => e.Edit.Change is AddEntry add ? (e.Edit.Target, add.List, add.Form) : (e.Edit.Target, ((RemoveEntry)e.Edit.Change).List, ((RemoveEntry)e.Edit.Change).Form))
            .Where(g => g.Any(e => e.Edit.Change is AddEntry) && g.Any(e => e.Edit.Change is RemoveEntry))
            .Select(g => new Collision([.. g], "list entry added and removed"));
        return [.. keyword, .. slots, .. names, .. fields, .. links, .. flags, .. attachSlots, .. entries, .. properties];
    }
}
