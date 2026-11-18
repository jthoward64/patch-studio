// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Shouldly;
using static PatchStudio.Patchers.Kit.BodyChecks;

namespace PatchStudio.Patchers.Tests.Sakr;

public sealed class SakrCoverageRulesTests
{
    private readonly Fallout4Mod _sakr = new(ModKey.FromFileName("SkimpyArmorKeywordResource.esm"), Fallout4Release.Fallout4);

    public SakrCoverageRulesTests()
    {
        foreach (var id in new[] { "sakr_kwd_pantsThong", "sakr_kwd_pantyThong", "sakr_kwd_pantsShorts" })
        {
            _sakr.Keywords.AddNew(id);
        }
    }

    [Fact]
    public void ThongCutPantsAreThongPantsThoughTheirStripCoversTheRearBetweenTheButtocks()
    {
        var suggested = Suggested(new() { [Vulva] = 1, [Rear] = 1, [ButtCleft] = 1, [PelvisFront] = 1, [BellyFront] = 1, [Body] = 0.5 });

        suggested.ShouldContain("sakr:sakr_kwd_pantsThong");
        suggested.ShouldNotContain("sakr:sakr_kwd_pantyThong");
    }

    [Fact]
    public void AThongPantyIsAPantyNotThongPants()
    {
        var suggested = Suggested(new() { [Vulva] = 1, [Rear] = 1, [ButtCleft] = 1, [PelvisFront] = 1, [Body] = 0.1 });

        suggested.ShouldContain("sakr:sakr_kwd_pantyThong");
        suggested.ShouldNotContain("sakr:sakr_kwd_pantsThong");
    }

    [Fact]
    public void PantsCoveringTheButtocksBottomAreNotThongPants() =>
        Suggested(new() { [Vulva] = 1, [Rear] = 1, [ButtLowerHalf] = 1, [BellyFront] = 1 }).ShouldNotContain("sakr:sakr_kwd_pantsThong");

    [Fact]
    public void ShortsWhoseLegsEndHighOnTheThighAreShorts() =>
        Suggested(new() { [Vulva] = 1, [Rear] = 1, [BetweenThighs] = 1, [LeftHip] = 1, [RightHip] = 1, [InnerThighsTop] = 1, [Buttocks] = 1 }).ShouldContain("sakr:sakr_kwd_pantsShorts");

    [Fact]
    public void ClothOpenBetweenTheThighsTopsIsNoShorts() =>
        Suggested(new() { [Vulva] = 1, [Rear] = 1, [BetweenThighs] = 1, [LeftHip] = 1, [RightHip] = 1, [Buttocks] = 1 }).ShouldNotContain("sakr:sakr_kwd_pantsShorts");

    private List<string> Suggested(FakeCoverage coverage)
    {
        var pants = _sakr.Armors.AddNew("Pants");
        var modlist = new TestModlist(GameRelease.Fallout4, _sakr) { Coverage = coverage };
        var recipe = BuiltPatchers.Open("sakr", modlist).Recipes.ShouldHaveSingleItem();
        return [.. recipe.TraitsFor(modlist.Context(pants))];
    }
}
