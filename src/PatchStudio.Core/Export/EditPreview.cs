// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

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
    public static IMajorRecordGetter Of(IRecordContext target, IReadOnlyList<Edit> edits, IModlistContext modlist) => Of(target, edits, modlist, new PreviewKeywords(modlist));

    /// <param name="target">The record as the load order leaves it.</param>
    /// <param name="edits">Edits targeting the record, in order; ones its type cannot carry are left out.</param>
    /// <param name="modlist">Resolves keywords named by editor ID.</param>
    /// <param name="keywords">Defines the keywords the load order lacks, the same form for the same editor ID across previews sharing it.</param>
    /// <param name="stored">The record a layer carrying a field onto one stores; fields carried are left out when null.</param>
    public static IMajorRecordGetter Of(
        IRecordContext target, IReadOnlyList<Edit> edits, IModlistContext modlist, PreviewKeywords keywords, Func<FormKey, CarryField, IMajorRecordGetter?>? stored = null)
    {
        var patcher = new RecordPatcher(keywords.Mutator, keywords.Resolver, modlist, stored);
        return patcher.Patch(target, [.. edits.Where(e => RecordPatcher.CanCarry(keywords.Mutator, e, target))]);
    }
}
