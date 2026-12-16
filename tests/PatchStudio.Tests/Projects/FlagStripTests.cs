// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using PatchStudio.Core.Projects;
using PatchStudio.ViewModels.Projects;
using Shouldly;
using static PatchStudio.Tests.Traits.ArmoryProject;

namespace PatchStudio.Tests.Projects;

/// <summary>The flag buttons above a Traits tab, setting one flag on the tab's records.</summary>
public sealed class FlagStripTests
{
    [Fact]
    public Task AFlagChosenSetsItOnEveryRecordShownReplacingAnotherAndUnchoosingItClearsThem() => Headless.Run(async () =>
    {
        using var game = Game();
        using var project = await Opened(game).ConfigureAwait(true);
        var (plate, helmet) = (Row(project, "Plate Cuirass"), Row(project, "Iron Helmet"));
        var strip = project.SelectionTraits!.Document.Flags;
        ProjectSetup.Select(project, plate, helmet);
        await Ui.Until(() => strip.HasRecords, "the strip for the two records").ConfigureAwait(true);
        strip.Choices.ShouldAllBe(c => !c.IsChosen && !c.IsPartial);

        await project.Act.Execute([new SetFlag(FlagKind.Suspect, [helmet.Record.FormKey])]).ToTask().ConfigureAwait(true);
        await Ui.Until(() => Choice(strip, FlagKind.Suspect).IsPartial, "Suspect as some of them").ConfigureAwait(true);
        Choice(strip, FlagKind.Suspect).IsChosen.ShouldBeFalse();

        Choice(strip, FlagKind.Done).IsChosen = true;
        await Ui.Until(() => Choice(strip, FlagKind.Done).IsChosen, "Done as all of them").ConfigureAwait(true);
        Flags(project, plate, helmet).ShouldBe([FlagKind.Done, FlagKind.Done]);
        Choice(strip, FlagKind.Suspect).IsPartial.ShouldBeFalse();
        plate.Flag.ShouldBe(FlagKind.Done);

        Choice(strip, FlagKind.Done).IsChosen = false;
        await Ui.Until(() => !Choice(strip, FlagKind.Done).IsChosen, "no flag").ConfigureAwait(true);
        Flags(project, plate, helmet).ShouldBe([FlagKind.None, FlagKind.None]);

        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => Choice(strip, FlagKind.Done).IsChosen, "the flag back in one undo step").ConfigureAwait(true);
        Flags(project, plate, helmet).ShouldBe([FlagKind.Done, FlagKind.Done]);
    });

    [Fact]
    public Task AKeptTabFlagsItsOwnRecordAndShowsItsFlagAsTheSelectionMoves() => Headless.Run(async () =>
    {
        using var game = Game();
        using var project = await Opened(game).ConfigureAwait(true);
        var (plate, helmet) = (Row(project, "Plate Cuirass"), Row(project, "Iron Helmet"));
        ProjectSetup.Select(project, plate);
        await project.Records!.KeepTraits.Execute(plate).ToTask().ConfigureAwait(true);
        await Ui.Until(() => project.Kept.Count == 1, "the kept tab").ConfigureAwait(true);
        var kept = project.Kept[0].Document.Flags;
        await Ui.Until(() => kept.HasRecords, "the kept strip").ConfigureAwait(true);
        ProjectSetup.Select(project, helmet);

        Choice(kept, FlagKind.Important).IsChosen = true;

        await Ui.Until(() => Choice(kept, FlagKind.Important).IsChosen, "the kept plate flagged").ConfigureAwait(true);
        Flags(project, plate, helmet).ShouldBe([FlagKind.Important, FlagKind.None]);
        var live = project.SelectionTraits!.Document.Flags;
        await Ui.Until(() => live.HasRecords, "the helmet's strip").ConfigureAwait(true);
        Choice(live, FlagKind.Important).IsChosen.ShouldBeFalse();
    });

    [Fact]
    public Task WithNoRecordsShownTheStripIsHiddenAndChoosingDoesNothing() => Headless.Run(async () =>
    {
        using var game = Game();
        using var project = await Opened(game).ConfigureAwait(true);
        var strip = project.SelectionTraits!.Document.Flags;
        project.Records!.SelectedRows = [];
        await Ui.Until(() => !strip.HasRecords, "no records shown").ConfigureAwait(true);

        Choice(strip, FlagKind.Done).IsChosen = true;

        project.CanUndo.ShouldBeFalse();
    });

    private static FlagChoice Choice(FlagStripViewModel strip, FlagKind flag) => strip.Choices.Single(c => c.Flag == flag);

    private static FlagKind[] Flags(ProjectViewModel project, params RecordRowViewModel[] rows) =>
        [.. rows.Select(r => project.Session!.Project.Flags.GetValueOrDefault(r.Record.FormKey))];
}
