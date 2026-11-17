// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Core.Export;

/// <summary>Turns keyword references into forms, defining each keyword the load order lacks once.</summary>
/// <param name="modlist">Where existing keywords are looked up.</param>
/// <param name="define">Defines a keyword in the output and returns its form.</param>
internal sealed class KeywordResolver(IModlistContext modlist, Func<string, FormKey> define)
{
    private readonly Dictionary<string, FormKey> _defined = [with(StringComparer.OrdinalIgnoreCase)];

    public FormKey Resolve(KeywordRef keyword) => keyword switch
    {
        KeywordForm form => form.FormKey,
        RuntimeKeyword runtime => modlist.FindKeyword(runtime.EditorId) ?? Define(runtime.EditorId),
        _ => throw new UnreachableException(),
    };

    private FormKey Define(string editorId)
    {
        if (!_defined.TryGetValue(editorId, out var keyword))
        {
            keyword = define(editorId);
            _defined[editorId] = keyword;
        }
        return keyword;
    }
}
