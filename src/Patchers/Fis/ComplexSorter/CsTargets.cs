// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;

namespace PatchStudio.Patchers.Fis.ComplexSorter;

/// <summary>The forms Complex Sorter's actions name by editor ID, found in a load order when first asked for.</summary>
internal sealed class CsTargets(IModlistContext modlist)
{
    private readonly ConcurrentDictionary<(string Signature, string EditorId), FormKey?> _found = new();

    /// <summary>
    /// The form an action changes the record to have: a keyword is the one with the editor ID that wins the load order; another record
    /// the first of the signature with the editor ID, as <c>setRecordReference</c> finds it.
    /// </summary>
    /// <returns>Null when the load order has none, which leaves the action undone, as Complex Sorter warns and goes on.</returns>
    public FormKey? Of(CsEdit edit) => _found.GetOrAdd((edit.Signature, edit.EditorId), key => key.Signature == CsEdit.Keyword
        ? modlist.FindKeyword(key.EditorId)
        : modlist.FormsNamed(key.EditorId).FirstOrDefault(f => CsRecordTypes.Names(key.Signature).Any(n => modlist.IsRecordType(f, n) == true)) is { IsNull: false } found ? found : null);
}
