// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;
using PatchStudio.Resources;
using PatchStudio.Views.Projects;
using Shouldly;

namespace PatchStudio.Tests.Projects;

public sealed class AddToLootListsTests
{
    [Fact]
    public Task SelectedWeaponsGoInOneNewListAddedAtTheLevelGivenToTheLootListsTickedOfThoseMostFedByModsInOneUndoStep() => Headless.Run(async () =>
    {
        using var errors = Views.BindingErrors.Capture();
        using var game = new SkyrimMo2();
        var goods = game.Mod("Goods");
        var sword = goods.Weapons.AddNew("NordicSword");
        var axe = goods.Weapons.AddNew("NordicWarAxe");
        var irons = List(goods, "LItemWeaponSwordIron", goods.Weapons.AddNew("IronSword"));
        var bandit = List(goods, "LootBanditWeapon", irons);
        var chest = List(goods, "LootChestWeapon", irons);
        var bows = game.Mod("Bows");
        var bowList = List(bows, "LItemBows", bows.Weapons.AddNew("BoneBow"));
        var banditWon = bows.LeveledItems.GetOrAddAsOverride(bandit);
        banditWon.Entries = [.. bandit.Entries!.Select(e => e.DeepCopy()), Entry(bowList)];
        using var project = ProjectSetup.Open(game.Write(), kind: "Weapon");
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 4, "the weapons to be listed").ConfigureAwait(true);
        var rows = project.Records!.Rows.Where(r => r.Record.FormKey == sword.FormKey || r.Record.FormKey == axe.FormKey).ToList();
        project.Records.ActsOnItems(rows[0]).ShouldBeTrue();
        using var handler = project.AskAddToLootLists.RegisterHandler(async context =>
        {
            var asked = context.Input;
            var window = new AddToLootListsWindow(asked);
            window.Show();
            await Ui.Until(() => window.GetVisualDescendants().OfType<CheckBox>().Count() == 2, "the loot lists on screen").ConfigureAwait(true);
            window.Close();

            asked.EditorId.ShouldBe("LItemNordic");
            asked.Lists.Select(l => (l.Label, l.Mods)).ShouldBe([("LootBanditWeapon", 1), ("LootChestWeapon", 0)]);
            asked.CanCreate.ShouldBeFalse();
            asked.Lists[0].Tick = true;
            asked.CanCreate.ShouldBeTrue();
            asked.EditorId = "LItemBows";
            (asked.Problem, asked.CanCreate).ShouldBe((Strings.NewRecordEditorIdTaken, false));
            asked.EditorId = "LItemNordicWeapons";
            asked.Level = "0";
            asked.Problem.ShouldBe(Formats.Format(Formats.DistributeBadNumber, Strings.DistributeLevel, short.MaxValue));
            asked.Level = "10";
            (asked.Problem, asked.CanCreate).ShouldBe((null, true));
            context.SetOutput(true);
        });

        await project.AddToLootLists.Execute(rows).ToTask().ConfigureAwait(true);
        await Ui.Until(() => project.Session!.Active!.Created.Count == 1, "the new list made").ConfigureAwait(true);

        var made = project.Session!.Active!.Created.Single();
        made.EditorId.ShouldBe("LItemNordicWeapons");
        Items(project, made.Record).ShouldBe([(sword.FormKey, (short)1), (axe.FormKey, (short)1)], ignoreOrder: true);
        Items(project, bandit.FormKey).ShouldBe([(made.Record, (short)10)]);
        Items(project, chest.FormKey).ShouldBeEmpty();
        project.Records.Kind!.Name.ShouldBe("Weapon");
        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => project.Session!.Active!.Created.Count == 0, "undo to take the list away").ConfigureAwait(true);
        Items(project, bandit.FormKey).ShouldBeEmpty();
        errors.Logged.ShouldBeEmpty();
    });

    private static IEnumerable<(FormKey, short)> Items(ViewModels.Projects.ProjectViewModel project, FormKey list) =>
        project.Session!.Replay.Edits.Where(e => e.Edit.Target == list).Select(e => e.Edit.Change).OfType<DistributeItem>().Select(d => (d.Item, d.Level));

    private static LeveledItem List(SkyrimMod mod, string editorId, params IMajorRecordGetter[] entries)
    {
        var list = mod.LeveledItems.AddNew(editorId);
        list.Entries = [.. entries.Select(Entry)];
        return list;
    }

    private static LeveledItemEntry Entry(IMajorRecordGetter item) =>
        new() { Data = new LeveledItemEntryData { Reference = new FormLink<IItemGetter>(item.FormKey), Level = 1, Count = 1 } };
}
