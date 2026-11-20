// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Coverage;
using PatchStudio.Core.Patching;
using PatchStudio.Patchers.Kit;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Kit;

/// <summary>A run measuring one sex's meshes replaces only Traits measured on that sex alone.</summary>
public sealed class ReplaceBySexTests
{
    [Theory]
    [InlineData(MaleFemaleGender.Female, "outfit:AND_Bra", "outfit:AND_Bra_Male")]
    [InlineData(MaleFemaleGender.Male, "outfit:AND_Bra_Male", "outfit:AND_Bra")]
    public void AndKeywordsOfTheOtherSexAreNotReplaced(MaleFemaleGender sex, string replaced, string left)
    {
        var andd = new SkyrimMod(ModKey.FromFileName("Advanced Nudity Detection.esp"), SkyrimRelease.SkyrimSE);
        andd.Keywords.Add(new Mutagen.Bethesda.Skyrim.Keyword(new FormKey(andd.ModKey, 0x804), SkyrimRelease.SkyrimSE) { EditorID = "AND_Bra" });
        andd.Keywords.Add(new Mutagen.Bethesda.Skyrim.Keyword(new FormKey(andd.ModKey, 0x87A), SkyrimRelease.SkyrimSE) { EditorID = "AND_Bra_Male" });
        var ask = Replacing(new TestModlist(GameRelease.SkyrimSE, andd) { Coverage = new FakeCoverage() }, "outfit:coverage", sex);

        ask.Replaced.ShouldContain(replaced);
        ask.Replaced.ShouldNotContain(left);
        Replacing(new TestModlist(GameRelease.SkyrimSE, andd) { Coverage = new FakeCoverage() }, "outfit:coverage", null).Replaced.ShouldContain(left);
    }

    [Theory]
    [InlineData(MaleFemaleGender.Female, "sakr:sakr_kwd_topTagTight", "sakr:sakr_kwd_topTagTight_MALE")]
    [InlineData(MaleFemaleGender.Male, "sakr:sakr_kwd_topTagTight_MALE", "sakr:sakr_kwd_topTagTight")]
    public void SakrTagsOfTheOtherSexInTheSameGroupAreNotReplaced(MaleFemaleGender sex, string replaced, string left)
    {
        var sakr = new Fallout4Mod(ModKey.FromFileName("SkimpyArmorKeywordResource.esm"), Fallout4Release.Fallout4);
        sakr.Keywords.AddNew("sakr_kwd_topTagTight");
        sakr.Keywords.AddNew("sakr_kwd_topTagTight_MALE");
        var modlist = new TestModlist(GameRelease.Fallout4, sakr) { Coverage = new FakeCoverage() };

        var ask = Replacing(modlist, "sakr:coverage", sex);

        ask.Replaced.ShouldContain(replaced);
        ask.Replaced.ShouldNotContain(left);
        Replacing(modlist, "sakr:coverage", null).Replaced.ShouldContain(left);
    }

    [Theory]
    [InlineData(MaleFemaleGender.Female)]
    [InlineData(MaleFemaleGender.Male)]
    public void AUnisexKeywordMeasuredOnBothSexesIsNotReplacedByAOneSexRun(MaleFemaleGender sex)
    {
        CoverageTerm[] terms = [new(new CoverageShare("front", new CoverageCheck(new BodyPoint(BodyRegion.Chest), new Aim(0), new Fan(60, 7))), AtLeast: 0.75)];
        var recipe = new CoverageRecipe(
            new RecipeInfo("coverage", "Coverage"), new FakeCoverage(),
            [new("Unisex", MaleFemaleGender.Female, terms), new("Unisex", MaleFemaleGender.Male, terms), new("Hers", MaleFemaleGender.Female, terms)],
            id => $"p:{id}");
        var sessions = PatcherSessions.Open([new FakePatcher("p", [new FakeTrait("Unisex", _ => [], group: "G"), new FakeTrait("Hers", _ => [], group: "G")], [recipe])], null!);
        var choices = new Dictionary<string, GroupChoice> { ["G"] = GroupChoice.Replace };

        var ask = RecipeGroups.Run(sessions, [.. sessions.Recipes], choices, sex, followOns: true);

        ask.Replaced.ShouldNotContain("p:Unisex");
        ask.Replaced.Contains("p:Hers").ShouldBe(sex == MaleFemaleGender.Female);
        RecipeGroups.Run(sessions, [.. sessions.Recipes], choices, null, followOns: true).Replaced.ShouldBe(["p:Unisex", "p:Hers"], ignoreOrder: true);
    }

    // the coverage Recipe run alone, every Trait group it sets replaced
    private static SuggestionAsk Replacing(TestModlist modlist, string recipe, MaleFemaleGender? sex)
    {
        var sessions = PatcherSessions.Open(BuiltPatchers.All, modlist);
        SessionRecipe[] recipes = [sessions.FindRecipe(recipe).ShouldNotBeNull()];
        return RecipeGroups.Run(sessions, recipes, RecipeGroups.Of(sessions, recipes).ToDictionary(g => g.Group, _ => GroupChoice.Replace), sex, followOns: true);
    }
}
