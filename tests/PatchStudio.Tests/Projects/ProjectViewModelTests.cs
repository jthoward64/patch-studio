// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core;
using PatchStudio.Core.Projects;
using PatchStudio.ViewModels.Projects;
using PatchStudio.ViewModels.Traits;
using Shouldly;

namespace PatchStudio.Tests.Projects;

public sealed class ProjectViewModelTests
{
    [Fact]
    public Task AnExportPlacingTheProjectsOwnFormsLeavesItUnsaved() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Filler");
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the armor to be listed").ConfigureAwait(true);
        var den = new FormKey(Core.Patching.ProjectRecords.Plugin, 0x800);
        await project.Act.Execute([new CreateRecord("Location", den, "PS_Den"), new AddRule(new Contract.Edits.Edit(den, new Contract.Edits.SetName("Den")))]).ToTask().ConfigureAwait(true);
        project.MarkSaved(project.Project);
        project.IsDirty.ShouldBeFalse();

        var result = await Task.Run(() => Core.Export.ExportRun.Write(project.Session!, Core.Export.ExportFormat.Plugin, Path.Combine(game.Tree.Root, "out"), "Out", zip: false))
            .ConfigureAwait(true);

        result.Problems.ShouldBeEmpty();
        project.Session!.Project.Ids.Records.Keys.ShouldBe([0x800u]);
        await Ui.Until(() => project.IsDirty, "the placed forms to want saving").ConfigureAwait(true);
    });

    [Fact]
    public Task TickingATraitOnTheSelectedArmorAppliesItAndUndoTakesItBack() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy", "ArmorLight");
        var plate = game.Mod("Armory").Armors.AddNew("PlateCuirass");
        plate.Name = "Plate Cuirass";
        plate.Keywords = [new FormLink<IKeywordGetter>(game.Keyword("ArmorLight"))];
        var modlist = game.Write();
        using var project = ProjectSetup.Open(modlist);
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the armor to be listed").ConfigureAwait(true);

        ProjectSetup.Select(project, project.Records!.Rows.Single());
        await Shows(project, "Light", ticked: true).ConfigureAwait(true);
        await Shows(project, "Heavy", ticked: false).ConfigureAwait(true);
        await Shown(project, "Heavy")!.Toggle.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => project.IsDirty, "the project to change").ConfigureAwait(true);

        project.CanUndo.ShouldBeTrue();
        project.Project.Actions(TestOrder.Plain).ShouldBe([Actions.Applied("vanilla:ArmorHeavy", plate.FormKey)], Actions.Comparer);
        project.Session!.Replay.Edits.Select(e => e.Edit.Target).Distinct().ShouldBe([plate.FormKey]);
        await Shows(project, "Heavy", ticked: true).ConfigureAwait(true);
        await Shows(project, "Light", ticked: false).ConfigureAwait(true);

        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => !project.IsDirty, "the change to be undone").ConfigureAwait(true);
        project.Project.Actions(TestOrder.Plain).ShouldBeEmpty();
        await Shows(project, "Light", ticked: true).ConfigureAwait(true);
    });

    [Fact]
    public Task OpeningPicksNoRecordTypeAndListsNothingUntilTheUserPicksOne() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy");
        game.Mod("Armory").Armors.AddNew("PlateCuirass");
        using var project = ProjectSetup.Open(game.Write(), kind: null);
        await Ui.Until(() => project.Session is not null && project.Records!.Kinds.Count > 0, "the project to open").ConfigureAwait(true);

        project.Records!.Kind.ShouldBeNull();
        project.Records.Rows.ShouldBeEmpty();
        project.Records.Kind = project.Records.Kinds.Single(k => k.Name == "Armor");
        await Ui.Until(() => project.Records.Rows.Count == 1, "the armor to be listed").ConfigureAwait(true);
    });

    [Fact]
    public Task OpeningGivesTheOverlayEveryStepInOrderWithTheBarFillingThenClears() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy");
        game.Mod("Armory").Armors.AddNew("PlateCuirass");
        using var project = ProjectSetup.Open(game.Write());
        var shown = new List<BusyWork>();
        using var watching = project.WhenAnyValue(p => p.OpenWork).Subscribe(w => { if (w is not null) { shown.Add(w); } });
        await Ui.Until(() => project.Session is not null, "the project to open").ConfigureAwait(true);

        shown.Select(s => s.Text).Distinct().ShouldBe(Enum.GetValues<OpenStage>().Select(OpenStages.Text));
        shown.Select(s => s.Done).ShouldBeInOrder(SortDirection.Ascending);
        project.OpenWork.ShouldBeNull();
    });

    [Fact]
    public Task ClosingAProjectWhileAChangeIsStillRunningLetsTheChangeFinishQuietly() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy");
        var plate = game.Mod("Armory").Armors.AddNew("PlateCuirass");
        var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the armor to be listed").ConfigureAwait(true);

        var running = project.Act.Execute([new ApplyTrait("vanilla:ArmorHeavy", [plate.FormKey])]).ToTask();
        project.Dispose();

        await running.ConfigureAwait(true);
    });

    [Fact]
    public Task AChangeAskedWhileAnotherRunsWaitsItsTurnWithTheProjectHeldUntilTheLastIsShown() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var plate = game.Mod("Armory").Armors.AddNew("PlateCuirass");
        using var gated = new GatedTraitPatcher();
        using var project = ProjectSetup.Open(game.Write(), patchers: [gated]);
        await Ui.Until(() => project.Session is not null && !project.Busy!.Working, "the project to open").ConfigureAwait(true);
        var busy = project.Busy!;
        var lifted = 0;
        using var watching = busy.WhenAnyValue(b => b.Working).Skip(1).Where(w => !w).Subscribe(_ => lifted++);

        gated.Arm();
        var reading = project.Act.Execute([new ApplyTrait(GatedTraitPatcher.Trait, [plate.FormKey])]).ToTask();
        var flagging = project.Act.Execute([new SetFlag(FlagKind.Suspect, [plate.FormKey])]).ToTask();
        await Ui.Until(() => busy.Shown is not null, "the window to be shaded").ConfigureAwait(true);
        project.Project.Actions(TestOrder.Plain).ShouldBeEmpty();
        flagging.IsCompleted.ShouldBeFalse();
        gated.Release();
        await Task.WhenAll(reading, flagging).ConfigureAwait(true);
        await Ui.Until(() => !busy.Working, "the hold to lift").ConfigureAwait(true);

        project.Project.Actions(TestOrder.Plain).Select(a => a.GetType()).ShouldBe([typeof(AddRule), typeof(SetFlag)]);
        project.Session!.Replay.Flags.Keys.ShouldBe([plate.FormKey]);
        project.Session.Replay.Traits[plate.FormKey].Keys.ShouldBe([GatedTraitPatcher.Trait]);
        lifted.ShouldBe(1);
    });

    [Fact]
    public Task WorkShadesTheProjectWithItsTextAndShareDoneThroughAChangeItAppliesThenLifts() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy");
        var plate = game.Mod("Armory").Armors.AddNew("PlateCuirass");
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the armor to be listed").ConfigureAwait(true);
        var halfway = new TaskCompletionSource();
        var applied = new TaskCompletionSource();
        var shown = new List<BusyWork>();
        var busy = project.Busy!;
        using var watching = busy.WhenAnyValue(b => b.Shown).Subscribe(w => { if (w is not null) { shown.Add(w); } });
        var canUndo = false;
        using var undoing = project.Undo.CanExecute.Subscribe(c => canUndo = c);

        var working = project.WorkAsync("Working", async progress =>
        {
            progress.Report(0.5);
            await halfway.Task.ConfigureAwait(true);
            await project.Act.Execute([new ApplyTrait("vanilla:ArmorHeavy", [plate.FormKey])]).ToTask().ConfigureAwait(true);
            await applied.Task.ConfigureAwait(true);
        });
        await Ui.Until(() => busy.Shown is { Done: 0.5 }, "the share done to be shown").ConfigureAwait(true);
        halfway.SetResult();
        await Ui.Until(() => project.Project.Actions(TestOrder.Plain).Count == 1, "the change to apply").ConfigureAwait(true);
        canUndo.ShouldBeFalse();
        applied.SetResult();
        await working.ConfigureAwait(true);

        await Ui.Until(() => busy.Shown is null && canUndo, "the shade to lift and undo to come back").ConfigureAwait(true);
        shown.ShouldNotBeEmpty();
        shown.ShouldAllBe(w => w.Text == "Working" && w.Timed);
    });

    // as a user checks it, by searching the Traits panel for its name
    private static Task Shows(ProjectViewModel project, string name, bool ticked)
    {
        project.Traits!.Search = name;
        return Ui.Until(() => Shown(project, name)?.IsChecked == ticked, $"{name} to show {(ticked ? "ticked" : "unticked")}");
    }

    private static TraitRowViewModel? Shown(ProjectViewModel project, string name) =>
        project.Traits!.Groups.SelectMany(g => g.Rows).FirstOrDefault(r => r.DisplayName == name);
}
