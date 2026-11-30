// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Presets;
using Shouldly;
using Fallout4 = Mutagen.Bethesda.Fallout4;
using Skyrim = Mutagen.Bethesda.Skyrim;

namespace PatchStudio.Patchers.Tests.Presets;

/// <summary>The presets that ship name only groups and states they have, and only Traits the patchers offer.</summary>
public sealed class ShippedPresetsTests
{
    private static readonly PresetCatalog Catalog = PresetCatalog.Shipped;

    [Fact]
    public void EveryPresetSetsGroupsTheCatalogueHasToStatesTheyHaveOrNone()
    {
        Catalog.Presets.ShouldNotBeEmpty();
        List<string> wrong = [];
        foreach (var preset in Catalog.Presets)
        {
            foreach (var (group, state) in preset.Settings)
            {
                if (Catalog.Group(group) is not { } found || (state != PresetGroup.None && found.States.All(s => s.Id != state)))
                {
                    wrong.Add($"{preset.Id}: {group}={state}");
                }
            }
        }
        wrong.ShouldBeEmpty();
    }

    [Fact]
    public void EveryOutfitAndSakrTraitNamedIsOneThosePatchersOffer()
    {
        var outfit = BuiltPatchers.Open("outfit", new TestModlist(GameRelease.SkyrimSE) { OffersMissing = true }).Traits.Select(t => $"outfit:{t.Info.Name}");
        var sakr = BuiltPatchers.Open("sakr", new TestModlist(GameRelease.Fallout4) { OffersMissing = true }).Traits.Select(t => $"sakr:{t.Info.Name}");
        var offered = outfit.Concat(sakr).ToHashSet(StringComparer.Ordinal);

        Named("outfit:", "sakr:").Where(t => !offered.Contains(t)).ShouldBeEmpty();
    }

    [Fact]
    public void EveryVanillaTraitNamedIsOneTheVanillaPatcherOffersInOneGameOrTheOther()
    {
        var named = Named("vanilla:").Select(t => t["vanilla:".Length..]).ToList();
        var skyrim = new Skyrim.SkyrimMod(ModKey.FromFileName("Skyrim.esm"), Skyrim.SkyrimRelease.SkyrimSE);
        var fallout = new Fallout4.Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4.Fallout4Release.Fallout4);
        foreach (var id in named)
        {
            skyrim.Keywords.AddNew(id);
            fallout.Keywords.AddNew(id);
        }

        var offered = BuiltPatchers.Open("vanilla", new TestModlist(GameRelease.SkyrimSE, skyrim)).Traits
            .Concat(BuiltPatchers.Open("vanilla", new TestModlist(GameRelease.Fallout4, fallout)).Traits)
            .Select(t => t.Info.Name).ToHashSet(StringComparer.Ordinal);
        named.Where(t => !offered.Contains(t)).ShouldBeEmpty();
    }

    private static IEnumerable<string> Named(params string[] prefixes) =>
        Catalog.Groups.SelectMany(g => g.Traits).Where(t => prefixes.Any(p => t.StartsWith(p, StringComparison.Ordinal))).Distinct();
}
