// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;

namespace PatchStudio.Patchers.Fis.ComplexSorter;

/// <summary>The forms Complex Sorter's actions name by editor ID, found in a load order.</summary>
internal sealed class CsTargets(IModlistContext modlist)
{
    /// <summary>The keyword <c>AddKeyword</c> adds; null when the load order has none.</summary>
    public FormKey? Keyword(string editorId) => modlist.FindKeyword(editorId);

    /// <summary>The record <c>SetFieldRecRef</c> links to: the first of the signature with the editor ID, as <c>setRecordReference</c> finds it; null when the load order has none.</summary>
    public FormKey? Record(string signature, string editorId) =>
        modlist.FormsNamed(editorId).FirstOrDefault(f => CsRecordTypes.Names(signature).Any(n => modlist.IsRecordType(f, n) == true)) is { IsNull: false } found ? found : null;
}
