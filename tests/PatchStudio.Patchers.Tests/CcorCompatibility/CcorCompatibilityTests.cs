// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using Shouldly;

namespace PatchStudio.Patchers.Tests.CcorCompatibility;

public sealed class CcorCompatibilityTests
{
    private readonly SkyrimMod _game = new(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
    private readonly SkyrimMod _ccor = new(ModKey.FromFileName("Complete Crafting Overhaul_Remastered.esp"), SkyrimRelease.SkyrimSE);
    private readonly SkyrimMod _mod = new(ModKey.FromFileName("Arms.esp"), SkyrimRelease.SkyrimSE);

    public CcorCompatibilityTests()
    {
        foreach (var id in new[]
        {
            "CraftingSmithingForge", "CraftingSmithingSkyForge", "CraftingSmelter", "CraftingTanningRack", "ArmorCuirass", "ArmorHelmet", "ArmorHeavy", "ArmorLight",
            "ArmorMaterialSteel", "ArmorMaterialFalmer", "WeapTypeSword", "WeapMaterialDaedric",
            "DLC2WeaponMaterialNordic", "DLC2WeaponMaterialStalhrim",
        })
        {
            _game.Keywords.AddNew(id);
        }
        _game.MiscItems.AddNew("IngotIron").Name = "Iron Ingot";
        _game.MiscItems.AddNew("LeatherStrips").Name = "Leather Strips";
        foreach (var id in new[]
        {
            "CCO_MODSupported", "CCO_ArmorHeavyRecipes", "CCO_ArmorLightRecipes", "CCO_ArmorCuirassRecipes", "CCO_ArmorHelmetRecipes", "CCO_CategoryForgeStyle_Misc",
            "CCO_CategoryForgeStyle_Falmer", "CCO_CategoryForgeStyle_Daedra", "CCO_CategoryForgeMaterial_Steel", "CCO_CategoryForgeMaterial_Chitin", "CCO_CategoryForgeMaterial_Daedric",
            "CCO_LearningEnabled", "CCO_LearningRequiredtoSmith", "CCO_LearningFalmer", "CCO_WeapSwordRecipes", "CCO_OptionCraftDaedricOnlyAtNight",
            "CCO_CategoryForgeMaterialOR_Skyforge", "CCO_OptionBreakdownEquipmentatSmelter", "CCO_CategorySmelter_Iron", "CCO_MiscSuppliesRecipes",
            "CCO_CategoryTanRack_Leather", "CCO_VanillaRecipe", "CCO_CategoryForgeStyle_Nord", "CCO_CategoryForgeMaterial_Stalhrim",
        })
        {
            _ccor.Globals.Add(new GlobalShort(_ccor) { EditorID = id });
        }
    }

    [Fact]
    public void AForgedArmorTakesItsWeightPieceStyleAndMaterialGlobalsAndTheModSupportedOneEachPutFirstInTurn()
    {
        var cuirass = Armor("SteelCuirass", "Steel Cuirass", ArmorType.HeavyArmor, "ArmorCuirass", "ArmorHeavy", "ArmorMaterialSteel");
        var recipe = Recipe(cuirass, "CraftingSmithingForge");

        Added(recipe).ShouldBe(
        [
            ("CCO_ArmorHeavyRecipes", true), ("CCO_ArmorCuirassRecipes", true), ("CCO_CategoryForgeStyle_Misc", true), ("CCO_CategoryForgeMaterial_Steel", true),
            ("CCO_MODSupported", true),
        ]);
    }

    [Fact]
    public void AFalmerPieceAlsoTakesItsLearningGlobalsAtTheEndAndOnlyFalmersStyle()
    {
        var helmet = Armor("FalmerHelmet", "Falmer Helmet", ArmorType.LightArmor, "ArmorHelmet", "ArmorLight", "ArmorMaterialFalmer");

        Conditions(Recipe(helmet, "CraftingSmithingForge")).ShouldBe(
        [
            new RecordCondition("GetGlobalValue", Global("CCO_MODSupported"), "EqualTo", 1),
            new RecordCondition("GetGlobalValue", Global("CCO_CategoryForgeMaterial_Chitin"), "EqualTo", 1),
            new RecordCondition("GetGlobalValue", Global("CCO_CategoryForgeStyle_Falmer"), "EqualTo", 1),
            new RecordCondition("GetGlobalValue", Global("CCO_ArmorHelmetRecipes"), "EqualTo", 1),
            new RecordCondition("GetGlobalValue", Global("CCO_ArmorLightRecipes"), "EqualTo", 1),
            new RecordCondition("GetGlobalValue", Global("CCO_LearningEnabled"), "EqualTo", 0, Or: true),
            new RecordCondition("GetGlobalValue", Global("CCO_LearningFalmer"), "GreaterThanOrEqualTo", null, Global("CCO_LearningRequiredtoSmith")),
        ]);
    }

    [Fact]
    public void ADaedricSwordAtTheGamesSkyforgeIsMadeAtNightOnlyWhenAskedAndOnlyAtTheSkyforgeWhenAsked()
    {
        var sword = Weapon("DaedricSword", "Daedric Sword", "WeapTypeSword", "WeapMaterialDaedric");

        Added(Recipe(sword, "CraftingSmithingSkyForge")).ShouldBe(
        [
            ("CCO_WeapSwordRecipes", true), ("CCO_CategoryForgeStyle_Daedra", true), ("CCO_OptionCraftDaedricOnlyAtNight", false), ("GetCurrentTime", false),
            ("GetCurrentTime", false), ("CCO_CategoryForgeMaterial_Daedric", true), ("CCO_CategoryForgeMaterialOR_Skyforge", true), ("CCO_MODSupported", true),
        ]);
    }

    [Fact]
    public void DragonbornWeaponsTakeTheirMaterialsGlobalsByKeywordWhateverTheirNames()
    {
        Added(Recipe(Weapon("Fang", "Fang", "WeapTypeSword", "DLC2WeaponMaterialNordic"), "CraftingSmithingForge")).ShouldContain(("CCO_CategoryForgeStyle_Nord", true));
        Added(Recipe(Weapon("Rime", "Rime", "WeapTypeSword", "DLC2WeaponMaterialStalhrim"), "CraftingSmithingForge")).ShouldContain(("CCO_CategoryForgeMaterial_Stalhrim", true));
    }

    [Fact]
    public void AGlobalTheRecipeShowsAlreadyIsNotAddedAgainAndOneOfCcorsOwnTogglesKeepsTheModSupportedOneOff()
    {
        var cuirass = Armor("SteelCuirass", "Steel Cuirass", ArmorType.HeavyArmor, "ArmorCuirass", "ArmorHeavy", "ArmorMaterialSteel");
        var recipe = Recipe(cuirass, "CraftingSmithingForge");
        recipe.Conditions.Add(Condition("CCO_ArmorHeavyRecipes"));
        recipe.Conditions.Add(Condition("CCO_VanillaRecipe"));

        Added(recipe).ShouldBe([("CCO_ArmorCuirassRecipes", true), ("CCO_CategoryForgeStyle_Misc", true), ("CCO_CategoryForgeMaterial_Steel", true)]);
    }

    [Fact]
    public void TheSmelterAndTanningRackGiveTheirBreakdownOptionAndCategories()
    {
        var smelted = Recipe(Misc("IngotIron"), "CraftingSmelter", "BreakdownIronSword");
        var tanned = Recipe(Misc("LeatherStrips"), "CraftingTanningRack");

        Added(smelted).ShouldBe([("CCO_OptionBreakdownEquipmentatSmelter", true), ("CCO_CategorySmelter_Iron", true)]);
        Added(tanned).ShouldBe([("CCO_MiscSuppliesRecipes", true), ("CCO_CategoryTanRack_Leather", true), ("CCO_MODSupported", true)]);
    }

    [Fact]
    public void NothingIsAddedWithoutCcorOrToTheGamesOwnRecipes()
    {
        var cuirass = Armor("SteelCuirass", "Steel Cuirass", ArmorType.HeavyArmor, "ArmorCuirass");
        var recipe = Recipe(cuirass, "CraftingSmithingForge");
        var games = _game.ConstructibleObjects.AddNew("GameRecipe");
        games.CreatedObject.SetTo(cuirass);
        games.WorkbenchKeyword.SetTo(Keyword("CraftingSmithingForge"));

        Edits(recipe, new TestModlist(GameRelease.SkyrimSE, _game, _mod)).ShouldBeEmpty();
        Edits(games, new TestModlist(GameRelease.SkyrimSE, _game, _ccor, _mod)).ShouldBeEmpty();
    }

    private FormKey Keyword(string editorId) => _game.Keywords.Single(k => k.EditorID == editorId).FormKey;

    private FormKey Global(string editorId) => _ccor.Globals.Single(g => g.EditorID == editorId).FormKey;

    private MiscItem Misc(string editorId) => _game.MiscItems.Single(m => m.EditorID == editorId);

    private Armor Armor(string editorId, string name, ArmorType type, params string[] keywords)
    {
        var armor = _mod.Armors.AddNew(editorId);
        armor.Name = name;
        armor.BodyTemplate = new BodyTemplate { ArmorType = type };
        armor.Keywords = [.. keywords.Select(k => new FormLink<IKeywordGetter>(Keyword(k)))];
        return armor;
    }

    private Weapon Weapon(string editorId, string name, params string[] keywords)
    {
        var weapon = _mod.Weapons.AddNew(editorId);
        weapon.Name = name;
        weapon.Keywords = [.. keywords.Select(k => new FormLink<IKeywordGetter>(Keyword(k)))];
        return weapon;
    }

    private ConstructibleObject Recipe(IMajorRecordGetter item, string bench, string? editorId = null)
    {
        var recipe = _mod.ConstructibleObjects.AddNew(editorId ?? ("Recipe" + item.EditorID));
        recipe.CreatedObject.SetTo(item.FormKey);
        recipe.WorkbenchKeyword.SetTo(Keyword(bench));
        recipe.Items = [new ContainerEntry { Item = new ContainerItem { Item = new FormLink<IItemGetter>(Misc("IngotIron").FormKey), Count = 1 } }];
        return recipe;
    }

    private ConditionFloat Condition(string global)
    {
        var data = new GetGlobalValueConditionData();
        data.Global.Link.SetTo(Global(global));
        return new ConditionFloat { CompareOperator = CompareOperator.EqualTo, ComparisonValue = 1, Data = data };
    }

    // each condition added, by the global it tests or else its function, and whether it goes first
    private List<(string, bool)> Added(IMajorRecordGetter recipe) =>
        [.. Edits(recipe, new TestModlist(GameRelease.SkyrimSE, _game, _ccor, _mod)).Select(e => (AddCondition)e.Change)
            .Select(a => ((a.Condition.Parameter is { } p && _ccor.Globals.FirstOrDefault(g => g.FormKey == p) is { } g) ? g.EditorID! : a.Condition.Function, a.First))];

    // the conditions as the record ends with them, each added in turn
    private List<RecordCondition> Conditions(IMajorRecordGetter recipe)
    {
        List<RecordCondition> conditions = [];
        foreach (var added in Edits(recipe, new TestModlist(GameRelease.SkyrimSE, _game, _ccor, _mod)).Select(e => (AddCondition)e.Change))
        {
            conditions.Insert(added.First ? 0 : conditions.Count, added.Condition);
        }
        return conditions;
    }

    private static List<Edit> Edits(IMajorRecordGetter recipe, TestModlist modlist)
    {
        var made = BuiltPatchers.Open("ccorcompatibility", modlist).Recipes.Single();
        return [.. made.Edits(modlist.Context(recipe), new RecipeAsk(modlist, new HashSet<string>(), Running: true))];
    }
}
