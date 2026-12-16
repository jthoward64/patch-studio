// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Fis;

public sealed class FisRecipeTests
{
    private static readonly string[] Defined =
    [
        "Shotgun", "Ring", "Gloves", "Hat", "Helm", "FullHelm", "Torso", "Armor", "FullArmor", "FullOutfit", "Clothes", "PowerTorso",
        "PowerArmor", "SetCombat", "Mask",
    ];

    private readonly Fallout4Mod _mod = new(ModKey.FromFileName("Gear.esp"), Fallout4Release.Fallout4);

    [Fact]
    public void AWeaponIsSuggestedTheMostSpecificTagFisDefinesAndTakingItWritesTheTag()
    {
        var gun = Weapon("Double-Barrel Shotgun", "ma_DoubleBarrelShotgun");
        var modlist = Modlist();
        var session = BuiltPatchers.Open("fis", modlist);

        var suggestion = session.Recipes.ShouldHaveSingleItem().Suggest(modlist.Context(gun), RecipeAsk.Shown(modlist)).ShouldHaveSingleItem();

        suggestion.ShouldBe(new Suggestion("fis:Shotgun", "Has the ma_DoubleBarrelShotgun keyword"));
        session.Traits.Single(t => "fis:" + t.Info.Name == suggestion.Trait).Expand(modlist.Context(gun)).ShouldBe(
        [
            new Edit(gun.FormKey, new AddNameTag(NameTagPosition.Prefix, "[Shotgun]")),
        ]);
    }

    [Fact]
    public void ANameAlreadyCarryingTheTagTakenIsLeftAsItIs()
    {
        var gun = Weapon("[Shotgun] Double-Barrel Shotgun", "ma_DoubleBarrelShotgun");
        var modlist = Modlist();
        var session = BuiltPatchers.Open("fis", modlist);

        session.Traits.Single(t => t.Info.Name == "Shotgun").Expand(modlist.Context(gun)).ShouldBeEmpty();
    }

    [Theory]
    [InlineData(new[] { 51 }, 0, "Ring", "Takes slots 51")]
    [InlineData(new[] { 34, 35 }, 0, "Gloves", "Takes slots 34, 35")]
    [InlineData(new[] { 48, 49 }, 0, "Mask", "Takes slots 48, 49")]
    [InlineData(new[] { 30, 46 }, 0, "Hat", "Takes slots 30, 46, armor rating 0")]
    [InlineData(new[] { 30, 46 }, 5, "Helm", "Takes slots 30, 46, armor rating 5")]
    [InlineData(new[] { 30, 46, 47, 48, 49 }, 10, "FullHelm", "Takes slots 30, 46, 47, 48, 49, armor rating 10")]
    [InlineData(new[] { 41 }, 10, "Torso", "Takes slots 41, armor rating 10")]
    [InlineData(new[] { 42, 43 }, 10, "Armor", "Takes slots 42, 43, armor rating 10")]
    [InlineData(new[] { 33, 41, 42, 43, 44, 45 }, 50, "FullArmor", "Takes slots 33, 41, 42, 43, 44, 45, armor rating 50")]
    [InlineData(new[] { 33, 41, 42, 43, 44, 45 }, 0, "FullOutfit", "Takes slots 33, 41, 42, 43, 44, 45, armor rating 0")]
    [InlineData(new[] { 33, 36, 37, 38 }, 0, "Clothes", "Takes slots 33, 36, 37, 38")]
    public void ApparelIsSuggestedATagByTheSlotsItTakesAndItsArmorRating(int[] slots, int rating, string tag, string reason)
    {
        var item = Armor(slots, rating);

        Suggest(item).ShouldBe([new Suggestion("fis:" + tag, reason)]);
    }

    [Fact]
    public void PowerArmorAndArmorSetsAreSuggestedByTheirKeywordsBeforeTheirSlots()
    {
        var torso = Armor([41], 100, "ArmorTypePower");
        var combat = Armor([41], 10, "dn_armor_Combat");
        var modlist = Modlist();
        var recipe = BuiltPatchers.Open("fis", modlist).Recipes.Single();

        recipe.Type.ShouldNotBeNull().Id.ShouldBe(RecipeType.ItemSorting);
        recipe.RecordTypes.ShouldContain("LeveledItem");
        recipe.Suggest(modlist.Context(torso), RecipeAsk.Shown(modlist)).ShouldBe([new Suggestion("fis:PowerTorso", "Has the ArmorTypePower keyword")]);
        recipe.Suggest(modlist.Context(combat), RecipeAsk.Shown(modlist)).ShouldBe([new Suggestion("fis:SetCombat", "Has the dn_armor_Combat keyword")]);
    }

