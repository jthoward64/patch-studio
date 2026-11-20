// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using Shouldly;
using static PatchStudio.Patchers.Kit.BodyChecks;

namespace PatchStudio.Patchers.Tests.OutfitKeywords;

public sealed class SlaCoverageRulesTests
{
    private readonly SkyrimMod _skyrim = new(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
    private readonly SkyrimMod _sla = new(ModKey.FromFileName("SexLabAroused.esm"), SkyrimRelease.SkyrimSE);

    public SlaCoverageRulesTests()
    {
        _skyrim.Keywords.Add(new Keyword(new FormKey(_skyrim.ModKey, 0x6C0EC), SkyrimRelease.SkyrimSE) { EditorID = "ArmorCuirass" });
        foreach (var (id, editorId) in new[] { (0x8F3FDu, "SLA_ArmorTransparent"), (0x8F40Fu, "SLA_MicroSkirt"), (0x8F3FFu, "SLA_ArmorCapeMini") })
        {
            _sla.Keywords.Add(new Keyword(new FormKey(_sla.ModKey, id), SkyrimRelease.SkyrimSE) { EditorID = editorId });
        }
    }

    [Theory]
    [InlineData(0.5, true)]
    [InlineData(0.25, true)]
    [InlineData(0.1, false)]
    [InlineData(1, false)]
    public void ABraIsTransparentByItsOwnClothThoughItCoversLittleOfTheBody(double sheer, bool transparent) =>
        Suggested(new() { [Breasts] = 1, [Body] = 0.05, Sheer = { [Breasts] = sheer, [Body] = sheer } }).Contains("outfit:SLA_ArmorTransparent").ShouldBe(transparent);

    [Fact]
    public void SheerPantiesAreTransparent() =>
        Suggested(new() { [Vulva] = 1, [Body] = 0.03, Sheer = { [Vulva] = 0.5 } }).ShouldContain("outfit:SLA_ArmorTransparent");

    [Theory]
    [InlineData(1, true)]
    [InlineData(0, false)]
    public void ASkirtHangsInFrontOfTheCrotchWhereAPanelAtTheHipDoesNot(double front, bool skirt) =>
        Suggested(new() { [LeftHip] = 1, [RightHip] = 1, [PelvisFrontLow] = front }).Contains("outfit:SLA_MicroSkirt").ShouldBe(skirt);

    [Theory]
    [InlineData(1, true)]
    [InlineData(0, false)]
    public void ACapeHangsFromTheShouldersWhereABackpackSitsOnTheBack(double shoulders, bool cape) =>
        Suggested(new() { [ChestBack] = 1, [Shoulders] = shoulders, Gaps = { [ChestBack] = 3 } }).Contains("outfit:SLA_ArmorCapeMini").ShouldBe(cape);

    private List<string> Suggested(FakeCoverage coverage)
    {
        var item = _sla.Armors.AddNew("Item");
        item.Keywords = [_skyrim.Keywords.Single().ToLink()];
        var modlist = new TestModlist(GameRelease.SkyrimSE, _skyrim, _sla) { Coverage = coverage };
        var recipe = BuiltPatchers.Open("outfit", modlist).Recipes.Single(r => r.Info.Name == "coverage");
        return [.. recipe.Suggest(modlist.Context(item), RecipeAsks.Run()).Select(s => s.Trait)];
    }
}
