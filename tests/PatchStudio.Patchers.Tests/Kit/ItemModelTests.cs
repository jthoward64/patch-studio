// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.Json;
using Mutagen.Bethesda;
using PatchStudio.Patchers.Kit;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Kit;

public sealed class ItemModelTests
{
    private static readonly JsonElement Pins = JsonElement.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Kit", "Data", "item-model-pins.json")));

    [Fact]
    public void TheTokenizerCutsTextIntoThePiecesHuggingFacesDoes()
    {
        var tokens = Pins.GetProperty("tokens").EnumerateObject().ToList();

        tokens.Count.ShouldBeGreaterThan(40);
        foreach (var text in tokens)
        {
            ItemModel.Shipped.Pieces.Ids(text.Name).ShouldBe([.. text.Value.EnumerateArray().Select(i => i.GetInt32())], text.Name);
        }
    }

    [Fact]
    public void EachOutputRatesAnItemAsTheTrainerDoes()
    {
        var pins = Pins.GetProperty("pins").EnumerateArray().ToList();

        pins.Select(p => p.GetProperty("model").GetString()).Distinct().Count().ShouldBe(3);
        foreach (var pin in pins)
        {
            var model = pin.GetProperty("model").GetString() switch
            {
                "food" => ItemModel.Shipped.Food,
                "misc" => ItemModel.Shipped.Misc,
                _ => ItemModel.Shipped.Vendor,
            };
            var likelihoods = model.Likelihoods(Inputs(pin));
            foreach (var expected in pin.GetProperty("probabilities").EnumerateObject())
            {
                likelihoods[expected.Name].ShouldBe(expected.Value.GetDouble(), 1e-5, $"{pin.GetProperty("name").GetString()} {expected.Name}");
            }
        }
    }

    [Fact]
    public void ANameWithNoKnownPieceHasNoVector()
    {
        ItemModel.Shipped.Names.Vector("").ShouldAllBe(v => v == 0);
        ItemModel.Shipped.Names.Vector("Ｆｕｌｌｗｉｄｔｈ").ShouldAllBe(v => v == 0);
        Math.Sqrt(ItemModel.Shipped.Names.Vector("Sweetroll").Sum(v => v * v)).ShouldBe(1, 1e-9);
    }

    [Theory]
    [InlineData("DLC1VampireBloodPotion02", "DLC 1 Vampire Blood Potion 02")]
    [InlineData("MS13HOLOTAPEFile", "MS 13 HOLOTAPE File")]
    [InlineData("AFT_MenuItem", "AFT Menu Item")]
    [InlineData(@"clutter\Food\Bread01A.nif", "clutter Food Bread 01 A nif")]
    public void AnEditorIdIsReadAsWordsSplitAtCaseAndDigits(string text, string words) => ItemWords.Of(text).ShouldBe(words);

    [Theory]
    [InlineData("Mutant Files #12 (Vol. 2)", @"Props\Postcard01.nif", "MMFile_012", "mutant|mutant files|props\\postcard01.nif|MMFile")]
    [InlineData("Sweetroll", @"Food\SweetRoll.nif", "FoodSweetroll", "sweetroll|sweetroll|food\\sweetroll.nif|FoodSweetr")]
    [InlineData("", "", "Gem", "|||Gem")]
    public void AnItemsSeriesIsFoundByItsNamesFirstWordsItsMeshAndItsEditorIdStem(string name, string mesh, string editorId, string keys) =>
        string.Join('|', ItemWords.SeriesKeys(name, mesh, editorId)).ShouldBe(keys);

    private static ItemInputs Inputs(JsonElement pin) => new(
        pin.GetProperty("game").GetString() == "Fallout4" ? GameCategory.Fallout4 : GameCategory.Skyrim,
        pin.GetProperty("type").GetString()!,
        pin.GetProperty("name").GetString()!,
        pin.GetProperty("editorId").GetString(),
        pin.GetProperty("mesh").GetString(),
        pin.GetProperty("preview").GetString(),
        [.. pin.GetProperty("effects").EnumerateArray().Select(e => e.GetString() is "?" ? null : e.GetString())],
        [.. pin.GetProperty("keywords").EnumerateArray().Select(k => k.GetString()!)],
        pin.GetProperty("value").GetDouble(),
        pin.GetProperty("weight").GetDouble(),
        pin.GetProperty("placed").GetInt32(),
        pin.GetProperty("quests").GetInt32(),
        [.. pin.GetProperty("series").EnumerateArray().Select(s => s.GetInt32())]);
}
