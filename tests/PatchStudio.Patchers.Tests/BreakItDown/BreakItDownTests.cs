// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using Shouldly;

namespace PatchStudio.Patchers.Tests.BreakItDown;

public sealed class BreakItDownTests
{
    private static readonly ModKey SkyrimKey = ModKey.FromFileName("Skyrim.esm");
    private static readonly FormKey Smelter = new(SkyrimKey, 0x0A5CCE);
    private static readonly FormKey TanningRack = new(SkyrimKey, 0x07866A);
    private static readonly FormKey LeatherStrips = new(SkyrimKey, 0x0800E4);
    private static readonly FormKey Leather = new(SkyrimKey, 0x0DB5D2);

    private readonly SkyrimMod _game = new(SkyrimKey, SkyrimRelease.SkyrimSE);
    private readonly SkyrimMod _mod = new(ModKey.FromFileName("Arms.esp"), SkyrimRelease.SkyrimSE);
    private readonly Keyword _forge;
    private readonly Keyword _skyforge;
    private readonly Keyword _wheel;

    public BreakItDownTests()
    {
        _forge = _game.Keywords.AddNew("CraftingSmithingForge");
        _skyforge = _game.Keywords.AddNew("CraftingSmithingSkyForge");
        _wheel = _game.Keywords.AddNew("CraftingSmithingSharpeningWheel");
        _game.MiscItems.Add(new MiscItem(LeatherStrips, SkyrimRelease.SkyrimSE) { EditorID = "LeatherStrips" });
        _game.MiscItems.Add(new MiscItem(Leather, SkyrimRelease.SkyrimSE) { EditorID = "Leather01" });
        foreach (var id in new[] { "IngotIron", "IngotSteel", "DaedraHeart", "DragonBone" })
        {
            _game.MiscItems.AddNew(id);
        }
    }

    [Fact]
    public void AnItemGivesBackOneLessOfItsMostUsedSmeltedMaterialTheLastOfThoseTiedAtTheSmelter()
    {
        var cuirass = Item("SteelCuirass");
        Recipe(cuirass, _forge, ("IngotSteel", 3), ("Leather01", 1), ("LeatherStrips", 2));
        var tied = Item("Tied");
        Recipe(tied, _skyforge, ("IngotIron", 3), ("IngotSteel", 3));
        var single = Item("Single");
        Recipe(single, _forge, ("IngotIron", 1));
        var sharpened = Item("Sharpened");
        Recipe(sharpened, _wheel, ("IngotIron", 4));

        var made = Run(cuirass, tied, single, sharpened);

        made.Keys.ShouldBe(["BreakdownSteelCuirass", "BreakdownTied"], ignoreOrder: true);
        made["BreakdownSteelCuirass"].ShouldBe(
        [
            new SetLink(RecordLink.WorkbenchKeyword, Smelter),
            new SetIngredient(cuirass.FormKey, 1),
            new SetLink(RecordLink.CreatedObject, Misc("IngotSteel")),
            new SetField(RecordField.CreatedObjectCount, 2),
            new AddCondition(new RecordCondition("GetItemCount", cuirass.FormKey, "GreaterThanOrEqualTo", 1)),
        ]);
        made["BreakdownTied"].OfType<SetLink>().Last().ShouldBe(new SetLink(RecordLink.CreatedObject, Misc("IngotSteel")));
    }

    [Fact]
    public void AnItemOfLeatherGivesLeatherOrStripsAtTheTanningRackAsAsked()
    {
        var boots = Item("Boots");
        Recipe(boots, _forge, ("Leather01", 2), ("LeatherStrips", 1));
        var band = Item("Band");
        Recipe(band, _forge, ("Leather01", 1));

        Gives(Run(boots, band)).ShouldBe(new Dictionary<string, (FormKey, FormKey, double)>
        {
            ["BreakdownBoots"] = (TanningRack, LeatherStrips, 4),
            ["BreakdownBand"] = (TanningRack, LeatherStrips, 2),
        });
        Gives(Run(Settings(("strips", "one-leather")), boots, band)).ShouldBe(new Dictionary<string, (FormKey, FormKey, double)>
        {
            ["BreakdownBoots"] = (TanningRack, Leather, 1),
            ["BreakdownBand"] = (TanningRack, LeatherStrips, 2),
        });
        Gives(Run(Settings(("strips", "never")), boots, band)).ShouldBe(new Dictionary<string, (FormKey, FormKey, double)>
        {
            ["BreakdownBoots"] = (TanningRack, Leather, 1),
        });
    }

    [Fact]
    public void DaedricChitinAndEnchantedItemsAreLeftUnlessAskedAndTheNameTakesThePrefixAndSuffix()
    {
        var daedric = Item("DaedricBoots");
        Recipe(daedric, _forge, ("IngotIron", 3), ("DaedraHeart", 1));
        var bone = Item("BoneBoots");
        Recipe(bone, _forge, ("DragonBone", 3));
        var enchanted = Item("FireBoots");
        enchanted.ObjectEffect.SetTo(new FormKey(SkyrimKey, 0x123));
        Recipe(enchanted, _forge, ("IngotIron", 3));

        Run(daedric, bone, enchanted).ShouldBeEmpty();
        Run(Settings(("daedric", true), ("chitin", true), ("enchanted", true), ("prefix", "BD_"), ("suffix", "_X")), daedric, bone, enchanted).Keys
            .ShouldBe(["BD_DaedricBoots_X", "BD_BoneBoots_X", "BD_FireBoots_X"], ignoreOrder: true);
    }

