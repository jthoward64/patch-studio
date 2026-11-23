// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using Shouldly;

namespace PatchStudio.EndToEnd.Tests.Coverage;

public sealed class SakrCoverageTests
{
    // SAKR's keywords, as its plugin defines them, and the armor layer's
    internal static readonly string[] Keywords =
    [
        "ObjectTypeArmor",
        .. "armorBottomButt armorBottomFull armorBottomLewd armorTopBreast armorTopFull armorTopLewd braBikini braMicroBikini braNormal braTagSheer pantsHotPants pantsLong pantsShorts pantsTagSheer pantsTagTight pantsThong pantyGString pantyNormal pantyTagSheer pantyThong shoesHighHeels shoesKillerHeels skirtLong skirtMicro skirtMini skirtShort skirtTagSheer skirtTagTight stockingsLong stockingsTagSheer stockingsTagShiny topCleavage topFull topLowCutCleavage topTagCropTop topTagHalterTop topTagSheer topTagSideBoob topTagTankTop topTagTight"
            .Split(' ').Select(k => "sakr_kwd_" + k),
    ];

    public static TheoryData<string, string> Wearers { get; } = WearerMatrix.Of(["cbbe", "fusiongirl"], ["zex", "skeletal-adjustments"]);

    [Theory]
    [MemberData(nameof(Wearers))]
    public void ByTheRulesLeggingsGetLongPantsAndNoTopOrBraTag(string body, string skeleton)
    {
        using var tree = new TempTree();
        var (session, armors) = Fallout4Wearers.Open(tree, body, skeleton, Keywords);

        var leggings = Suggested(session, armors[2], rules: true);

        leggings.ShouldContain("sakr:sakr_kwd_pantsLong");
        leggings.ShouldNotContain(t => t.StartsWith("sakr:sakr_kwd_top", StringComparison.Ordinal) || t.StartsWith("sakr:sakr_kwd_bra", StringComparison.Ordinal));
    }

    [Theory]
    [MemberData(nameof(Wearers))]
    public void ByTheRulesAHalterBikiniGetsItsBraAndPantyTagsAndNoTopTag(string body, string skeleton)
    {
        using var tree = new TempTree();
        var (session, armors) = Fallout4Wearers.Open(tree, body, skeleton, Keywords);

        var bikini = Suggested(session, armors[0], rules: true);

        bikini.ShouldContain("sakr:sakr_kwd_braBikini");
        bikini.ShouldContain("sakr:sakr_kwd_pantyNormal");
        bikini.ShouldNotContain(t => t.StartsWith("sakr:sakr_kwd_top", StringComparison.Ordinal));
    }

    [Theory]
    [MemberData(nameof(Wearers))]
    public void ByTheRulesAFittedCropTopIsTight(string body, string skeleton)
    {
        using var tree = new TempTree();
        var (session, armors) = Fallout4Wearers.Open(tree, body, skeleton, Keywords);

        var cropTop = Suggested(session, armors[1], rules: true);

        cropTop.ShouldContain("sakr:sakr_kwd_topTagCropTop");
        cropTop.ShouldContain("sakr:sakr_kwd_topTagTight");
    }

    [Theory]
    [MemberData(nameof(Wearers))]
    public void TheModelTagsAHalterBikiniABikiniBraAndNoTopOnAnyBody(string body, string skeleton)
    {
        using var tree = new TempTree();
        var (session, armors) = Fallout4Wearers.Open(tree, body, skeleton, Keywords);

        var bikini = Suggested(session, armors[0]);

        bikini.ShouldContain("sakr:sakr_kwd_braBikini");
        bikini.ShouldContain(t => t.StartsWith("sakr:sakr_kwd_panty", StringComparison.Ordinal));
        bikini.ShouldNotContain(t => t.StartsWith("sakr:sakr_kwd_top", StringComparison.Ordinal) || t.StartsWith("sakr:sakr_kwd_pants", StringComparison.Ordinal));
    }

    [Theory]
    [MemberData(nameof(Wearers))]
    public void TheModelGivesLeggingsNoTopBraOrSkirtTagOnAnyBody(string body, string skeleton)
    {
        using var tree = new TempTree();
        var (session, armors) = Fallout4Wearers.Open(tree, body, skeleton, Keywords);

        Suggested(session, armors[2]).ShouldNotContain(t => System.Text.RegularExpressions.Regex.IsMatch(t, "^sakr:sakr_kwd_(top|bra|skirt)"));
    }

    public static TheoryData<string> NotWornByPeople { get; } = ["unplayable race", "power armor", "eyes slot"];

    [Theory]
    [MemberData(nameof(NotWornByPeople))]
    public void ArmorsNotWornByPeopleAreNotMeasured(string why)
    {
        using var tree = new TempTree();
        var options = why switch
        {
            "unplayable race" => new Fallout4WearerOptions(Playable: false),
            "power armor" => new Fallout4WearerOptions(Alter: (armor, keyword) => armor.Keywords = [new FormLink<IKeywordGetter>(keyword("ArmorTypePower"))]),
            _ => new Fallout4WearerOptions(Alter: (armor, _) => armor.BipedBodyTemplate!.FirstPersonFlags = BipedObjectFlag.Eyes),
        };
        var (session, armors) = Fallout4Wearers.Open(tree, "cbbe", "zex", options, [.. Keywords, "ArmorTypePower"]);

        Suggested(session, armors[2]).ShouldBeEmpty();
    }

