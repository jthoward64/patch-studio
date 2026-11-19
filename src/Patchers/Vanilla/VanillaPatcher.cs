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
public sealed class VanillaPatcher : IPatcher
{
    public PatcherManifest Manifest { get; } = new("vanilla", Strings.PatcherName, new Version(1, 0), HostContract.Version);

    public PatcherOpening Open(IModlistContext modlist, ILogger log)
    {
        var (families, advanced) = modlist.Release.ToCategory() switch
        {
            GameCategory.Skyrim => (SkyrimFamilies.All, SkyrimFamilies.Advanced),
            GameCategory.Fallout4 => (Fallout4Families.All, Fallout4Families.Advanced),
            _ => (null, null),
        };
        if (families is null || advanced is null)
        {
            return Openings.OnlyFor(GameCategory.Skyrim, GameCategory.Fallout4);
        }
        var masters = BaseMasters(modlist);
        var traits = KeywordTraits.Build(modlist, families, masters.Contains);
        IReadOnlyList<ITrait> all = [.. traits, .. CraftedAt(modlist)];
        return PatcherOpening.Opened(new PatcherSession(
            all,
            [modlist.Release.ToCategory() == GameCategory.Skyrim ? new SkyrimSuggestions(traits) : new Fallout4Suggestions(traits)],
            layout: KeywordLayout.Build(all, WarnOn, advanced)));
    }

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