    [Fact]
    public void AnItemMadeInBatchesIsLeftAloneOrBrokenDownAWholeBatchAtATimeAsAsked()
    {
        var arrow = _mod.Ammunitions.AddNew("SteelArrow");
        Recipe(arrow, _forge, ("IngotSteel", 3));
        _mod.ConstructibleObjects.Single().CreatedObjectCount = 24;

        Run(arrow).ShouldBeEmpty();
        Run(Settings(("batches", "whole")), arrow)["BreakdownSteelArrow"].ShouldBe(
        [
            new SetLink(RecordLink.WorkbenchKeyword, Smelter),
            new SetIngredient(arrow.FormKey, 24),
            new SetLink(RecordLink.CreatedObject, Misc("IngotSteel")),
            new SetField(RecordField.CreatedObjectCount, 2),
            new AddCondition(new RecordCondition("GetItemCount", arrow.FormKey, "GreaterThanOrEqualTo", 24)),
        ]);
    }

    [Fact]
    public void WithCcorLoadedItsProtectionForEquippedAndFavoritedItemsComesUnlessAskedToBreakThemDown()
    {
        var update = new SkyrimMod(ModKey.FromFileName("Update.esm"), SkyrimRelease.SkyrimSE);
        var ccor = new SkyrimMod(ModKey.FromFileName("Complete Crafting Overhaul_Remastered.esp"), SkyrimRelease.SkyrimSE);
        var equipped = new GlobalShort(new FormKey(update.ModKey, 0xCC1118), SkyrimRelease.SkyrimSE) { EditorID = "PRUFEI_EquippedProtectedAmt" };
        var favorite = new GlobalShort(new FormKey(update.ModKey, 0xCC1117), SkyrimRelease.SkyrimSE) { EditorID = "PRUFEI_FavoriteProtectedAmt" };
        ccor.Globals.Add(equipped);
        ccor.Globals.Add(favorite);
        var cuirass = Item("SteelCuirass");
        Recipe(cuirass, _forge, ("IngotSteel", 3));

        var conditions = Run(new TestModlist(GameRelease.SkyrimSE, _game, update, ccor, _mod), Settings(), cuirass)["BreakdownSteelCuirass"].OfType<AddCondition>().Select(a => a.Condition);

        conditions.ShouldBe(
        [
            new RecordCondition("GetItemCount", cuirass.FormKey, "GreaterThanOrEqualTo", 1),
            new RecordCondition("GetEquipped", cuirass.FormKey, "EqualTo", 0, Or: true),
            new RecordCondition("GetItemCount", cuirass.FormKey, "GreaterThan", null, equipped.FormKey),
            new RecordCondition("GetItemCount", cuirass.FormKey, "EqualTo", 0, Or: true, RunOn: "Reference", Reference: new FormKey(update.ModKey, 0xCC1112)),
            new RecordCondition("GetItemCount", cuirass.FormKey, "GreaterThan", null, favorite.FormKey),
        ]);
        Run(new TestModlist(GameRelease.SkyrimSE, _game, update, ccor, _mod), Settings(("equipped", true)), cuirass)["BreakdownSteelCuirass"].OfType<AddCondition>().Count().ShouldBe(1);
    }

    private Armor Item(string editorId) => _mod.Armors.AddNew(editorId);

    private FormKey Misc(string editorId) => _game.MiscItems.Single(m => m.EditorID == editorId).FormKey;

    private void Recipe(IMajorRecordGetter item, Keyword bench, params (string Item, int Count)[] items)
    {
        var recipe = _mod.ConstructibleObjects.AddNew($"Recipe{item.EditorID}");
        recipe.CreatedObject.SetTo(item.FormKey);
        recipe.WorkbenchKeyword.SetTo(bench);
        recipe.Items = [.. items.Select(i => new ContainerEntry { Item = new ContainerItem { Item = new FormLink<IItemGetter>(Misc(i.Item)), Count = i.Count } })];
    }

    private static Dictionary<string, object> Settings(params (string Id, object Value)[] values) => values.ToDictionary(v => v.Id, v => v.Value);

    private static Dictionary<string, (FormKey Bench, FormKey Gives, double Count)> Gives(Dictionary<string, List<Change>> made) => made.ToDictionary(
        m => m.Key,
        m => (m.Value.OfType<SetLink>().First().Value!.Value, m.Value.OfType<SetLink>().Last().Value!.Value, m.Value.OfType<SetField>().Single().Value));

    private Dictionary<string, List<Change>> Run(params IMajorRecordGetter[] records) => Run(Settings(), records);

    private Dictionary<string, List<Change>> Run(Dictionary<string, object> settings, params IMajorRecordGetter[] records) =>
        Run(new TestModlist(GameRelease.SkyrimSE, _game, _mod), settings, records);

    // the changes on each record the run made, by its editor ID
    private static Dictionary<string, List<Change>> Run(TestModlist modlist, Dictionary<string, object> settings, params IMajorRecordGetter[] records)
    {
        var recipe = BuiltPatchers.Open("breakitdown", modlist).Recipes.Single();
        var maker = new Maker();
        var ask = new RecipeAsk(modlist, new HashSet<string>(), Running: true) { Settings = settings, Records = maker };
        var edits = records.SelectMany(r => recipe.Edits(modlist.Context(r), ask)).ToList();
        return maker.Made.ToDictionary(m => m.Key, m => edits.Where(e => e.Target == m.Value).Select(e => e.Change).ToList());
    }

    private sealed class Maker : IRecordMaker
    {
        public Dictionary<string, FormKey> Made { get; } = [];

        public FormKey Make(string recordType, string editorId)
        {
            recordType.ShouldBe("ConstructibleObject");
            return Made.TryGetValue(editorId, out var had) ? had : Made[editorId] = new FormKey(ModKey.FromFileName("PatchStudioProject.esp"), (uint)(0x800 + Made.Count));
        }
    }
}