    [Fact]
    public void ARingSlotIsStillMeasured()
    {
        using var tree = new TempTree();
        var options = new Fallout4WearerOptions(Alter: (armor, _) => armor.BipedBodyTemplate!.FirstPersonFlags = BipedObjectFlag.Ring);
        var (session, armors) = Fallout4Wearers.Open(tree, "cbbe", "zex", options, Keywords);

        Suggested(session, armors[0]).ShouldContain("sakr:sakr_kwd_braBikini");
    }

    [Fact]
    public void AcceptingTheCoverageRecipeTagsTheBikiniInTheExportedPlugin()
    {
        using var tree = new TempTree();
        var (session, armors) = Fallout4Wearers.Open(tree, "cbbe", "zex", Keywords);
        var bikini = armors[0];
        ListedRecord.Of(session, bikini);

        var replay = session.Do(RecipeRuns.Actions([session.RunRecipes(
            [ListedRecord.Of(session, bikini)], new SuggestionAsk([session.Patchers.FindRecipe("sakr:coverage")!], Running: true), TestContext.Current.CancellationToken)]));
        var result = ExportRun.Write(session, ExportFormat.Plugin, tree.Path("out"), "Out", zip: false);

        replay.Problems.ShouldBeEmpty();
        replay.Traits[bikini].Keys.ShouldContain("sakr:sakr_kwd_braBikini");
        result.Problems.ShouldBeEmpty();
        using var written = Fallout4Mod.CreateFromBinaryOverlay(tree.Path("out/Out.esp"), Fallout4Release.Fallout4);
        var keywords = written.Armors.Single(a => a.FormKey == bikini).Keywords!.Select(k => k.FormKey).ToList();
        using var master = Fallout4Mod.CreateFromBinaryOverlay(tree.Path("game/Data/Fallout4.esm"), Fallout4Release.Fallout4);
        keywords.ShouldContain(master.Keywords.Single(k => k.EditorID == "sakr_kwd_braBikini").FormKey);
    }

    [Fact]
    public void ReplacingSakrTagsTheBikiniShipsTakesTheWrongOnesOffTheExportedPlugin()
    {
        using var tree = new TempTree();
        var options = new Fallout4WearerOptions(Alter: (armor, keyword) =>
            armor.Keywords = [.. armor.Keywords ?? [], new FormLink<IKeywordGetter>(keyword("sakr_kwd_pantsTagSheer")), new FormLink<IKeywordGetter>(keyword("sakr_kwd_skirtLong"))]);
        var (session, armors) = Fallout4Wearers.Open(tree, "cbbe", "zex", options, Keywords);
        var bikini = armors[0];
        var recipes = new[] { session.Patchers.FindRecipe("sakr:coverage")! };
        var ask = RecipeGroups.Run(session.Patchers, recipes, new Dictionary<string, GroupChoice> { ["SAKR"] = GroupChoice.Replace }, null, followOns: true);

        var run = session.RunRecipes([ListedRecord.Of(session, bikini)], ask, TestContext.Current.CancellationToken);
        var replay = session.Do(RecipeRuns.Actions([run]));
        var result = ExportRun.Write(session, ExportFormat.Plugin, tree.Path("out"), "Out", zip: false);

        replay.Problems.ShouldBeEmpty();
        replay.Traits[bikini].Keys.ShouldContain("sakr:sakr_kwd_braBikini");
        result.Problems.ShouldBeEmpty();
        using var written = Fallout4Mod.CreateFromBinaryOverlay(tree.Path("out/Out.esp"), Fallout4Release.Fallout4);
        using var master = Fallout4Mod.CreateFromBinaryOverlay(tree.Path("game/Data/Fallout4.esm"), Fallout4Release.Fallout4);
        var names = written.Armors.Single(a => a.FormKey == bikini).Keywords!.Select(k => master.Keywords.Single(m => m.FormKey == k.FormKey).EditorID).ToList();
        names.ShouldContain("sakr_kwd_braBikini");
        names.ShouldNotContain("sakr_kwd_pantsTagSheer");
        names.ShouldNotContain("sakr_kwd_skirtLong");
    }

    private static List<SuggestionState> Coverage(ProjectSession session, FormKey armor, bool rules = false)
    {
        var recipe = session.Patchers.FindRecipe("sakr:coverage")!;
        return [.. session.RunRecipes([ListedRecord.Of(session, armor)], new SuggestionAsk([rules ? recipe with { Recipe = recipe.Recipe.RulesAlone() } : recipe], Running: true), TestContext.Current.CancellationToken)
            .Suggestions];
    }

    // as the app suggests, or by the rules alone, which were fitted across bodies and skeletons
    private static List<string> Suggested(ProjectSession session, FormKey armor, bool rules = false) => [.. Coverage(session, armor, rules).Select(s => s.Trait.QualifiedName)];
}
