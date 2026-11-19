// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Core.Export;

public static class EditPreview
{
    /// <summary>The record as a plugin written from these Edits would override it.</summary>
    /// <param name="target">The record as the load order leaves it.</param>
    /// <param name="edits">Edits targeting the record, in order; ones its type cannot carry are left out.</param>
    /// <param name="modlist">Resolves keywords named by editor ID.</param>
    public static IMajorRecordGetter Of(IRecordContext target, IReadOnlyList<Edit> edits, IModlistContext modlist)
    {
        var mutator = RecordMutators.For(modlist.Release);
        var scratch = ModFactory.Activator(ModKey.FromFileName("Preview.esp"), modlist.Release);
        var patcher = new RecordPatcher(mutator, new KeywordResolver(modlist, id => mutator.DefineKeyword(scratch, id, null)), modlist);
        return patcher.Patch(target, [.. edits.Where(e => RecordPatcher.CanCarry(mutator, e, target))]);
    }
}
