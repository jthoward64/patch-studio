// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.Kit;

/// <summary>Keywords a patcher's own catalogue names, as its Traits add them.</summary>
public static class CatalogKeywords
{
    /// <param name="modlist">Says whether keywords the load order lacks are offered.</param>
    /// <param name="loaded">The keyword as the load order defines it; null when it does not.</param>
    /// <param name="catalogued">Its form as the catalogue gives it; null when the catalogue gives only its editor ID.</param>
    /// <param name="editorId">Its editor ID.</param>
    /// <returns>
    /// The loaded keyword; when the load order lacks it and <see cref="IModlistContext.OffersMissing"/>, the catalogued form, or the editor ID
    /// for a runtime distributor to resolve; otherwise null.
    /// </returns>
    public static KeywordRef? Offered(IModlistContext modlist, FormKey? loaded, FormKey? catalogued, string editorId) =>
        loaded is { } form ? new KeywordForm(form)
        : !modlist.OffersMissing ? null
        : catalogued is { } known ? new KeywordForm(known)
        : new RuntimeKeyword(editorId);
}
