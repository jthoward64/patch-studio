// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.Json;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using Shouldly;

namespace PatchStudio.Patchers.Tests.OutfitKeywords;

/// <summary>The Recipe giving DFFMA's keywords for what ANDD's say an armor covers, judged by DFFMA's own animation conditions.</summary>
public sealed class ModestyRecipeTests
{
    private static readonly string[] Dffma = ["Modesty", "NoModesty", "NoModestyTop", "NoModestyBottom", "NoModestyAll"];

    private static readonly bool[] Bodies = [false, true];

    private static readonly int[][] SlotSets = [[32], [32, 52], [32, 49], [52], [49], [46], [56], [48], [59], [45], [44], [53], [54], [30]];

    private readonly SkyrimMod _skyrim = Plugin("Skyrim.esm", (0x06C0EC, "ArmorCuirass"));
    private readonly SkyrimMod _dffma = Plugin("Modesty_Keyword.esp", (0xD59, "Modesty"), (0xD99, "NoModesty"), (0xD85, "NoModestyTop"), (0xD86, "NoModestyBottom"), (0xD87, "NoModestyAll"));
    private readonly SkyrimMod _andd = Plugin(
        "Advanced Nudity Detection.esp", (0x804, "AND_Bra"), (0x81F, "AND_Thong"), (0x82A, "AND_ArmorTop"), (0x82C, "AND_ArmorBottom"), (0x826, "AND_NipplePasties"));
    private readonly SkyrimMod _armors = new(ModKey.FromFileName("Armors.esp"), SkyrimRelease.SkyrimSE);

    [Fact]
    public void GivesWhatTheAuthorAdvisesForBodyPieces()
    {
        var bikini = Piece("Bikini", [32], body: true, "AND_Bra", "AND_Thong");
        var topless = Piece("Topless", [32], body: true, "AND_NipplePasties", "AND_Thong");
        var shirt = Piece("Shirt", [32], body: false, "AND_ArmorTop");
        var plain = Piece("Plain", [32], body: true);
        var (modlist, recipe) = Recipe();

        recipe.Info.DisplayName.ShouldBe("Infer Dynamic Female Modesty Traits from Advanced Nudity Detection");
        recipe.Type.ShouldNotBeNull().Id.ShouldBe("outfit:modesty");
        recipe.RecordTypes.ShouldBe(["Armor"]);
        recipe.Traits.ShouldBe(["outfit:Modesty", "outfit:NoModesty", "outfit:NoModestyTop", "outfit:NoModestyBottom", "outfit:NoModestyAll"], ignoreOrder: true);
        recipe.Suggest(modlist.Context(bikini), RecipeAsks.Run()).ShouldHaveSingleItem().ShouldBe(new Suggestion("outfit:NoModesty", "ANDD keywords cover top and bottom"));
        Given(recipe, modlist, topless).ShouldBe(["Modesty", "NoModesty"], ignoreOrder: true);
        Given(recipe, modlist, shirt).ShouldBe(["NoModestyTop"]);
        Given(recipe, modlist, plain).ShouldBeEmpty();
    }

    [Fact]
    public void SuggestsOnlyWhenRunAndNothingDismissedOrWithoutBothMods()
    {
        var bikini = Piece("Bikini", [32], body: true, "AND_Bra", "AND_Thong");
        var (modlist, recipe) = Recipe();

        recipe.Suggest(modlist.Context(bikini), RecipeAsks.Shown()).ShouldBeEmpty();
        recipe.Suggest(modlist.Context(bikini), RecipeAsks.Run("outfit:NoModesty")).ShouldBeEmpty();
        BuiltPatchers.Open("outfit", new TestModlist(GameRelease.SkyrimSE, _skyrim, _andd, _armors)).Recipes.ShouldNotContain(r => r.Info.Name == "modesty");
    }

