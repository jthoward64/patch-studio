// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Patchers.Kit;
using Shouldly;
using static PatchStudio.Patchers.Kit.BodyChecks;

namespace PatchStudio.Patchers.Tests.OutfitKeywords;

public sealed class OrfCoverageRulesTests
{
    private readonly SkyrimMod _skyrim = new(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
    private readonly SkyrimMod _orf = new(ModKey.FromFileName("Outfit Recognition Framework.esp"), SkyrimRelease.SkyrimSE);

    public OrfCoverageRulesTests()
    {
        _skyrim.Keywords.Add(new Keyword(new FormKey(_skyrim.ModKey, 0x6C0EC), SkyrimRelease.SkyrimSE) { EditorID = "ArmorCuirass" });
        foreach (var (id, editorId) in new[] { (0xAF0u, "ORF_Dress"), (0x811u, "ORF_ShortSkirt"), (0x810u, "ORF_Revealing"), (0x812u, "ORF_NearlyNaked") })
        {
            _orf.Keywords.Add(new Keyword(new FormKey(_orf.ModKey, id), SkyrimRelease.SkyrimSE) { EditorID = editorId });
        }
    }

    [Theory]
    [InlineData(0.95, "outfit:ORF_Dress")]
    [InlineData(0.1, "outfit:ORF_ShortSkirt")]
    public void PanelsSlitUpToABaredHipAreASkirtAsLongAsTheyHang(double length, string skirt)
    {
        var dress = new FakeCoverage { [Breasts] = 1, [LeftHip] = 0, [RightHip] = 1, [PelvisFrontLow] = 1, [ButtLowerHalf] = 1 };
        foreach (var leg in new[] { Leg.Left, Leg.Right })
        {
            foreach (var (_, step) in leg.PanelHem().Steps.Where(s => s.At <= length))
            {
                dress[step] = 0.35;
            }
        }

        Suggested(dress).Where(t => t is "outfit:ORF_Dress" or "outfit:ORF_ShortSkirt").ShouldBe([skirt]);
    }

    [Theory]
    [InlineData(0.5, true)]
    [InlineData(0.95, false)]
    public void SheerClothCountsAsCoverButClothNearlyClearDoesNot(double seeThrough, bool nearlyNaked)
    {
        var piece = new FakeCoverage { [Body] = 0.1, Sheer = { [Body] = seeThrough } };

        Suggested(piece).Contains("outfit:ORF_NearlyNaked").ShouldBe(nearlyNaked);
    }

    [Fact]
    public void SheerClothOverAThirdOfTheBodyIsRevealing() =>
        Suggested(new() { [Body] = 0.3, Sheer = { [Body] = 0.5 } }).ShouldContain("outfit:ORF_Revealing");

    private List<string> Suggested(FakeCoverage coverage)
    {
        var item = _orf.Armors.AddNew("Item");
        item.Keywords = [_skyrim.Keywords.Single().ToLink()];
        var modlist = new TestModlist(GameRelease.SkyrimSE, _skyrim, _orf) { Coverage = coverage };
        var recipe = BuiltPatchers.Open("outfit", modlist).Recipes.Single(r => r.Info.Name == "coverage").RulesAlone();
        return [.. recipe.Suggest(modlist.Context(item), RecipeAsks.Run()).Select(s => s.Trait)];
    }
}
