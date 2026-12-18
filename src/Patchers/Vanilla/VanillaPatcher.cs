// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Microsoft.Extensions.Logging;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Vanilla;

/// <summary>The base game's own keywords: weight class, slot, material, type, vendor and survival; and the workbench a recipe is crafted at.</summary>
public sealed class VanillaPatcher() : GamePatcher("vanilla", Strings.PatcherName, GameCategory.Skyrim, GameCategory.Fallout4)
{
    protected override PatcherOpening OpenFor(IModlistContext modlist, ILogger log)
    {
        var skyrim = modlist.Release.ToCategory() == GameCategory.Skyrim;
        var (families, advanced, help) = skyrim ? (SkyrimFamilies.All, SkyrimFamilies.Advanced, SkyrimFamilies.Help) : (Fallout4Families.All, Fallout4Families.Advanced, Fallout4Families.Help);
        var masters = BaseMasters(modlist);
        var traits = KeywordTraits.Build(modlist, families, masters.Contains);
        IReadOnlyList<ITrait> all = [.. traits, .. CraftedAt(modlist)];
        return PatcherOpening.Opened(new PatcherSession(
            all,
            skyrim ? [new SkyrimSuggestions(Manifest.Id, traits, modlist.KeywordEditorId), new SkyrimMaterials(Manifest.Id, traits), .. Cold(modlist, traits)] : [new Fallout4Suggestions(Manifest.Id, traits)],
            layout: KeywordLayout.Build(all, WarnOn, advanced, (category, section) => section is not null ? null : category == Strings.CategoryCraftedAt ? Strings.HelpCraftedAt : help.GetValueOrDefault(category)),
            facts: VanillaFacts.All));
    }

    private IEnumerable<IRecipe> Cold(IModlistContext modlist, IReadOnlyList<KeywordTrait> traits) =>
        modlist.MeshShape is { } meshShape && traits.Any(t => t.Info.Name == Warmth.Cold)
            ? [new MeshShapeRecipe(new RecipeInfo("mesh-shape", Strings.MeshShapeName, Strings.MeshShapeDescription), meshShape, Warmth.ColdRules, id => $"{Manifest.Id}:{id}")]
            : [];

    // a recipe moves to any workbench the load order's recipes are crafted at, a mod's included
    private static IEnumerable<ITrait> CraftedAt(IModlistContext modlist) =>
        (modlist.LinkValues("ConstructibleObject", RecordLink.WorkbenchKeyword) ?? new HashSet<FormKey>())
            .Select(bench => (Bench: bench, EditorId: modlist.KeywordEditorId(bench)))
            .Where(b => b.EditorId is not null)
            .OrderBy(b => b.EditorId, StringComparer.Ordinal)
            .Select(b => new LinkTrait(
                new TraitInfo($"CraftedAt_{b.EditorId}", DisplayNames.FromEditorId(b.EditorId!), b.EditorId!, Strings.CategoryCraftedAt, "CraftedAt"),
                RecordLink.WorkbenchKeyword, b.Bench, Recipes));

    private static readonly IReadOnlySet<string> Recipes = new HashSet<string> { "ConstructibleObject" };

    private static readonly HashSet<string> WarnOn = [Strings.CategoryObjectType, Strings.CategoryArmorType, Strings.CategoryWeaponType, Strings.CategoryWeightClass];

    private static HashSet<ModKey> BaseMasters(IModlistContext modlist) =>
    [
        .. modlist.GamePlugins ?? (IEnumerable<ModKey>)Implicits.Get(modlist.Release).Listings,
        ModKey.FromFileName("ccQDRSSE001-SurvivalMode.esl"),
    ];
}