    [Fact]
    public void WhatItGivesCountsInDffmasOwnConditionsAsCoveringWhatAnddsKeywordsSayOnEverySlot()
    {
        using var cases = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "OutfitKeywords", "Data", "dffma-single-piece.json")));
        var dffma = cases.RootElement.EnumerateArray().ToDictionary(
            c => Key([.. c.GetProperty("slots").EnumerateArray().Select(s => s.GetInt32())], c.GetProperty("body").GetBoolean(), [.. c.GetProperty("keywords").EnumerateArray().Select(k => k.GetString()!)]),
            c => (c.GetProperty("top").GetBoolean(), c.GetProperty("bottom").GetBoolean()));
        (bool, bool, string[])[] wanted = [(true, true, ["AND_ArmorTop", "AND_ArmorBottom"]), (true, false, ["AND_ArmorTop"]), (false, true, ["AND_ArmorBottom"]), (false, false, ["AND_NipplePasties"])];
        List<(int[] Slots, bool Body, bool Top, bool Bottom, Armor Armor)> pieces =
        [
            .. SlotSets.SelectMany(slots => Bodies.SelectMany(body => wanted.Select(w => (slots, body, w.Item1, w.Item2, Piece($"P{_armors.Armors.Count}", slots, body, w.Item3))))),
        ];
        var (modlist, recipe) = Recipe();

        foreach (var (slots, body, top, bottom, armor) in pieces)
        {
            var given = Given(recipe, modlist, armor);
            dffma[Key(slots, body, given)].ShouldBe((top, bottom), $"{string.Join('+', slots)} body {body}: {string.Join('+', given)}");
        }
    }

    [Theory]
    [InlineData(new[] { 32 }, true, new[] { "Modesty", "NoModesty" })]
    [InlineData(new[] { 32, 52 }, true, new[] { "Modesty" })]
    [InlineData(new[] { 46 }, false, new[] { "NoModesty", "NoModestyBottom", "NoModestyAll" })]
    [InlineData(new[] { 52 }, false, new[] { "NoModesty", "NoModestyTop", "NoModestyAll" })]
    [InlineData(new[] { 36 }, false, new[] { "NoModestyTop", "NoModestyBottom", "NoModestyAll" })]
    public void OffersOnlyTheKeywordsChangingWhatAPieceCountsAsCoveringOnItsSlots(int[] slots, bool body, string[] offered)
    {
        var piece = Piece("Piece", slots, body);
        var modlist = new TestModlist(GameRelease.SkyrimSE, _skyrim, _andd, _dffma, _armors);
        var traits = BuiltPatchers.Open("outfit", modlist).Traits.Where(t => Dffma.Contains(t.Info.Name)).ToList();

        traits.Where(t => t.AppliesTo(modlist.Context(piece))).Select(t => t.Info.Name).ShouldBe(offered, ignoreOrder: true);
    }

    [Fact]
    public void BuildsOnModestyKeywordsAnEarlierLayerSetAndNeverContradictsThem()
    {
        var bikini = Piece("Bikini", [32], body: true, "AND_Bra", "AND_Thong");
        var (modlist, recipe) = Recipe();
        List<string> Holding(string keyword) =>
        [
            .. recipe.Suggest(
                EffectiveContext.Of(modlist.Context(bikini), [new Edit(bikini.FormKey, new AddKeyword(new KeywordForm(_dffma.Keywords.Single(k => k.EditorID == keyword).FormKey)))], modlist),
                RecipeAsks.Run()).Select(s => s.Trait["outfit:".Length..]),
        ];

        Holding("NoModesty").ShouldBeEmpty();
        Holding("Modesty").ShouldBe(["NoModestyAll"]);
    }

    [Fact]
    public void StillOffersAKeywordDoingNothingWhereThePieceHasIt()
    {
        var piece = Piece("Piece", [32], body: true);
        piece.Keywords!.Add(_dffma.Keywords.Single(k => k.EditorID == "NoModestyAll").ToLinkGetter());
        var modlist = new TestModlist(GameRelease.SkyrimSE, _skyrim, _andd, _dffma, _armors);

        BuiltPatchers.Open("outfit", modlist).Traits.Single(t => t.Info.Name == "NoModestyAll").AppliesTo(modlist.Context(piece)).ShouldBeTrue();
    }

    private static string Key(IEnumerable<int> slots, bool body, IEnumerable<string> keywords) =>
        $"{string.Join('+', slots.Order())}|{body}|{string.Join('+', keywords.Order(StringComparer.Ordinal))}";

    private static List<string> Given(IRecipe recipe, TestModlist modlist, Armor armor) =>
        [.. recipe.Suggest(modlist.Context(armor), RecipeAsks.Run()).Select(s => s.Trait["outfit:".Length..])];

    private (TestModlist Modlist, IRecipe Recipe) Recipe()
    {
        var modlist = new TestModlist(GameRelease.SkyrimSE, _skyrim, _andd, _dffma, _armors);
        return (modlist, BuiltPatchers.Open("outfit", modlist).Recipes.Single(r => r.Info.Name == "modesty"));
    }

    private Armor Piece(string editorId, int[] slots, bool body, params string[] tags)
    {
        var armor = _armors.Armors.AddNew(editorId);
        armor.BodyTemplate = new BodyTemplate { ArmorType = ArmorType.Clothing, FirstPersonFlags = (BipedObjectFlag)slots.Sum(s => 1u << (s - 30)) };
        armor.Keywords =
        [
            .. tags.Select(t => _andd.Keywords.Single(k => k.EditorID == t).ToLinkGetter()),
            .. body ? [_skyrim.Keywords.Single().ToLinkGetter()] : Array.Empty<IFormLinkGetter<IKeywordGetter>>(),
        ];
        return armor;
    }

    private static SkyrimMod Plugin(string name, params (uint Id, string EditorId)[] keywords)
    {
        var mod = new SkyrimMod(ModKey.FromFileName(name), SkyrimRelease.SkyrimSE);
        foreach (var (id, editorId) in keywords)
        {
            mod.Keywords.Add(new Keyword(new FormKey(mod.ModKey, id), SkyrimRelease.SkyrimSE) { EditorID = editorId });
        }
        return mod;
    }
}
