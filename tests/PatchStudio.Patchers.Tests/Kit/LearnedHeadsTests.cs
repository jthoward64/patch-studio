// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Kit;

public sealed class LearnedHeadsTests
{
    [Theory]
    [InlineData("AND_ArmorTopT_Male", "AND_ArmorTop", true)]
    [InlineData("AND_BraT_Low", "AND_Bra", true)]
    [InlineData("AND_Bra", "AND_Bra", true)]
    [InlineData("AND_Bra_NoCover", "AND_Bra_NoCover", false)]
    [InlineData("AND_HimboSkirt", "AND_ShowgirlSkirt", true)]
    [InlineData("SLA_ThongT", "SLA_ThongT", false)]
    public void AnOutfitKeywordIsItsGarmentsHeadWithHowSeeThroughMeasuredBeside(string keyword, string head, bool graded)
    {
        var (learned, _, measures) = Rules(Outfit(), keyword).ShouldHaveSingleItem();

        learned.ShouldBe(head);
        measures.ShouldBe(graded ? ["LearnedLikelihood", "CoverageTransparency"] : ["LearnedLikelihood"]);
    }

    [Theory]
    [InlineData("AND_CoversAll")]
    [InlineData("AND_EffectivelyNaked_Male")]
    [InlineData("AND_PelvicFlashRiskHigh")]
    [InlineData("ExposedNipples")]
    public void WhatIsMeasuredOutrightKeepsItsRules(string keyword) =>
        Rules(Outfit(), keyword).ShouldAllBe(rule => rule.Head == null);

    [Fact]
    public void AMensKeywordTakesTheMensThresholdOnTheWomensHead()
    {
        var recipe = Outfit();
        var (head, atLeast, _) = Rules(recipe, "AND_Underwear_Male").ShouldHaveSingleItem();

        head.ShouldBe(Rules(recipe, "AND_Underwear").ShouldHaveSingleItem().Head);
        atLeast.ShouldBe(0.7, 1e-6);
    }

    [Fact]
    public void ASakrMensTagSharesTheWomensHead()
    {
        var sakr = new Mutagen.Bethesda.Fallout4.Fallout4Mod(ModKey.FromFileName("SkimpyArmorKeywordResource.esm"), Mutagen.Bethesda.Fallout4.Fallout4Release.Fallout4);
        sakr.Keywords.AddNew("sakr_kwd_topFull");
        var recipe = BuiltPatchers.Open("sakr", new TestModlist(GameRelease.Fallout4, sakr) { MeshShape = new FakeMeshShape() }).Recipes.ShouldHaveSingleItem();

        Rules(recipe, "sakr_kwd_topFull_MALE").ShouldHaveSingleItem().Head.ShouldBe("sakr_kwd_topFull");
    }

    private static IRecipe Outfit()
    {
        var andd = new SkyrimMod(ModKey.FromFileName("Advanced Nudity Detection.esp"), SkyrimRelease.SkyrimSE);
        andd.Keywords.AddNew("AND_Bra");
        return BuiltPatchers.Open("outfit", new TestModlist(GameRelease.SkyrimSE, andd) { MeshShape = new FakeMeshShape() }).Recipes.Single(r => r.Info.Name == "mesh-shape");
    }

    // each rule the Recipe runs for a keyword: the model head and threshold of its first term, where it has one, and what
    // its terms measure. The patcher's own copy of the kit, so read by its runtime types
    private static List<(string? Head, double AtLeast, List<string> Measures)> Rules(IRecipe recipe, string keyword)
    {
        var rules = (System.Collections.IEnumerable)recipe.GetType().GetField("_rules", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(recipe)!;
        List<(string?, double, List<string>)> found = [];
        foreach (var rule in rules.Cast<dynamic>())
        {
            if ((string)rule.Keyword != keyword)
            {
                continue;
            }
            List<string> measures = [];
            string? head = null;
            double atLeast = 0;
            foreach (var term in rule.Terms)
            {
                var measure = (string)term.Measure.GetType().Name;
                if (measures.Count == 0 && measure == "LearnedLikelihood")
                {
                    (head, atLeast) = ((string)term.Measure.Head, (double)term.AtLeast);
                }
                measures.Add(measure);
            }
            found.Add((head, atLeast, measures));
        }
        return found;
    }
}
