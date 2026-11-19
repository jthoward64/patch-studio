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
        _sla.Keywords.Add(new Keyword(new FormKey(_sla.ModKey, 0x8F3FD), SkyrimRelease.SkyrimSE) { EditorID = "SLA_ArmorTransparent" });
    }

    [Theory]
    [InlineData(0.5, true)]
    [InlineData(0.1, false)]
    [InlineData(1, false)]
    public void ABraIsTransparentByItsOwnClothThoughItCoversLittleOfTheBody(double sheer, bool transparent) =>
        Suggested(new() { [Breasts] = 1, [Body] = 0.05, Sheer = { [Breasts] = sheer, [Body] = sheer } }).Contains("outfit:SLA_ArmorTransparent").ShouldBe(transparent);

    [Fact]
    public void SheerPantiesAreTransparent() =>
        Suggested(new() { [Vulva] = 1, [Body] = 0.03, Sheer = { [Vulva] = 0.5 } }).ShouldContain("outfit:SLA_ArmorTransparent");

    private List<string> Suggested(FakeCoverage coverage)
    {
        var item = _sla.Armors.AddNew("Item");
        item.Keywords = [_skyrim.Keywords.Single().ToLink()];
        var modlist = new TestModlist(GameRelease.SkyrimSE, _skyrim, _sla) { Coverage = coverage };
        var recipe = BuiltPatchers.Open("outfit", modlist).Recipes.Single(r => r.Info.Name == "coverage");
        return [.. recipe.TraitsFor(modlist.Context(item))];
    }
}