    [Fact]
    public void NothingIsSuggestedForATaggedNonPlayableDismissedOrBodyItem()
    {
        var tagged = Armor([51], 0);
        tagged.Name = "[Gloves] Ring";
        var hidden = Armor([51], 0);
        hidden.MajorFlags |= Mutagen.Bethesda.Fallout4.Armor.MajorFlag.NonPlayable;
        var dismissed = Armor([51], 0);
        var skin = Armor([32, 33], 0);
        var modlist = Modlist();
        var recipe = BuiltPatchers.Open("fis", modlist).Recipes.Single();

        recipe.Suggest(modlist.Context(tagged), RecipeAsk.Shown(modlist)).ShouldBeEmpty();
        recipe.Suggest(modlist.Context(hidden), RecipeAsk.Shown(modlist)).ShouldBeEmpty();
        recipe.Suggest(modlist.Context(dismissed), new RecipeAsk(modlist, new HashSet<string> { "fis:Ring" })).ShouldBeEmpty();
        recipe.Suggest(modlist.Context(skin), RecipeAsk.Shown(modlist)).ShouldBeEmpty();
    }

    [Fact]
    public void ANamedLeveledListTakesTheTagOfTheFirstItemItHandsOutThatHasOne()
    {
        var plain = Weapon("Plain Gun");
        var shotgun = Weapon("Double-Barrel Shotgun", "ma_DoubleBarrelShotgun");
        var inner = _mod.LeveledItems.AddNew("LL_Inner");
        inner.Entries = [Entry(shotgun)];
        var outer = _mod.LeveledItems.AddNew("LL_Unique");
        outer.OverrideName = "Kellogg's Shotgun";
        outer.Entries = [Entry(plain), Entry(inner)];
        var modlist = Modlist();
        var session = BuiltPatchers.Open("fis", modlist);
        var trait = session.Traits.Single(t => t.Info.Name == "Shotgun");

        session.Recipes.Single().Suggest(modlist.Context(outer), RecipeAsk.Shown(modlist)).ShouldBe([new Suggestion("fis:Shotgun", "Hands out Double-Barrel Shotgun")]);
        trait.AppliesTo(modlist.Context(inner)).ShouldBeFalse();
        trait.Expand(modlist.Context(outer)).ShouldBe(
        [
            new Edit(outer.FormKey, new AddNameTag(NameTagPosition.Prefix, "[Shotgun]")),
        ]);
    }

    [Fact]
    public void ANamedLeveledListTakesTheTagOfAnItemTheProjectsEditsHandOutThroughIt()
    {
        var plain = Weapon("Plain Gun");
        var shotgun = Weapon("Double-Barrel Shotgun", "ma_DoubleBarrelShotgun");
        var outer = _mod.LeveledItems.AddNew("LL_Unique");
        outer.OverrideName = "Kellogg's Shotgun";
        outer.Entries = [Entry(plain)];
        var modlist = Modlist();
        var session = BuiltPatchers.Open("fis", modlist);
        var edited = EffectiveContext.Of(modlist.Context(outer), [new Edit(outer.FormKey, new DistributeItem(shotgun.FormKey))], modlist);

        session.Recipes.Single().Suggest(edited, RecipeAsk.Shown(modlist)).ShouldBe([new Suggestion("fis:Shotgun", "Hands out Double-Barrel Shotgun")]);
    }

    [Fact]
    public void TheRecipeDeclaresOnlyTagsFisDefines() =>
        BuiltPatchers.Open("fis", Modlist()).Recipes.Single().Traits.ShouldBe(Defined.Select(t => "fis:" + t), ignoreOrder: true);

    private List<Suggestion> Suggest(Armor item)
    {
        var modlist = Modlist();
        return [.. BuiltPatchers.Open("fis", modlist).Recipes.Single().Suggest(modlist.Context(item), RecipeAsk.Shown(modlist))];
    }

    private Weapon Weapon(string name, params string[] keywords)
    {
        var weapon = _mod.Weapons.AddNew("Gun" + _mod.Weapons.Count);
        weapon.Name = name;
        weapon.Keywords = [.. keywords.Select(Keyword)];
        return weapon;
    }

    private static LeveledItemEntry Entry(IMajorRecordGetter item) =>
        new() { Data = new LeveledItemEntryData { Reference = new FormLink<IItemGetter>(item.FormKey), Level = 1, Count = 1 } };

    private Armor Armor(int[] slots, int rating, params string[] keywords)
    {
        var armor = _mod.Armors.AddNew("Gear" + _mod.Armors.Count);
        armor.Name = "Gear";
        armor.ArmorRating = (ushort)rating;
        armor.BipedBodyTemplate = new BipedBodyTemplate { FirstPersonFlags = (BipedObjectFlag)BipedSlotFlags.Of(slots) };
        armor.Keywords = [.. keywords.Select(Keyword)];
        return armor;
    }

    private IFormLinkGetter<IKeywordGetter> Keyword(string editorId) =>
        (_mod.Keywords.FirstOrDefault(k => k.EditorID == editorId) ?? _mod.Keywords.AddNew(editorId)).ToLink();

    private TestModlist Modlist()
    {
        var modlist = new TestModlist(GameRelease.Fallout4, _mod);
        modlist.Files["Interface/ItemSorter/FIS (FallUI Item Sorter).xml"] =
            $"""<TagConfiguration><tags iconLibraryFile="Lib.swf">{string.Concat(Defined.Select(t => $"""<tag keyword="{t}" icon="I.{t}" />"""))}</tags></TagConfiguration>""";
        return modlist;
    }
}
