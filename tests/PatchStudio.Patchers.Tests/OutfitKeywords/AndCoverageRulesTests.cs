// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Patchers.Kit;
using Shouldly;
using static PatchStudio.Patchers.Kit.BodyChecks;

namespace PatchStudio.Patchers.Tests.OutfitKeywords;

public sealed class AndCoverageRulesTests
{
    private readonly SkyrimMod _andd = new(ModKey.FromFileName("Advanced Nudity Detection.esp"), SkyrimRelease.SkyrimSE);

    public AndCoverageRulesTests() => _andd.Keywords.Add(new Keyword(new FormKey(_andd.ModKey, 0x824), SkyrimRelease.SkyrimSE) { EditorID = "AND_Microskirt" });

    [Fact]
    public void AMicroskirtCoversTheHipsAndThePelvisFrontAndLeavesTheButtocksBottomBare() =>
        Suggested(new() { [LeftHip] = 1, [RightHip] = 1, [PelvisFrontSkin] = 1 }).ShouldContain("outfit:AND_Microskirt");

    [Fact]
    public void ASkirtOverTheButtocksBottomIsNoMicroskirt() =>
        Suggested(new() { [LeftHip] = 1, [RightHip] = 1, [PelvisFrontSkin] = 1, [ButtLowerHalf] = 1 }).ShouldNotContain("outfit:AND_Microskirt");

    [Fact]
    public void ASkirtThatStartsBelowThePelvisFrontIsNoMicroskirt() =>
        Suggested(new() { [LeftHip] = 1, [RightHip] = 1, [Leg.Left.InnerThigh] = 0 }).ShouldNotContain("outfit:AND_Microskirt");

    private List<string> Suggested(FakeCoverage coverage)
    {
        var skirt = _andd.Armors.AddNew("Skirt");
        var modlist = new TestModlist(GameRelease.SkyrimSE, _andd) { Coverage = coverage };
        var recipe = BuiltPatchers.Open("outfit", modlist).Recipes.Single(r => r.Info.Name == "coverage");
        return [.. recipe.TraitsFor(modlist.Context(skirt))];
    }
}
