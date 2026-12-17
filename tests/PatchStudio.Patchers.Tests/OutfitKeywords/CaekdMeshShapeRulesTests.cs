// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using Shouldly;
using static PatchStudio.Patchers.Kit.BodyChecks;

namespace PatchStudio.Patchers.Tests.OutfitKeywords;

public sealed class CaekdMeshShapeRulesTests
{
    private readonly SkyrimMod _skyrim = new(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
    private readonly SkyrimMod _caekd = new(ModKey.FromFileName("CAEKD - Clothing & Armor Exposure Keyword Distribution.esp"), SkyrimRelease.SkyrimSE);

    public CaekdMeshShapeRulesTests()
    {
        _skyrim.Keywords.Add(new Keyword(new FormKey(_skyrim.ModKey, 0x6C0EC), SkyrimRelease.SkyrimSE) { EditorID = "ArmorCuirass" });
        foreach (var (id, editorId) in new[] { (0x800u, "ExposedNavel"), (0x801u, "ExposedNipples"), (0x807u, "CoveredNipples") })
        {
            _caekd.Keywords.Add(new Keyword(new FormKey(_caekd.ModKey, id), SkyrimRelease.SkyrimSE) { EditorID = editorId });
        }
    }

    [Fact]
    public void AnAccessoryCoveringNoneOfTheAreasLeavesNoneExposed() =>
        Suggested(new() { [Body] = 0.1 }, body: false).ShouldNotContain("outfit:ExposedNipples");

    [Fact]
    public void ABodyPieceInTheBodySlotExposesWhatItLeavesBare() =>
        Suggested(new() { [Body] = 0.4 }, body: true).ShouldContain("outfit:ExposedNipples");

    [Fact]
    public void AModularTopCoveringTheNipplesExposesTheNavel()
    {
        var suggested = Suggested(new() { [LeftNipple] = 1, [RightNipple] = 1 }, body: false);

        suggested.ShouldContain("outfit:CoveredNipples");
        suggested.ShouldContain("outfit:ExposedNavel");
    }

    private List<string> Suggested(FakeMeshShape meshShape, bool body)
    {
        var item = _caekd.Armors.AddNew("Item");
        if (body)
        {
            item.Keywords = [_skyrim.Keywords.Single().ToLink()];
            item.BodyTemplate = new BodyTemplate { FirstPersonFlags = BipedObjectFlag.Body };
        }
        var modlist = new TestModlist(GameRelease.SkyrimSE, _skyrim, _caekd) { MeshShape = meshShape };
        var recipe = BuiltPatchers.Open("outfit", modlist).Recipes.Single(r => r.Info.Name == "mesh-shape").RulesAlone();
        return [.. recipe.Suggest(modlist.Context(item), RecipeAsks.Run()).Select(s => s.Trait)];
    }
}
