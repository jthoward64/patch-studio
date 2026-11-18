// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda;
using PatchStudio.Contract.Edits;
using PatchStudio.Tests.Projects;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.ViewModels.Projects;
using PatchStudio.ViewModels.Traits;
using Shouldly;

namespace PatchStudio.Tests.Traits;

public sealed class RecordFieldsTests
{
    [Fact]
    public Task ShowsWhatTheSelectionHoldsAndSettingAFieldReplacesItsManualValueOnEachRecordAsOneStep() => Headless.Run(async () =>
    {
        using var game = Armory();
        using var project = await Opened(game).ConfigureAwait(true);
        var rows = project.Records!.Rows.ToArray();
        ProjectSetup.Select(project, rows);
        var record = project.Traits!.Record;
        var weight = record.Numbers.Single(n => n.Label == Resources.Strings.EditWeight);
        var damage = record.Numbers.Single(n => n.Label == Resources.Strings.EditDamage);
        await Ui.Until(() => record.HasSelection && weight.Mixed, "the differing weights to show as mixed").ConfigureAwait(true);
        (record.Name.Mixed, record.Name.Text, weight.Placeholder, damage.Applies).ShouldBe((true, "", Resources.Strings.TraitsMixed, false));

        record.Prefix.Text = "[X]";
        await record.Prefix.Commit.Execute().ToTask().ConfigureAwait(true);
        weight.Text = "12";
        await weight.Commit.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => weight is { Mixed: false, Text: "12" }, "the weight both now share").ConfigureAwait(true);
        weight.Text = "14";
        await weight.Commit.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => weight.Text == "14" && ManualWeights(project).All(w => w == 14), "the new weight in place of the old").ConfigureAwait(true);

        ManualWeights(project).Count.ShouldBe(2);
        project.Session!.Replay.Edits.Select(e => e.Edit.Change).OfType<AddNameTag>().Select(t => t.Text).ShouldBe(["[X]", "[X]"]);
        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => weight.Text == "12", "undo to bring back the earlier weight").ConfigureAwait(true);
        await record.Clear.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => project.Session!.Replay.Edits.Count == 0 && weight.Mixed, "the manual edits to be taken back").ConfigureAwait(true);
        rows.ShouldAllBe(r => r.Changes == null);
    });

    [Fact]
    public Task AWeightThatIsNotANumberIsRefusedAndKeptForCorrecting() => Headless.Run(async () =>
    {
        using var game = Armory();
        using var project = await Opened(game).ConfigureAwait(true);
        ProjectSetup.Select(project, project.Records!.Rows[0]);
        var record = project.Traits!.Record;
        var weight = record.Numbers.Single(n => n.Label == Resources.Strings.EditWeight);
        await Ui.Until(() => weight.Text == "30", "the plate's weight").ConfigureAwait(true);

        weight.Text = "heavy";
        await weight.Commit.Execute().ToTask().ConfigureAwait(true);

        record.Message.ShouldNotBeNull().ShouldContain(Resources.Strings.EditWeight);
        weight.Text.ShouldBe("heavy");
        project.Project.Actions.ShouldBeEmpty();
    });

    [Fact]
    public Task EmptyingAFieldTakesBackItsManualValue() => Headless.Run(async () =>
    {
        using var game = Armory();
        using var project = await Opened(game).ConfigureAwait(true);
        ProjectSetup.Select(project, project.Records!.Rows[0]);
        var name = project.Traits!.Record.Name;
        await Ui.Until(() => name.Text == "Plate Cuirass", "the plate's name").ConfigureAwait(true);
        name.Text = "Steel Plate";
        await name.Commit.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => project.Session!.Replay.Edits.Count == 1, "the new name").ConfigureAwait(true);

        name.Text = "";
        await name.Commit.Execute().ToTask().ConfigureAwait(true);

        await Ui.Until(() => name.Text == "Plate Cuirass", "the plugin's name back").ConfigureAwait(true);
        project.Session!.Replay.Edits.ShouldBeEmpty();
    });

    [Fact]
    public Task SlotsShowAsChipsThatFillRemoveAndAddOnEverySelectedArmor() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var armory = game.Mod("Armory");
        var plate = armory.Armors.AddNew("PlateCuirass");
        (plate.Name, plate.BodyTemplate) = ("Plate Cuirass", new BodyTemplate { FirstPersonFlags = BipedObjectFlag.Body });
        var helmet = armory.Armors.AddNew("IronHelmet");
        (helmet.Name, helmet.BodyTemplate) = ("Iron Helmet", new BodyTemplate { FirstPersonFlags = BipedObjectFlag.Head | BipedObjectFlag.Hair });
        using var project = await Opened(game).ConfigureAwait(true);
        ProjectSetup.Select(project, [.. project.Records!.Rows]);
        var slots = project.Traits!.Record.Slots;
        await Ui.Until(() => slots.Chips.Count == 3, "the three slots the armors hold").ConfigureAwait(true);
        slots.Chips.Select(c => (c.Slot, c.IsPartial)).ShouldBe([(30, true), (31, true), (32, true)]);
        slots.Chips[0].Label.ShouldBe("30 Head");

        await slots.Change.Execute(slots.Chips.Single(c => c.Slot == 32).Fill).ToTask().ConfigureAwait(true);
        await Ui.Until(() => slots.Chips.Any(c => c is { Slot: 32, IsPartial: false }), "body on both").ConfigureAwait(true);
        await slots.Change.Execute(new SlotChange(31, false)).ToTask().ConfigureAwait(true);
        await Ui.Until(() => slots.Chips.All(c => c.Slot != 31), "hair taken off").ConfigureAwait(true);
        slots.Adding = slots.Choices.Single(c => c.Slot == 52);
        await Ui.Until(() => slots.Chips.Any(c => c is { Slot: 52, IsPartial: false }), "slot 52 added to both").ConfigureAwait(true);

        project.Session!.Replay.Edits.Select(e => e.Edit.Change).Count(c => c is AddBipedSlot or RemoveBipedSlot).ShouldBe(4);
        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => slots.Chips.All(c => c.Slot != 52), "undo to take slot 52 back off").ConfigureAwait(true);
    });

    private static List<double> ManualWeights(ProjectViewModel project) =>
        [.. project.Session!.Replay.Edits.Select(e => e.Edit.Change).OfType<SetField>().Where(f => f.Field == RecordField.Weight).Select(f => f.Value)];

    private static SkyrimMo2 Armory()
    {
        var game = new SkyrimMo2();
        var armory = game.Mod("Armory");
        var plate = armory.Armors.AddNew("PlateCuirass");
        (plate.Name, plate.Weight) = ("Plate Cuirass", 30);
        var helmet = armory.Armors.AddNew("IronHelmet");
        (helmet.Name, helmet.Weight) = ("Iron Helmet", 5);
        return game;
    }

    private static async Task<ProjectViewModel> Opened(SkyrimMo2 game)
    {
        var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 2, "the armors to be listed").ConfigureAwait(true);
        return project;
    }
}
