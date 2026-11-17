// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Sakr;

/// <summary>Skimpy Armor Keyword Resource's vocabulary, grouped and labelled as SAKR Tagger presents it.</summary>
/// <remarks>Keywords are found by editor ID: SAKR REDUX renumbered most of them under the same plugin name.</remarks>
public sealed class SakrPatcher : IPatcher
{
    private static readonly IReadOnlySet<string> Armor = new HashSet<string> { "Armor" };

    public PatcherManifest Manifest { get; } = new("sakr", "Skimpy Armor Keyword Resource", new Version(1, 0), HostContract.Version);

    public IPatcherSession? Open(IModlistContext modlist)
    {
        if (modlist.Release.ToCategory() != GameCategory.Fallout4)
        {
            return null;
        }
        var loaded = SakrCatalog.All
            .Select(k => (Keyword: k, Form: modlist.FindKeyword(k.EditorId)))
            .Where(k => k.Form is not null)
            .ToList();
        var groups = loaded.Where(k => k.Keyword.Radio).ToLookup(k => Group(k.Keyword), k => k.Form!.Value);
        return loaded.Count == 0 ? null : new PatcherSession(
        [
            .. loaded.Select(k => new KeywordTrait(
                new TraitInfo(k.Keyword.EditorId, k.Keyword.Label, k.Keyword.EditorId, $"{k.Keyword.Sex}: {k.Keyword.GroupLabel}", k.Keyword.Radio ? Group(k.Keyword) : null, Group: "SAKR"),
                k.Form!.Value,
                Armor,
                k.Keyword.Radio ? [.. groups[Group(k.Keyword)].Where(f => f != k.Form)] : Array.Empty<FormKey>())),
        ],
        modlist.Coverage is { } coverage
            ? [new CoverageRecipe(
                new RecipeInfo("coverage", "Skimpy Armor Keyword Resource (SAKR) tags from coverage", "Top and pants tags that follow from what the armor's meshes cover, measured from the body's bones"),
                coverage,
                CoverageRules.All,
                id => loaded.Any(k => k.Keyword.EditorId == id) ? $"{Manifest.Id}:{id}" : null)]
            : null);
    }

    private static string Group(SakrKeyword keyword) => $"{keyword.Sex}/{keyword.Group}";
}
