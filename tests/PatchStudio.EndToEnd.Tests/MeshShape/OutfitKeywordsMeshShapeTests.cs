// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Core.MeshShape;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.EndToEnd.Tests.MeshShape;

/// <summary>Outfit keywords' mesh shape Recipe on vendored outfits, with AND's and SexLab Aroused's keywords loaded.</summary>
public sealed class OutfitKeywordsMeshShapeTests
{
    private const string Recipe = "outfit:mesh-shape";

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
        var result = session.ExportAs(ExportFormat.Plugin, game.Tree.Path("out"), "Out", zip: false);

        replay.Problems.ShouldBeEmpty();
        result.Problems.ShouldBeEmpty();
        using var written = SkyrimMod.CreateFromBinaryOverlay(game.Tree.Path("out/Out.esp"), SkyrimRelease.SkyrimSE);
        var keywords = written.Armors.Single(a => a.FormKey == outfits.Guard).Keywords!.Select(k => k.FormKey).ToList();
        keywords.ShouldContain(Keyword(game, "AND_ArmorTop"));
        keywords.ShouldContain(Keyword(game, "AND_ArmorBottom"));
    }

    [Theory]
    [InlineData(EspWriter.Id, true)]
    [InlineData("skypatcher", false)]
    public async Task ReplacingTakesOffATraitKidGivesForGoodOnlyFromALayerOfAFrameworkAfterKid(string target, bool kidGivesItBack)
    {
        using var game = new SkyrimMo2();
        var outfits = Outfits(game, "3ba");
        game.Files("Tops", "Tops_KID.ini", $"Keyword = AND_ArmorTop|Armor|0x{outfits.Guard.ID:X}~Outfits.esp\n");
        game.Files("SkyPatcher", "SKSE/Plugins/SkyPatcher.ini", "[Patcher]\niEnableArmorPatching=1\n");
        var session = Open(game);
        var guard = ListedRecord.Of(session, outfits.Guard);
        session.IntoNewLayer(target);
        session.Do([new ApplyTrait("outfit:AND_Hotpants", [outfits.Guard])]).Problems.ShouldBeEmpty();
        SessionRecipe[] recipes = [session.Patchers.FindRecipe(Recipe)!];
        var replace = RecipeGroups.Of(session.Patchers, recipes).ToDictionary(g => g.Group, _ => GroupChoice.Replace);
        var top = new KeywordForm(Keyword(game, "AND_ArmorTop"));

        await session.Settled();
        var run = session.RunRecipes([guard], RecipeGroups.Run(session.Patchers, recipes, replace, null), TestContext.Current.CancellationToken);
        var replay = session.Do(RecipeRuns.Actions([run]));
        await session.Settled();

        run.Removed.ShouldBe([("outfit:AND_Hotpants", outfits.Guard)]);
        run.Unkeyworded.ShouldBe([(top, outfits.Guard)]);
        replay.Problems.ShouldBeEmpty();
        replay.Traits.GetValueOrDefault(outfits.Guard)?.Keys.ShouldNotContain("outfit:AND_Hotpants");
        var keywords = TraitStates.Effective(session.Replay, [guard], session.Modlist, session.Baseline, TestContext.Current.CancellationToken).Single().Keywords;
        keywords.Contains(top.FormKey).ShouldBe(kidGivesItBack);
        keywords.ShouldNotContain(Keyword(game, "AND_Hotpants"));
        if (kidGivesItBack)
        {
            session.Baseline(guard).Where(e => e.Edit.Change == new AddKeyword(top)).Select(e => (e.Origin as RuntimeOrigin)?.Framework).ShouldContain("Keyword Item Distributor (KID)");
        }
    }

    [Fact]
    public void WithoutMeshShapeThereIsNoMeshShapeRecipeAndNoRays()
    {
        using var game = new SkyrimMo2();
        var outfits = Outfits(game, "3ba");
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, Project.Of([]), SessionOptions.Default);

        session.Modlist.MeshShape.ShouldBeNull();
        session.Patchers.FindRecipe(Recipe).ShouldBeNull();
        Suggested(session, outfits.Guard).ShouldBeEmpty();
        MeshShapeDebug.Results(session, ListedRecord.Of(session, outfits.Guard), MaleFemaleGender.Female).ShouldBeEmpty();
    }

    [Fact]
    public void AQuietPatcherShowsNoSuggestionsButRunsAndItsAcceptedTraitsStillApply()
    {
        using var game = new SkyrimMo2();
        var outfits = Outfits(game, "3ba");
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, Project.Of([]), new SessionOptions(true, new HashSet<string> { "outfit" }));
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
        return SkyrimMo2.Open(modlist, Project.Of([]));
    }

    // a run of the mesh shape Recipe alone, as the Run Recipes dialog starts one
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
