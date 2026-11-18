// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.RobCo;

/// <summary>Form references as <c>GetFormFromIdentifier</c> resolves them (utility.cpp:178-228): <c>Plugin|hex</c> only.</summary>
internal static class RobCoForms
{
    /// <returns>The form; null when the text names no form of a loaded plugin.</returns>
    /// <remarks>Whether a form of another type is at that ID is not checked here, except keywords by <see cref="Keyword"/>.</remarks>
    public static FormKey? Resolve(string reference, IModlistContext modlist) => FormRefs.PipeHex(reference, modlist, whole: true);

    /// <summary>A keyword the load order defines; null for anything else.</summary>
    public static FormKey? Keyword(string reference, IModlistContext modlist) =>
        Resolve(reference, modlist) is { } form && modlist.KeywordEditorId(form) is not null ? form : null;
}
