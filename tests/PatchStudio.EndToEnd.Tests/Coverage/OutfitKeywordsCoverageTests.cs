// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Coverage;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.EndToEnd.Tests.Coverage;

/// <summary>Outfit keywords' coverage recipe on vendored outfits, with AND's and SexLab Aroused's keywords loaded.</summary>
public sealed class OutfitKeywordsCoverageTests
{
    private const string Recipe = "outfit:coverage";

    [Theory]
    [InlineData("cbbe")]
    [InlineData("3ba")]
    public void BootsGetNothingHoodsNoBottomAndArmorsTheirBottom(string body)
    {
        using var game = new SkyrimMo2();
        var outfits = Outfits(game, body);
        var session = Open(game);

        Suggested(session, outfits.Boots).ShouldBeEmpty();
        Suggested(session, outfits.Hood).ShouldNotContain(t => t.Contains("Bottom", StringComparison.Ordinal) || t.Contains("Skirt", StringComparison.Ordinal));
        Suggested(session, outfits.Guard).ShouldContain("outfit:AND_ArmorBottom");
        Suggested(session, outfits.Barbarian).ShouldContain("outfit:AND_ArmorBottom");
    }

    [Theory]
    [InlineData("cbbe")]
    [InlineData("3ba")]
    public void AFullCuirassIsAnArmorTop(string body)
    {
        using var game = new SkyrimMo2();
        var outfits = Outfits(game, body);
        var session = Open(game);

        Suggested(session, outfits.Guard).ShouldContain("outfit:AND_ArmorTop");
    }

    [Fact]
    public void AcceptingTheRecipeWritesTheFrameworksKeywordsToThePlugin()
    {
        using var game = new SkyrimMo2();
        var outfits = Outfits(game, "3ba");
        var session = Open(game);

        var replay = session.Do(RecipeRuns.Actions([session.RunRecipes(
            [ListedRecord.Of(session, outfits.Guard)], new SuggestionAsk([session.Patchers.FindRecipe(Recipe)!], Running: true), TestContext.Current.CancellationToken)]));
        var result = ExportRun.Write(session, ExportFormat.Plugin, game.Tree.Path("out"), "Out", zip: false);

        replay.Problems.ShouldBeEmpty();
        result.Problems.ShouldBeEmpty();
        using var written = SkyrimMod.CreateFromBinaryOverlay(game.Tree.Path("out/Out.esp"), SkyrimRelease.SkyrimSE);
        var keywords = written.Armors.Single(a => a.FormKey == outfits.Guard).Keywords!.Select(k => k.FormKey).ToList();
        keywords.ShouldContain(Keyword(game, "AND_ArmorTop"));
        keywords.ShouldContain(Keyword(game, "AND_ArmorBottom"));
    }

    [Fact]
    public void WithoutCoverageThereIsNoCoverageRecipeAndNoRays()
    {
        using var game = new SkyrimMo2();
        var outfits = Outfits(game, "3ba");
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, new Project(modlist.Id, []), SessionOptions.Default);

        session.Modlist.Coverage.ShouldBeNull();
        session.Patchers.FindRecipe(Recipe).ShouldBeNull();
        Suggested(session, outfits.Guard).ShouldBeEmpty();
        CoverageDebug.Results(session, ListedRecord.Of(session, outfits.Guard), MaleFemaleGender.Female).ShouldBeEmpty();
    }

    [Fact]
    public void AQuietPatcherShowsNoSuggestionsButRunsAndItsAcceptedTraitsStillApply()
    {
        using var game = new SkyrimMo2();
        var outfits = Outfits(game, "3ba");
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, new Project(modlist.Id, []), new SessionOptions(true, new HashSet<string> { "outfit" }));
        var guard = ListedRecord.Of(session, outfits.Guard);

        SuggestionStates.For(session.Patchers, session.Replay, [guard], session.Modlist, TestContext.Current.CancellationToken)
            .ShouldNotContain(s => s.Recipe.Patcher.Id == "outfit");
        Suggested(session, outfits.Guard).ShouldContain("outfit:AND_ArmorBottom");
        var replay = session.Do([new ApplyTrait("outfit:AND_ArmorBottom", [outfits.Guard], Recipe)]);

        replay.Problems.ShouldBeEmpty();
        replay.Traits[outfits.Guard].Keys.ShouldContain("outfit:AND_ArmorBottom");
    }

    private sealed record Worn(FormKey Boots, FormKey Hood, FormKey Guard, FormKey Barbarian);

    // the vendored Skyrim outfits on that body and the 3BA skeleton, with the frameworks' keyword plugins
    private static Worn Outfits(SkyrimMo2 game, string body)
    {
        OutfitFrameworks.Load(game, "ANDD Female", "ANDD Male", "SLA");
        var race = SkyrimWearers.Race(game, body, "3ba");
        var mod = game.Mod("Outfits");
        return new Worn(
            SkyrimWearers.Outfit(game, mod, race, "executioner/boots_1.nif", BipedObjectFlag.Feet).FormKey,
            SkyrimWearers.Outfit(game, mod, race, "executioner/hood_1.nif", BipedObjectFlag.Hair).FormKey,
            SkyrimWearers.Outfit(game, mod, race, "guard/cuirassf_1.nif", BipedObjectFlag.Body).FormKey,
            SkyrimWearers.Outfit(game, mod, race, "barbarian/torsof_1.nif", BipedObjectFlag.Body).FormKey);
    }

    private static ProjectSession Open(SkyrimMo2 game)
    {
        var modlist = game.Write();
        return SkyrimMo2.Open(modlist, new Project(modlist.Id, []));
    }

    // a run of the coverage Recipe alone, as the Run Recipes dialog starts one
    private static List<SuggestionState> Suggestions(ProjectSession session, FormKey armor) =>
        session.Patchers.FindRecipe(Recipe) is { } recipe
            ? [.. session.RunRecipes([ListedRecord.Of(session, armor)], new SuggestionAsk([recipe], Running: true), TestContext.Current.CancellationToken).Suggestions]
            : [];

    private static List<string> Suggested(ProjectSession session, FormKey armor) => [.. Suggestions(session, armor).Select(s => s.Trait.QualifiedName)];

    private static FormKey Keyword(SkyrimMo2 game, string editorId)
    {
        using var plugin = SkyrimMod.CreateFromBinaryOverlay(game.Tree.Path("MO2/mods/Advanced Nudity Detection/Advanced Nudity Detection.esp"), SkyrimRelease.SkyrimSE);
        return plugin.Keywords.Single(k => k.EditorID == editorId).FormKey;
    }
}
