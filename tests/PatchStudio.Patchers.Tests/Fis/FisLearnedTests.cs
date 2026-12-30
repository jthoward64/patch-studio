// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Fis;

public sealed class FisLearnedTests
{
    private static readonly string[] Defined = ["Device", "Steak", "Meat", "Food", "Collectible", "NoteMisc", "Note", "Trash", "Clutter"];

    private readonly Fallout4Mod _mod = new(ModKey.FromFileName("Wastes.esp"), Fallout4Release.Fallout4);

    [Fact]
    public void AMenuItemIsSuggestedTheDeviceTag()
    {
        var menu = Food("AFT: Setup Camp", 0, 0);

        Suggest(menu).ShouldBe([new Suggestion("fis:Device", "A menu item: no value, weight or keywords")]);
    }

    [Fact]
    public void FoodIsSuggestedTheKindTheItemModelIsSureOfAndNothingWhereItIsLessSure()
    {
        var steak = Food("Grilled Radstag Steak", 20, 0.1f, "ObjectTypeFood");
        var odd = Food("Strange Mixture", 5, 0.5f, "ObjectTypeChem");

        Suggest(steak).ShouldHaveSingleItem().Trait.ShouldBe("fis:Steak");
        Suggest(odd).ShouldBeEmpty();
    }

    [Fact]
    public void AMiscItemIsReadWithTheOtherItemsOfItsPluginThatShareItsNameMeshOrEditorId()
    {
        var medallions = Enumerable.Range(1, 6).Select(i => Misc("Nuka-World Park Medallion", $"NW_Medallion0{i}", @"Props\Medallion.nif", 1)).ToList();
        var alone = new Fallout4Mod(ModKey.FromFileName("One.esp"), Fallout4Release.Fallout4);
        var single = alone.MiscItems.AddNew("NW_Medallion01");
        single.Name = "Nuka-World Park Medallion";
        single.Model = new Model { File = @"Props\Medallion.nif" };
        single.Value = 1;
        var modlist = Modlist(alone);
        var recipe = BuiltPatchers.Open("fis", modlist).Recipes.Single();

        var series = recipe.Suggest(modlist.Context(medallions[0]), RecipeAsk.Shown(modlist)).ShouldHaveSingleItem();
        series.Trait.ShouldBe("fis:Collectible");
        series.Reason.ShouldEndWith("likely, based on similar items");
        new ItemSeries(modlist).Of(modlist.Context(medallions[0])).ShouldBe([5, 5, 5, 5]);
        new ItemSeries(modlist).Of(modlist.Context(single)).ShouldBe([0, 0, 0, 0]);
        recipe.Suggest(modlist.Context(single), RecipeAsk.Shown(modlist)).ShouldBeEmpty();
    }

    [Fact]
    public void NothingIsLearnedForScrapALooseModOrWithPatchStudiosOwnRulesOff()
    {
        var steak = Food("Grilled Radstag Steak", 20, 0.1f, "ObjectTypeFood");
        var medallions = Enumerable.Range(1, 6).Select(i => Misc("Nuka-World Park Medallion", $"NW_Medallion0{i}", @"Props\Medallion.nif", 1)).ToList();
        medallions[0].Components = [new MiscItemComponent { Count = 1 }];
        medallions[1].Keywords = [Keyword("ObjectTypeLooseMod")];
        var modlist = Modlist();
        var recipe = BuiltPatchers.Open("fis", modlist).Recipes.Single();

        recipe.Suggest(modlist.Context(medallions[2]), RecipeAsk.Shown(modlist)).ShouldHaveSingleItem().Trait.ShouldBe("fis:Collectible");
        recipe.Suggest(modlist.Context(medallions[0]), RecipeAsk.Shown(modlist)).ShouldBeEmpty();
        recipe.Suggest(modlist.Context(medallions[1]), RecipeAsk.Shown(modlist)).ShouldBeEmpty();
        recipe.Suggest(modlist.Context(steak), RecipeAsk.Shown(modlist) with { Settings = new Dictionary<string, object> { ["own-rules"] = false } })
            .ShouldBeEmpty();
    }

    private List<Suggestion> Suggest(IMajorRecordGetter item)
    {
        var modlist = Modlist();
        return [.. BuiltPatchers.Open("fis", modlist).Recipes.Single().Suggest(modlist.Context(item), RecipeAsk.Shown(modlist))];
    }

    private Ingestible Food(string name, uint value, float weight, params string[] keywords)
    {
        var food = _mod.Ingestibles.AddNew("Food" + _mod.Ingestibles.Count);
        food.Name = name;
        food.Value = value;
        food.Weight = weight;
        food.Keywords = keywords.Length == 0 ? null : [.. keywords.Select(Keyword)];
        return food;
    }

    private MiscItem Misc(string name, string editorId, string mesh, int value = 0)
    {
        var misc = _mod.MiscItems.AddNew(editorId);
        misc.Name = name;
        misc.Model = new Model { File = mesh };
        misc.Value = value;
        return misc;
    }

    private IFormLinkGetter<IKeywordGetter> Keyword(string editorId) =>
        (_mod.Keywords.FirstOrDefault(k => k.EditorID == editorId) ?? _mod.Keywords.AddNew(editorId)).ToLink();

    private TestModlist Modlist(params Fallout4Mod[] more)
    {
        var modlist = new TestModlist(GameRelease.Fallout4, [_mod, .. more]);
        modlist.Files["Interface/ItemSorter/FIS (FallUI Item Sorter).xml"] =
            $"""<TagConfiguration><tags iconLibraryFile="Lib.swf">{string.Concat(Defined.Select(t => $"""<tag keyword="{t}" icon="I.{t}" />"""))}</tags></TagConfiguration>""";
        return modlist;
    }
}
