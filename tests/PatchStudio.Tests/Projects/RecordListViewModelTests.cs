// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda;
using PatchStudio.Core.Projects;
using PatchStudio.ViewModels.Projects;
using Shouldly;

namespace PatchStudio.Tests.Projects;

public sealed class RecordListViewModelTests
{
    [Fact]
    public Task SearchPluginAndChangedOnlyEachNarrowTheList() => Headless.Run(async () =>
    {
        using var game = Armory(out var plate);
        using var project = ProjectSetup.Open(game.Write());
        var records = project.Records!;
        await Ui.Until(() => project.Session is not null && records.Rows.Count == 3, "the armors to be listed").ConfigureAwait(true);

        records.Search = "helmet";
        await Ui.Until(() => ProjectSetup.Listed(project).SequenceEqual(["Iron Helmet"]), "the search to match", () => string.Join(", ", ProjectSetup.Listed(project))).ConfigureAwait(true);
        records.Search = "";
        records.Plugin = records.Plugins.Single(p => p.Plugin?.FileName == "Wardrobe.esp");
        await Ui.Until(() => ProjectSetup.Listed(project).SequenceEqual(["Fur Boots"]), "the plugin filter", () => string.Join(", ", ProjectSetup.Listed(project))).ConfigureAwait(true);
        records.Plugin = records.Plugins[0];
        await project.Act.Execute([new ApplyTrait("vanilla:ArmorHeavy", [plate])]).ToTask().ConfigureAwait(true);
        records.ChangedOnly = true;

        await Ui.Until(() => ProjectSetup.Listed(project).SequenceEqual(["Plate Cuirass"]), "only the changed armor", () => string.Join(", ", ProjectSetup.Listed(project))).ConfigureAwait(true);
        records.Rows.Single().Changes.ShouldNotBeNull();
    });

    [Fact]
    public Task FlaggingRowsIsOneUndoStepAndTheFlagFilterShowsThem() => Headless.Run(async () =>
    {
        using var game = Armory(out _);
        using var project = ProjectSetup.Open(game.Write());
        var records = project.Records!;
        await Ui.Until(() => project.Session is not null && records.Rows.Count == 3, "the armors to be listed").ConfigureAwait(true);
        RecordRowViewModel[] done = [.. records.Rows.Where(r => r.Name != "Fur Boots")];
        ProjectSetup.Select(project, done);

        records.Flag(FlagKind.Done, records.ActedOn(null));
        await Ui.Until(() => done.All(r => r.Flag == FlagKind.Done), "the rows to show their flag").ConfigureAwait(true);

        project.Project.Actions.ShouldHaveSingleItem().ShouldBeOfType<SetFlag>().Records.ShouldBe([.. done.Select(r => r.Record.FormKey)], ignoreOrder: true);
        records.FlagChoices.Single(c => c.Flag == FlagKind.Done).IsChecked = true;
        await Ui.Until(() => ProjectSetup.Listed(project).Order().SequenceEqual(["Iron Helmet", "Plate Cuirass"]), "the flag filter", () => string.Join(", ", ProjectSetup.Listed(project))).ConfigureAwait(true);
        records.FlagSummary.ShouldNotBe(Resources.Strings.RecordsAnyFlag);

        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => records.Rows.Count == 0, "undone flags to fall out of the flag filter").ConfigureAwait(true);
        project.Project.Actions.ShouldBeEmpty();
    });

    [Fact]
    public Task RowsShowSlotsAsTheProjectLeavesThemAndFollowItsChanges() => Headless.Run(async () =>
    {
        using var game = Armory(out var plate);
        using var project = ProjectSetup.Open(game.Write());
        var records = project.Records!;
        await Ui.Until(() => project.Session is not null && records.Rows.Count == 3, "the armors to be listed").ConfigureAwait(true);
        var row = records.Rows.Single(r => r.Record.FormKey == plate);
        await Ui.Until(() => row.BipedSlots?.SetEquals([32]) ?? false, "the plugin's slots").ConfigureAwait(true);

        await project.Act.Execute([new AddManualEdit(new Contract.Edits.AddBipedSlot(plate, 52))]).ToTask().ConfigureAwait(true);
        await Ui.Until(() => row.BipedSlots?.SetEquals([32, 52]) ?? false, "the added slot", () => string.Join(", ", row.BipedSlots ?? new HashSet<int>())).ConfigureAwait(true);
        row.Slots.ShouldBe("32, 52");
        row.SlotNames!.Split(Environment.NewLine).ShouldBe(["32 Body", "52 Pelvis, under (panties)"]);
        records.Rows.Single(r => r.Name == "Iron Helmet").Slots.ShouldBeNull();
        records.ShowsSlots.ShouldBeTrue();

        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => row.BipedSlots?.SetEquals([32]) ?? false, "the slot undone", () => string.Join(", ", row.BipedSlots ?? new HashSet<int>())).ConfigureAwait(true);
        records.Kind = records.Kinds.Single(k => k.Name == "Weapon");
        records.ShowsSlots.ShouldBeFalse();
    });

    // two armors in one plugin and one in another; the cuirass takes slot 32
    private static SkyrimMo2 Armory(out Mutagen.Bethesda.Plugins.FormKey plate)
    {
        var game = new SkyrimMo2("ArmorHeavy");
        var armory = game.Mod("Armory");
        var cuirass = armory.Armors.AddNew("PlateCuirass");
        cuirass.Name = "Plate Cuirass";
        cuirass.BodyTemplate = new Mutagen.Bethesda.Skyrim.BodyTemplate { FirstPersonFlags = (Mutagen.Bethesda.Skyrim.BipedObjectFlag)Contract.BipedSlotFlags.Of([32]) };
        armory.Armors.AddNew("IronHelmet").Name = "Iron Helmet";
        game.Mod("Wardrobe").Armors.AddNew("FurBoots").Name = "Fur Boots";
        plate = cuirass.FormKey;
        return game;
    }
}
