// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda;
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
    public Task LeavesTraitsOfOneExclusiveGroupAndSaysWhichRecordsHaveThem() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Top").Name = "Top";
        var patcher = new FakePatcher("p", [new FakeTrait("covered", _ => [], "chest"), new FakeTrait("exposed", _ => [], "chest"), new FakeTrait("tag", _ => [])],
            [new FakeRecipe("suggest", _ => ["p:covered", "p:exposed", "p:tag"])]);
        using var project = await Opened(game, 1, patcher).ConfigureAwait(true);

        await project.ApplySuggestionsFor.Execute([.. project.Records!.Rows]).ToTask().ConfigureAwait(true);

        project.Session!.Replay.Traits.Values.ShouldHaveSingleItem().Keys.ShouldBe(["p:tag"]);
        project.Problems.ShouldBe([Formats.Format(Formats.SuggestionsLeftClashing, "Top", "covered", "exposed")]);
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

    private static async Task<ProjectViewModel> Opened(SkyrimMo2 game, int armors, FakePatcher? patcher = null)
    {
        var project = ProjectSetup.Open(game.Write(), patchers: patcher is null ? null : [patcher]);
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == armors, "the armors to be listed").ConfigureAwait(true);
        return project;
    }
}
