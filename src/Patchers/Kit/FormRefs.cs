// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics;
using System.Globalization;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.Kit;

/// <summary>Form references in the notations rule files use.</summary>
public static class FormRefs
{
    /// <summary><c>Plugin|ID</c>, as RobCo Patcher and SkyPatcher lists read it.</summary>
    public static string Pipe(FormKey form) => $"{form.ModKey.FileName}|{Hex(form)}";

    /// <summary><c>0xID~Plugin</c>, as KID and SPID read it; never bare hex, which they take as a runtime ID.</summary>
    public static string Tilde(FormKey form) => $"0x{Hex(form)}~{form.ModKey.FileName}";

    /// <summary>The keyword's editor ID when it names that keyword alone in the load order.</summary>
    /// <summary>Whether KID and SPID read the text as the editor ID it is: no field or list separators, no space, and no
    /// <c>0x</c> start, which makes them read a form ID.</summary>
    public static bool IsPlainEditorId(string editorId) =>
        editorId.Length > 0 && !editorId.Any(c => c is '|' or ',' or '~' || char.IsWhiteSpace(c))
        && !editorId.StartsWith("0x", StringComparison.OrdinalIgnoreCase);

    public static string? UniqueEditorId(IModlistContext modlist, FormKey keyword) =>
        modlist.KeywordEditorId(keyword) is { } editorId && modlist.FindKeyword(editorId) == keyword ? editorId : null;

    /// <summary>The keyword's form; null for a keyword named by editor ID that the load order lacks.</summary>
    public static FormKey? Resolve(IModlistContext modlist, KeywordRef keyword) => keyword switch
    {
        KeywordForm form => form.FormKey,
        RuntimeKeyword runtime => modlist.FindKeyword(runtime.EditorId),
        _ => throw new UnreachableException(),
    };

    private static string Hex(FormKey form) => form.ID.ToString("X", CultureInfo.InvariantCulture);
}
