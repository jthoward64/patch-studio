// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Fallout4;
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
    public void BottomsAloneGetTheirBottomTagAndNoTopOrBraTag(string body, string skeleton)
    {
        Assert.SkipWhen(body == "fusiongirl", "on Fusion Girl, bottoms alone count as covering the breasts' skin, so SAKR offers them top tags");
        using var tree = new TempTree();
        var (session, armors) = Fallout4Wearers.Open(tree, body, skeleton, Keywords);
        IReadOnlyList<string> Suggested(int outfit) =>
            [.. SuggestionStates.For(session.Patchers, session.Replay, [ListedRecord.Of(session, armors[outfit])]).Where(s => s.Recipe.QualifiedName == "sakr:coverage").Select(s => s.Trait.QualifiedName)];

        var bikini = Suggested(0);
        var leggings = Suggested(2);

        bikini.ShouldContain("sakr:sakr_kwd_pantyNormal");
        leggings.ShouldContain("sakr:sakr_kwd_pantsLong");
        bikini.Concat(leggings).ShouldNotContain(t => t.StartsWith("sakr:sakr_kwd_top", StringComparison.Ordinal) || t.StartsWith("sakr:sakr_kwd_bra", StringComparison.Ordinal));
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
}
