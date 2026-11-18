// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.SkyPatcher;

/// <summary>Form references as <c>GetFormFromIdentifier</c> resolves them (utility.cpp:158-196).</summary>
internal static class SkyPatcherForms
{
    /// <summary>A <c>Plugin|hex</c> form of a loaded plugin; null otherwise, and for an editor ID.</summary>
    public static FormKey? Resolve(string reference, IModlistContext modlist) => FormRefs.PipeHex(reference, modlist, whole: false);

    /// <summary>A keyword the load order defines, by <c>Plugin|hex</c> or editor ID; null otherwise.</summary>
    public static FormKey? Keyword(string reference, IModlistContext modlist) =>
        reference.Contains('|', StringComparison.Ordinal)
            ? Resolve(reference, modlist) is { } form && modlist.KeywordEditorId(form) is not null ? form : null
            : modlist.FindKeyword(reference);
}
