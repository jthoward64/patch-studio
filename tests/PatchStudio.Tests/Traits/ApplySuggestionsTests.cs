// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Projects;
using Shouldly;

namespace PatchStudio.Tests.Traits;

/// <summary>Applying every suggestion to the records acted on from the record list.</summary>
public sealed class ApplySuggestionsTests
{
    [Fact]
    public Task AppliesWhatIsSuggestedAndWhatFollowsToEverySelectedRecordAsOneStep() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var cuirasses = SturdyCuirasses.Add(game, "First", "Second");
        using var project = await Opened(game, 2).ConfigureAwait(true);
        ProjectSetup.Select(project, [.. project.Records!.Rows]);

        await project.Records.ApplySuggestions.Execute(null).ToTask().ConfigureAwait(true);

        await Ui.Until(() => cuirasses.All(c => project.Session!.Replay.Traits.GetValueOrDefault(c)?.Count == SturdyCuirasses.Accepted.Count), "both cuirasses' Traits")
            .ConfigureAwait(true);
        cuirasses.ShouldAllBe(c => project.Session!.Replay.Traits[c].Keys.Order().SequenceEqual(SturdyCuirasses.Accepted));
        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        project.Project.Actions.ShouldBeEmpty();
    });

    [Fact]
    public Task LeavesTraitsOfOneExclusiveGroupAndFlagsTheirRecordsSuspectAsAStepOfItsOwn() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var armory = game.Mod("Armory");
        armory.Armors.AddNew("Top").Name = "Top";
        armory.Armors.AddNew("Plain").Name = "Plain";
        using var project = await Opened(game, 2, Clashing()).ConfigureAwait(true);
        IReadOnlyList<string>? shown = null;
        using var asked = project.AskFlagClashes.RegisterHandler(context =>
        {
            shown = context.Input;
            context.SetOutput(true);
        });
        var top = project.Records!.Rows.Single(r => r.Name == "Top");
        var plain = project.Records.Rows.Single(r => r.Name == "Plain");

        await project.ApplySuggestionsFor.Execute([top, plain]).ToTask().ConfigureAwait(true);

        shown.ShouldBe([Formats.Format(Formats.SuggestionsLeftClashing, "Top", "covered", "exposed")]);
        project.Session!.Replay.Traits[top.Record.FormKey].Keys.ShouldBe(["p:tag"]);
        await Ui.Until(() => top.Flag == FlagKind.Suspect, "Top flagged Suspect").ConfigureAwait(true);
        plain.Flag.ShouldBe(FlagKind.None);
        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => top.Flag == FlagKind.None, "the flag taken back").ConfigureAwait(true);
        project.Session!.Replay.Traits[top.Record.FormKey].Keys.ShouldBe(["p:tag"]);
    });

    [Fact]
    public Task OverwritesAFlagTheClashingRecordHad() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Top").Name = "Top";
        using var project = await Opened(game, 1, Clashing()).ConfigureAwait(true);
        using var asked = project.AskFlagClashes.RegisterHandler(context => context.SetOutput(true));
        var top = project.Records!.Rows.Single();
        project.Records.Flag(FlagKind.Done, [top]);
        await Ui.Until(() => top.Flag == FlagKind.Done, "Top flagged Done").ConfigureAwait(true);

        await project.ApplySuggestionsFor.Execute([top]).ToTask().ConfigureAwait(true);

        await Ui.Until(() => top.Flag == FlagKind.Suspect, "Top flagged Suspect over Done").ConfigureAwait(true);
    });

    [Fact]
    public Task ClosingTheClashListFlagsNothing() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Top").Name = "Top";
        using var project = await Opened(game, 1, Clashing()).ConfigureAwait(true);
        using var asked = project.AskFlagClashes.RegisterHandler(context => context.SetOutput(false));

        await project.ApplySuggestionsFor.Execute([.. project.Records!.Rows]).ToTask().ConfigureAwait(true);

        project.Project.Actions.ShouldNotContain(a => a is SetFlag);
        project.Records.Rows.Single().Flag.ShouldBe(FlagKind.None);
        project.Problems.ShouldBeEmpty();
    });

    [Fact]
    public Task CancellingAppliesNothing() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Held").Name = "Held";
        using var held = new SemaphoreSlim(0);
        using var release = new ManualResetEventSlim();
        var patcher = new FakePatcher("p", [new FakeTrait("tag", _ => [])], [new FakeRecipe("suggest", _ =>
        {
            held.Release();
            release.Wait(TimeSpan.FromSeconds(20));
            return ["p:tag"];
        })]);
        using var project = await Opened(game, 1, patcher).ConfigureAwait(true);

        var applying = project.ApplySuggestionsFor.Execute([.. project.Records!.Rows]).ToTask();
        (await held.WaitAsync(TimeSpan.FromSeconds(20), TestContext.Current.CancellationToken).ConfigureAwait(true)).ShouldBeTrue("the Recipe to be asked");
        await Ui.Until(() => project.Busy!.Shown?.Cancel is not null, "the work shown with a way to cancel it").ConfigureAwait(true);
        project.Busy!.Shown!.Cancel!.Execute(null);
        release.Set();
        await applying.ConfigureAwait(true);

        project.Project.Actions.ShouldBeEmpty();
        await Ui.Until(() => project.Busy!.Shown is null, "the work to stop showing").ConfigureAwait(true);
    });

    [Fact]
    public Task AProjectClosedWhileSuggestionsAreWorkedOutAppliesNothingAndFailsNothing() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Held").Name = "Held";
        using var held = new SemaphoreSlim(0);
        using var release = new ManualResetEventSlim();
        var patcher = new FakePatcher("p", [new FakeTrait("tag", _ => [])], [new FakeRecipe("suggest", _ =>
        {
            held.Release();
            release.Wait(TimeSpan.FromSeconds(20));
            return ["p:tag"];
        })]);
        var project = await Opened(game, 1, patcher).ConfigureAwait(true);

        var applying = project.ApplySuggestionsFor.Execute([.. project.Records!.Rows]).ToTask();
        (await held.WaitAsync(TimeSpan.FromSeconds(20), TestContext.Current.CancellationToken).ConfigureAwait(true)).ShouldBeTrue("the Recipe to be asked");
        project.Dispose();
        release.Set();
        await applying.ConfigureAwait(true);

        project.Project.Actions.ShouldBeEmpty();
    });

    [Fact]
    public Task AChangeAskedOfAClosedProjectIsLeftUndoneAndFailsNothing() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Held").Name = "Held";
        var project = await Opened(game, 1).ConfigureAwait(true);
        var held = project.Records!.Rows.Single().Record.FormKey;
        project.Dispose();

        await project.Act.Execute([new SetFlag(FlagKind.Done, [held])]).ToTask().ConfigureAwait(true);

        project.Project.Actions.ShouldBeEmpty();
    });

    private static FakePatcher Clashing() =>
        new("p", [new FakeTrait("covered", _ => [], "chest"), new FakeTrait("exposed", _ => [], "chest"), new FakeTrait("tag", _ => [])],
            [new FakeRecipe("suggest", r => r.EditorId == "Top" ? ["p:covered", "p:exposed", "p:tag"] : [])]);

    private static async Task<ProjectViewModel> Opened(SkyrimMo2 game, int armors, FakePatcher? patcher = null)
    {
        var project = ProjectSetup.Open(game.Write(), patchers: patcher is null ? null : [patcher]);
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == armors, "the armors to be listed").ConfigureAwait(true);
        return project;
    }
}
