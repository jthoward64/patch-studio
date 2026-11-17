// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.EndToEnd.Tests.Coverage;

public sealed class SakrCoverageTests
{
    // SAKR's keywords, as its plugin defines them, and the armor layer's
    private static readonly string[] Keywords =
    [
        "ObjectTypeArmor",
        .. "armorBottomButt armorBottomFull armorBottomLewd armorTopBreast armorTopFull armorTopLewd braBikini braMicroBikini braNormal braTagSheer pantsHotPants pantsLong pantsShorts pantsTagSheer pantsTagTight pantsThong pantyGString pantyNormal pantyTagSheer pantyThong shoesHighHeels shoesKillerHeels skirtLong skirtMicro skirtMini skirtShort skirtTagSheer skirtTagTight stockingsLong stockingsTagSheer stockingsTagShiny topCleavage topFull topLowCutCleavage topTagCropTop topTagHalterTop topTagSheer topTagSideBoob topTagTankTop topTagTight"
            .Split(' ').Select(k => "sakr_kwd_" + k),
    ];

    public static TheoryData<string, string> Wearers { get; } = WearerMatrix.Of(["cbbe", "fusiongirl"], ["zex", "skeletal-adjustments"]);

    [Theory]
    [MemberData(nameof(Wearers))]
    public void LeggingsGetLongPantsAndNoTopOrBraTag(string body, string skeleton)
    {
        using var tree = new TempTree();
        var (session, armors) = Fallout4Wearers.Open(tree, body, skeleton, Keywords);

        var leggings = Suggested(session, armors[2]);

        leggings.ShouldContain("sakr:sakr_kwd_pantsLong");
        leggings.ShouldNotContain(t => t.StartsWith("sakr:sakr_kwd_top", StringComparison.Ordinal) || t.StartsWith("sakr:sakr_kwd_bra", StringComparison.Ordinal));
    }

    [Theory]
    [MemberData(nameof(Wearers))]
    public void AHalterBikiniGetsItsBraAndPantyTagsAndNoTopTag(string body, string skeleton)
    {
        Assert.Skip("SAKR's top rules also take a bikini top for a top, and its script reads a non-sheer top before a bikini bra");
        using var tree = new TempTree();
        var (session, armors) = Fallout4Wearers.Open(tree, body, skeleton, Keywords);

        var bikini = Suggested(session, armors[0]);

        bikini.ShouldContain("sakr:sakr_kwd_braBikini");
        bikini.ShouldContain("sakr:sakr_kwd_pantyNormal");
        bikini.ShouldNotContain(t => t.StartsWith("sakr:sakr_kwd_top", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(BipedObjectFlag.TorsoArmor, true)]
    [InlineData(BipedObjectFlag.TorsoArmor | BipedObjectFlag.Body, false)]
    public void APieceInArmorSlotsAloneIsTheArmorLayer(BipedObjectFlag slots, bool armor)
    {
        using var tree = new TempTree();
        var (session, armors) = Fallout4Wearers.Open(tree, "fusiongirl", "zex", [0, slots, 0], Keywords);

        var suggestions = Coverage(session, armors[1]);

        var layer = suggestions.Where(s => s.Trait.QualifiedName.StartsWith("sakr:sakr_kwd_armorTop", StringComparison.Ordinal)).ToList();
        if (armor)
        {
            layer.ShouldNotBeEmpty();
            layer.ShouldAllBe(s => s.Reason.StartsWith("in armor slots, not the body's", StringComparison.Ordinal));
        }
        else
        {
            layer.ShouldBeEmpty();
        }
    }

    [Fact]
    public void AcceptingTheCoverageRecipeTagsTheLeggingsInTheExportedPlugin()
    {
        using var tree = new TempTree();
        var (session, armors) = Fallout4Wearers.Open(tree, "cbbe", "zex", Keywords);
        var leggings = armors[2];
        ListedRecord.Of(session, leggings);

        var replay = session.Do([new ApplyRecipe("sakr:coverage", [leggings])]);
        var result = ExportRun.Write(session, [ExportPresets.Plugin], tree.Path("out"), "Out", zip: false);

        replay.Problems.ShouldBeEmpty();
        replay.Traits[leggings].Keys.ShouldContain("sakr:sakr_kwd_pantsLong");
        result.Problems.ShouldBeEmpty();
        using var written = Fallout4Mod.CreateFromBinaryOverlay(tree.Path("out/Out.esp"), Fallout4Release.Fallout4);
        var keywords = written.Armors.Single(a => a.FormKey == leggings).Keywords!.Select(k => k.FormKey).ToList();
        using var master = Fallout4Mod.CreateFromBinaryOverlay(tree.Path("game/Data/Fallout4.esm"), Fallout4Release.Fallout4);
        keywords.ShouldContain(master.Keywords.Single(k => k.EditorID == "sakr_kwd_pantsLong").FormKey);
    }

    private static List<SuggestionState> Coverage(ProjectSession session, FormKey armor) =>
        [.. SuggestionStates.For(session.Patchers, session.Replay, [ListedRecord.Of(session, armor)]).Where(s => s.Recipe.QualifiedName == "sakr:coverage")];

    private static List<string> Suggested(ProjectSession session, FormKey armor) => [.. Coverage(session, armor).Select(s => s.Trait.QualifiedName)];
}
