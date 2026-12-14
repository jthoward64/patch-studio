// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using Shouldly;

namespace PatchStudio.Patchers.Tests.ReBalancer;

public sealed class ReBalancerTests
{
    private readonly SkyrimMod _game = new(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
    private readonly SkyrimMod _mod = new(ModKey.FromFileName("Arms.esp"), SkyrimRelease.SkyrimSE);

    public ReBalancerTests()
    {
        foreach (var id in new[]
        {
            "WeapTypeDagger", "WeapTypeSword", "WeapMaterialIron", "WeapMaterialEbony", "WeapMaterialDaedric", "ArmorCuirass", "ArmorBoots", "ArmorLight",
            "ArmorMaterialSteel",
        })
        {
            _game.Keywords.AddNew(id);
        }
    }

    [Fact]
    public void SetsDamageFromTheWeaponsTypeRangeAndItsMaterialsPlaceInIt()
    {
        var dagger = Weapon("IronDagger", 9, "WeapTypeDagger", "WeapMaterialIron");
        var sword = Weapon("DaedricSword", 10, "WeapTypeSword", "WeapMaterialDaedric");
        // a material rule with else on skips the materials after it, so iron wins over ebony
        var mixed = Weapon("OddSword", 12, "WeapTypeSword", "WeapMaterialIron", "WeapMaterialEbony");

        var made = Edits([dagger, sword, mixed]);

        made.ShouldBe(
        [
            new Edit(dagger.FormKey, new SetField(RecordField.Damage, 4)),
            new Edit(sword.FormKey, new SetField(RecordField.Damage, 14)),
            new Edit(mixed.FormKey, new SetField(RecordField.Damage, 7)),
        ]);
    }

    [Fact]
    public void SetsArmorRatingFromTheSlotsRangeScaledByMaterialAndWeightRoundingHalvesToEven()
    {
        var cuirass = Armor("SteelCuirass", 25, "ArmorCuirass", "ArmorMaterialSteel");
        // 5 + 15 * 0.4 * 0.75 = 9.5
        var boots = Armor("SteelBoots", 5, "ArmorBoots", "ArmorMaterialSteel", "ArmorLight");

        Edits([cuirass, boots]).ShouldBe(
        [
            new Edit(cuirass.FormKey, new SetField(RecordField.ArmorRating, 32)),
            new Edit(boots.FormKey, new SetField(RecordField.ArmorRating, 10)),
        ]);
    }

    [Fact]
    public void AnItemMatchingOneRuleIsLeftAloneWhateverWasWorkedOutBeforeIt()
    {
        var sword = Weapon("IronSword", 20, "WeapTypeSword", "WeapMaterialIron");
        var material = Weapon("EbonyThing", 20, "WeapMaterialEbony");

        Edits([sword, material]).Select(e => e.Target).ShouldBe([sword.FormKey]);
    }

    [Fact]
    public void AOnePointChangeIsLeftUnlessTheUserAsksForIt()
    {
        var sword = Weapon("IronSword", 8, "WeapTypeSword", "WeapMaterialIron");

        Edits([sword]).ShouldBeEmpty();
        Edits([sword], new Dictionary<string, object> { ["ignore-one-point"] = false }).ShouldBe([new Edit(sword.FormKey, new SetField(RecordField.Damage, 7))]);
    }

    [Fact]
    public void LeavesTemplatedUnplayableUnnamedModellessAndTheGamesOwnItemsAlone()
    {
        var templated = Weapon("Templated", 20, "WeapTypeSword", "WeapMaterialIron");
        templated.Template.SetTo(templated.FormKey);
        var unplayable = Weapon("Unplayable", 20, "WeapTypeSword", "WeapMaterialIron");
        unplayable.MajorFlags |= Mutagen.Bethesda.Skyrim.Weapon.MajorFlag.NonPlayable;
        var unnamed = Weapon("Unnamed", 20, "WeapTypeSword", "WeapMaterialIron");
        unnamed.Name = null;
        var modelless = Weapon("Modelless", 20, "WeapTypeSword", "WeapMaterialIron");
        modelless.Model = null;
        var hidden = Armor("Hidden", 25, "ArmorCuirass", "ArmorMaterialSteel");
        hidden.MajorFlags |= Mutagen.Bethesda.Skyrim.Armor.MajorFlag.NonPlayable;
        var bare = Armor("Bare", 0, "ArmorCuirass", "ArmorMaterialSteel");
        var games = Weapon("GameSword", 20, _game, "WeapTypeSword", "WeapMaterialIron");

        Edits([templated, unplayable, unnamed, modelless, hidden, bare, games]).ShouldBeEmpty();
        Edits([games], new Dictionary<string, object> { ["ignore-game-items"] = false }).Select(e => e.Target).ShouldBe([games.FormKey]);
    }

    [Fact]
    public void OffersMatorsRulesAsATableOfConditionTextValueAndElse()
    {
        var recipe = Recipe();

        var rules = recipe.Settings.OfType<TableSetting>().Single();
        rules.Columns.Select(c => c.GetType().Name).ShouldBe(["ChoiceColumn", "TextColumn", "TextColumn", "ToggleColumn"]);
        rules.Default.Count.ShouldBe(66);
        rules.Default[0].Cells.ShouldBe(["keyword", "WeapTypeDagger", "4-11", "true"]);
        rules.Default[13].Cells.ShouldBe(["editor-id", "SkyforgeSteel", "0.57", "true"]);
        rules.Default[^1].Cells.ShouldBe(["keyword", "ArmorLight", "0.75", "true"]);
        recipe.Type.ShouldNotBeNull().Id.ShouldBe("rebalancer:rebalance");
    }

    private Weapon Weapon(string editorId, ushort damage, params string[] keywords) => Weapon(editorId, damage, _mod, keywords);

    private Weapon Weapon(string editorId, ushort damage, SkyrimMod mod, params string[] keywords)
    {
        var weapon = mod.Weapons.AddNew(editorId);
        weapon.Name = editorId;
        weapon.Model = new Model { File = $"Weapons\\{editorId}.nif" };
        weapon.BasicStats = new WeaponBasicStats { Damage = damage };
        weapon.Data = new WeaponData();
        weapon.Keywords = [.. keywords.Select(Keyword)];
        return weapon;
    }

    private Armor Armor(string editorId, float rating, params string[] keywords)
    {
        var armor = _mod.Armors.AddNew(editorId);
        armor.Name = editorId;
        armor.ArmorRating = rating;
        armor.Keywords = [.. keywords.Select(Keyword)];
        return armor;
    }

    private IFormLinkGetter<IKeywordGetter> Keyword(string editorId) => _game.Keywords.Single(k => k.EditorID == editorId).ToLink();

    private IRecipe Recipe() => BuiltPatchers.Open("rebalancer", new TestModlist(GameRelease.SkyrimSE, _game, _mod)).Recipes.Single();

    private List<Edit> Edits(IEnumerable<IMajorRecordGetter> records, Dictionary<string, object>? settings = null)
    {
        var modlist = new TestModlist(GameRelease.SkyrimSE, _game, _mod);
        var recipe = BuiltPatchers.Open("rebalancer", modlist).Recipes.Single();
        var ask = RecipeAsks.Run() with { Settings = settings ?? [] };
        return [.. records.SelectMany(r => recipe.Edits(modlist.Context(r), ask))];
    }
}
