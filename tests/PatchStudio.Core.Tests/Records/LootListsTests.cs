// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records.Placement;
using Shouldly;
using static PatchStudio.Core.Tests.Records.SetArmors;

namespace PatchStudio.Core.Tests.Records;

public sealed class LootListsTests
{
    [Fact]
    public void TheBroadListsOfATypeAreThoseHoldingListsOfItNotItsItemsTheMostFedByOtherPluginsFirst()
    {
        using var tree = new TempTree();
        var armory = new SkyrimMod(ModKey.FromFileName("Armory.esp"), SkyrimRelease.SkyrimSE);
        var sword = armory.Weapons.AddNew("IronSword");
        var cuirass = armory.Armors.AddNew("IronCuirass");
        var swords = List(armory, "LItemWeaponSwordIron", sword);
        var cuirasses = List(armory, "LItemArmorCuirassIron", cuirass);
        var bandit = List(armory, "LootBanditWeapon", swords);
        var chest = List(armory, "LootChestWeapon", swords);
        List(armory, "LootBanditArmor", cuirasses);
        List(armory, "QATestLootWeapon", swords);
        var axes = new SkyrimMod(ModKey.FromFileName("Axes.esp"), SkyrimRelease.SkyrimSE);
        var axeList = List(axes, "LItemAxes", axes.Weapons.AddNew("BoneAxe"));
        var bows = new SkyrimMod(ModKey.FromFileName("Bows.esp"), SkyrimRelease.SkyrimSE);
        var bowList = List(bows, "LItemBows", bows.Weapons.AddNew("BoneBow"));
        var banditWon = bows.LeveledItems.GetOrAddAsOverride(bandit);
        banditWon.Entries = [.. bandit.Entries!.Select(e => e.DeepCopy()), Entry(axeList), Entry(bowList)];
        var chestWon = bows.LeveledItems.GetOrAddAsOverride(chest);
        chestWon.Entries = [.. chest.Entries!.Select(e => e.DeepCopy()), Entry(bowList)];
        var records = Load(tree, armory, axes, bows);

        LootLists.Of(records, records.Kind("Weapon")).ShouldBe(
        [
            new LootList(bandit.FormKey, "LootBanditWeapon", 2),
            new LootList(chest.FormKey, "LootChestWeapon", 1),
        ]);
    }

    [Fact]
    public void TheItemsGoInOneListOfTheProjectsOwnNamedForTheirSharedWordsAddedToEachLootListTickedAtTheLevelGiven()
    {
        using var tree = new TempTree();
        var armory = new SkyrimMod(ModKey.FromFileName("Armory.esp"), SkyrimRelease.SkyrimSE);
        var sword = armory.Weapons.AddNew("DLC2NordicSword");
        var axe = armory.Weapons.AddNew("DLC2NordicWarAxe");
        var bandit = List(armory, "LootBanditWeapon", List(armory, "LItemWeaponSwordIron", armory.Weapons.AddNew("IronSword")));
        var chest = List(armory, "LootChestWeapon");
        var session = new ProjectSession(Data(tree, armory), Project.Of([]), tree.Path("project"), []);

        var name = LootSubList.Name(["DLC2NordicSword", "DLC2NordicWarAxe"]);
        var (made, actions) = LootSubList.Plan(session.Project, session.Modlist.Release, name, [sword.FormKey, axe.FormKey], [bandit.FormKey, chest.FormKey], 12);
        session.Do(actions).Problems.ShouldBeEmpty();
        session.ExportAs(ExportFormat.Plugin, tree.Path("out"), "Out").Problems.ShouldBeEmpty();

        (name, LootSubList.Name(["IronSword", "BoneBow"])).ShouldBe(("LItemDLC2Nordic", "LItemIronSword"));
        session.Created.ShouldBe([made]);
        using var patch = SkyrimMod.CreateFromBinaryOverlay(tree.Path("out/Out.esp"), SkyrimRelease.SkyrimSE);
        var lists = patch.LeveledItems.ToDictionary(l => l.FormKey, l => l.Entries!.Select(e => (e.Data!.Reference.FormKey, e.Data.Level)).ToList());
        var written = patch.LeveledItems.Single(l => l.EditorID == "LItemDLC2Nordic").FormKey;
        lists[written].ShouldBe([(sword.FormKey, (short)1), (axe.FormKey, (short)1)], ignoreOrder: true);
        lists[bandit.FormKey].ShouldContain((written, (short)12));
        lists[bandit.FormKey].Count.ShouldBe(2);
        lists[chest.FormKey].ShouldBe([(written, 12)]);
    }

    private static LeveledItem List(SkyrimMod mod, string editorId, params IMajorRecordGetter[] entries)
    {
        var list = mod.LeveledItems.AddNew(editorId);
        list.Entries = [.. entries.Select(Entry)];
        return list;
    }

    private static LeveledItemEntry Entry(IMajorRecordGetter item) =>
        new() { Data = new LeveledItemEntryData { Reference = new FormLink<IItemGetter>(item.FormKey), Level = 1, Count = 1 } };
}
