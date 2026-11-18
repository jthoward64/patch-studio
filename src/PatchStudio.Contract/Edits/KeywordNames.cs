// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics;

namespace PatchStudio.Contract.Edits;

/// <summary>Names of keywords as the load order knows them.</summary>
public static class KeywordNames
{
    /// <summary>A keyword's editor ID: a loaded one's own, null when it has none; a runtime one's as written.</summary>
    public static string? KeywordEditorId(this IModlistContext modlist, KeywordRef keyword) => keyword switch
    {
        KeywordForm form => modlist.KeywordEditorId(form.FormKey),
        RuntimeKeyword runtime => runtime.EditorId,
        _ => throw new UnreachableException(),
    };
}
