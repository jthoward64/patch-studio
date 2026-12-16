// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using Shouldly;

namespace PatchStudio.Patchers.Tests.ReEvaluator;

public sealed class ReEvaluatorTests
{
    private readonly SkyrimMod _game = new(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
    private readonly SkyrimMod _mod = new(ModKey.FromFileName("Arms.esp"), SkyrimRelease.SkyrimSE);
    private readonly SkyrimMod _later = new(ModKey.FromFileName("Later.esp"), SkyrimRelease.SkyrimSE);
    private readonly Keyword _forge;
    private readonly Keyword _wheel;
    private readonly Perk _advanced;

    public ReEvaluatorTests()
    {
        _forge = _game.Keywords.AddNew("CraftingSmithingForge");
        _wheel = _game.Keywords.AddNew("CraftingSmithingSharpeningWheel");
        _advanced = _game.Perks.AddNew("AdvancedArmors");
        foreach (var (id, value) in new[] { ("IngotSteel", 20u), ("IngotIron", 7u), ("Leather01", 10u) })
        {
            _game.MiscItems.AddNew(id).Value = value;
        }
    }

    [Fact]
    public void AnItemIsWorthItsIngredientsTimesTheFirstMaterialRuleThatMatchesRoundingHalvesToEven()
    {
        // 4 steel and 2 leather: 100, and steel's rule comes first
        var cuirass = Armor("SteelCuirass", 100);
        Recipe(_mod, cuirass, _forge, ("IngotSteel", 4), ("Leather01", 2));
        // 7 * 1.5 = 10.5
        var dagger = Armor("IronDagger", 3);
        Recipe(_mod, dagger, _forge, ("IngotIron", 1));
        // the perk's rule sits before iron's: 21 * 2
        var elven = Armor("ElvenCuirass", 3);
        Recipe(_mod, elven, _forge, ("IngotIron", 3)).Conditions.Add(new ConditionFloat { Data = new HasPerkConditionData { Perk = new FormLinkOrIndex<IPerkGetter>(new HasPerkConditionData(), _advanced.FormKey) } });

        Edits([cuirass, dagger, elven]).ShouldBe(
        [
            new Edit(cuirass.FormKey, new SetField(RecordField.Value, 150)),
            new Edit(dagger.FormKey, new SetField(RecordField.Value, 10)),
            new Edit(elven.FormKey, new SetField(RecordField.Value, 42)),
        ]);
    }

    [Fact]
    public void TheForgesRecipeLatestInTheLoadOrderCountsAndOtherBenchesDoNot()
    {
        var sword = Armor("Sword", 3);
        Recipe(_mod, sword, _forge, ("IngotIron", 1));
        Recipe(_later, sword, _forge, ("IngotIron", 10));
        var sharpened = Armor("Sharpened", 3);
        Recipe(_mod, sharpened, _wheel, ("IngotSteel", 1));

        Edits([sword, sharpened]).ShouldBe([new Edit(sword.FormKey, new SetField(RecordField.Value, 105))]);
    }

    [Fact]
    public void LeavesTheGamesOwnItemsAndThoseAlreadyWorthItUnlessAsked()
    {
        var games = _game.Armors.AddNew("GameCuirass");
        games.Value = 3;
        Recipe(_mod, games, _forge, ("IngotSteel", 1));
        var right = Armor("Right", 30);
        Recipe(_mod, right, _forge, ("IngotSteel", 1));

        Edits([games, right]).ShouldBeEmpty();
        Edits([games], new Dictionary<string, object> { ["ignore-game-items"] = false }).ShouldBe([new Edit(games.FormKey, new SetField(RecordField.Value, 30))]);
    }

    // the script reads no row without text, so one does not end the skip a matched else row starts
    [Fact]
    public void ARowWithoutTextIsLeftOutAsTheScriptLeavesItOut()
    {
        var cuirass = Armor("SteelCuirass", 1);
        Recipe(_mod, cuirass, _forge, ("IngotSteel", 1), ("IngotIron", 1));
        TableRow[] rules = [new(["item", "IngotSteel", "2", "true"]), new(["item", "", "1", "false"]), new(["item", "IngotIron", "10", "true"])];

        Edits([cuirass], new Dictionary<string, object> { ["rules"] = rules }).ShouldBe([new Edit(cuirass.FormKey, new SetField(RecordField.Value, 54))]);
    }

    [Fact]
    public void OffersMatorsRulesAsATableOfConditionTextMultiplierAndElse()
    {
        var recipe = Recipe();

        var rules = recipe.Settings.OfType<TableSetting>().Single();
        rules.Columns.Select(c => c.GetType().Name).ShouldBe(["ChoiceColumn", "TextColumn", "TextColumn", "ToggleColumn"]);
        rules.Default.Count.ShouldBe(16);
        rules.Default[0].Cells.ShouldBe(["item", "DaedraHeart", "2.5", "true"]);
        rules.Default[8].Cells.ShouldBe(["perk", "AdvancedArmors", "2.0", "true"]);
        recipe.Type.ShouldNotBeNull().Id.ShouldBe("reevaluator:reevaluate");
    }

    private Armor Armor(string editorId, uint value)
    {
        var armor = _mod.Armors.AddNew(editorId);
        armor.Value = value;
        return armor;
    }

    private ConstructibleObject Recipe(SkyrimMod mod, IMajorRecordGetter item, Keyword bench, params (string Item, int Count)[] items)
    {
        var recipe = mod.ConstructibleObjects.AddNew($"Recipe{item.EditorID}{mod.ModKey.Name}");
        recipe.CreatedObject.SetTo(item.FormKey);
        recipe.WorkbenchKeyword.SetTo(bench);
        recipe.Items = [.. items.Select(i => new ContainerEntry { Item = new ContainerItem { Item = _game.MiscItems.Single(m => m.EditorID == i.Item).ToLink<IItemGetter>(), Count = i.Count } })];
        return recipe;
    }

    private IRecipe Recipe() => BuiltPatchers.Open("reevaluator", new TestModlist(GameRelease.SkyrimSE, _game, _mod, _later)).Recipes.Single();

    private List<Edit> Edits(IEnumerable<IMajorRecordGetter> records, IReadOnlyDictionary<string, object>? settings = null)
    {
        var modlist = new TestModlist(GameRelease.SkyrimSE, _game, _mod, _later);
        var recipe = BuiltPatchers.Open("reevaluator", modlist).Recipes.Single();
        var ask = new RecipeAsk(modlist, new HashSet<string>(), Running: true) { Settings = settings ?? new Dictionary<string, object>() };
        return [.. records.SelectMany(r => recipe.Edits(modlist.Context(r), ask))];
    }
}
