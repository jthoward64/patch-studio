// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Avalonia.Threading;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Health;
using PatchStudio.Core.Patching;
using PatchStudio.Tests;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Health;
using PatchStudio.Views.Health;
using PatchStudio.Views.Inspection;

namespace PatchStudio.Screenshot.Tests;

public sealed class CompareScreenshots
{
    [Theory]
    [InlineData("light")]
    [InlineData("dark")]
    public Task AnUnmergedLeveledListSideBySide(string theme) => Headless.Run(async () =>
    {
        Shots.Folder();
        using var game = new SkyrimMo2();
        Weapon Add(string name)
        {
            var weapon = game.Master.Weapons.AddNew(name.Replace(" ", "", StringComparison.Ordinal));
            weapon.Name = name;
            return weapon;
        }
        var (sword, axe, bow, dagger) = (Add("Iron Sword"), Add("Dwarven Battleaxe"), Add("Long Bow"), Add("Iron Dagger"));
        var list = game.Master.LeveledItems.AddNew("LItemWeapons");
        list.Entries = [Entry(sword), Entry(dagger)];
        game.Mod("Heavy Armory").LeveledItems.GetOrAddAsOverride(list).Entries = [Entry(axe, 6), Entry(sword), Entry(dagger)];
        game.Mod("Immersive Weapons").LeveledItems.GetOrAddAsOverride(list).Entries = [Entry(sword), Entry(dagger), Entry(bow, 4)];
        game.Mod("Unleveled Loot").LeveledItems.GetOrAddAsOverride(list).Entries = [Entry(sword)];
        using var project = ProjectSetup.Open(game.Write(), kind: "LeveledItem");
        await Ui.Until(() => project.Records!.Rows.Count == 1, "the list").ConfigureAwait(true);
        var compare = project.Compare!;
        var window = new CompareWindow(compare) { RequestedThemeVariant = Shots.Theme(theme) };
        window.Show();
        await project.Records!.Compare.Execute(project.Records.Rows[0]).ToTask().ConfigureAwait(true);
        await Ui.Until(() => compare.Rows.Count > 0, "the versions", () => compare.Error ?? "").ConfigureAwait(true);
        Dispatcher.UIThread.RunJobs();
        Shots.Save(window, $"compare-{theme}");
        window.Close();
    });

    [Fact]
    public Task RulesListedUnderTheirReasons() => Headless.Run(async () =>
    {
        Shots.Folder();
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Plain");
        string[] lines = ["Keyword = VendorItemArmor|ActorTypeNPC|NONE|high", "Outfit = 0x800~Armory.esp|NONE|NONE|NONE|NONE|NONE|50", "Keywrd = Tagged|ActorTypeNPC"];
        game.Files("Rules", "Guards_DISTR.ini", string.Join('\n', lines));
        FrameworkLinesUnread unread = new("Spell Perk Item Distributor (SPID)", UnreadKind.Skipped,
        [
            new(UnreadKind.Skipped, "line cannot be parsed", [new("Guards_DISTR.ini", 1), new("Guards_DISTR.ini", 3)]), new(UnreadKind.Skipped, "form not found", [new("Guards_DISTR.ini", 2)]),
        ]);
        using var project = ProjectSetup.Open(game.Write(), patchers: [new FakePatcher("p", [], checks: [new FakeCheck("Rules", true, _ => new("Some rules are skipped.",
            [new(HealthLevel.Info, "FrameworkLinesUnread.Skipped", unread, [new FileSubject("Guards_DISTR.ini")])]))])]);
        var health = project.Health;
        await Ui.Until(() => health.Checks.Count == 1, "the check").ConfigureAwait(true);
        await health.Open.Execute(null).ToTask().ConfigureAwait(true);
        var window = new HealthWindow(health) { RequestedThemeVariant = Shots.Theme("light") };
        window.Show();
        health.List.Selected = health.List.Items.OfType<FindingItem>().Single();
        Dispatcher.UIThread.RunJobs();
        Shots.Save(window, "health-rules-light");
        window.Close();
    });

    private static LeveledItemEntry Entry(Weapon item, short level = 1) => new() { Data = new LeveledItemEntryData { Reference = item.ToLink<IItemGetter>(), Level = level, Count = 1 } };
}
