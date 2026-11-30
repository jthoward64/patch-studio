// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Facts;
using PatchStudio.Core.Presets;
using Shouldly;
using Fallout4 = Mutagen.Bethesda.Fallout4;
using Skyrim = Mutagen.Bethesda.Skyrim;

namespace PatchStudio.Patchers.Tests.Presets;

/// <summary>The facts about outfits, the presets saying them, and the patchers' keywords saying them name only what there is.</summary>
public sealed class OutfitFactsTests
{
    [Fact]
    public void EveryQuestionTurnsOnFactsAndStatesThereAreAndDefaultsToOneOfItsOwn()
    {
        List<string> wrong = [];
        foreach (var fact in OutfitFacts.All)
        {
            wrong.AddRange((fact.AskedWhen ?? []).Where(w => !Known(w)).Select(w => $"{fact.Id} asked when {w.Fact}"));
            if (fact.Default is { } state && !fact.States.Contains(state))
            {
                wrong.Add($"{fact.Id} defaults to {state}");
            }
        }
        wrong.ShouldBeEmpty();
    }

    [Fact]
    public void EveryShippedPresetSaysFactsThereAreAsStatesTheyHaveOrNone()
    {
        PresetCatalog.Shipped.Presets.ShouldNotBeEmpty();
        PresetCatalog.Shipped.Presets.SelectMany(p => p.Settings.Where(s => s.Value != OutfitFacts.None && !Known(new FactIs(s.Key, s.Value))).Select(s => $"{p.Id}: {s.Key}={s.Value}"))
            .ShouldBeEmpty();
    }

    [Fact]
    public void EveryOutfitAndSakrKeywordSayingAFactIsOneThosePatchersOfferAndSaysFactsThereAre()
    {
        var outfit = BuiltPatchers.Open("outfit", new TestModlist(GameRelease.SkyrimSE) { OffersMissing = true });
        var sakr = BuiltPatchers.Open("sakr", new TestModlist(GameRelease.Fallout4) { OffersMissing = true });

        foreach (var session in new[] { outfit, sakr })
        {
            var offered = session.Traits.Select(t => t.Info.Name).ToHashSet(StringComparer.Ordinal);
            session.Facts.ShouldNotBeEmpty();
            session.Facts.SelectMany(f => f.Traits).Where(t => !offered.Contains(t)).ShouldBeEmpty();
            session.Facts.SelectMany(f => f.When).Where(w => !Known(w)).Select(w => w.Fact).ShouldBeEmpty();
        }
    }

    [Fact]
    public void EveryVanillaKeywordSayingAPieceIsOneTheVanillaPatcherOffersInOneGameOrTheOther()
    {
        var named = BuiltPatchers.Open("vanilla", new TestModlist(GameRelease.SkyrimSE)).Facts.SelectMany(f => f.Traits).Distinct().ToList();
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
        named.ShouldNotBeEmpty();
        named.Where(t => !offered.Contains(t)).ShouldBeEmpty();
    }

    private static bool Known(FactIs said) => OutfitFacts.Of(said.Fact) is { } fact && said.States.All(fact.States.Contains);
}
