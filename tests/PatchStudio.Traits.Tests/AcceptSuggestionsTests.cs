// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.MeshShape;
using PatchStudio.Core.Assets;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Projects;
using Shouldly;

namespace PatchStudio.Tests.Traits;

/// <summary>Accepting the always-on suggestions for the records acted on from the record list.</summary>
public sealed class AcceptSuggestionsTests
{
    [Fact]
    public Task AppliesWhatIsSuggestedAndWhatFollowsToEverySelectedRecordAsOneStep() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var cuirasses = SturdyCuirasses.Add(game, "First", "Second");
        using var project = await Opened(game, 2).ConfigureAwait(true);
        ProjectSetup.Select(project, [.. project.Records!.Rows]);

        using var accepting = ProjectSetup.AcceptingSuggestions(project);
        await project.Records.RunRecipes.Execute(null).ToTask().ConfigureAwait(true);

        await Ui.Until(() => cuirasses.All(c => project.Session!.Replay.Traits.GetValueOrDefault(c)?.Count == SturdyCuirasses.Accepted.Count), "both cuirasses' Traits")
            .ConfigureAwait(true);
        cuirasses.ShouldAllBe(c => project.Session!.Replay.Traits[c].Keys.Order().SequenceEqual(SturdyCuirasses.Accepted));
        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        project.Project.Actions(TestOrder.Plain).ShouldBeEmpty();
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
        using var asked = project.ShowRunResult.RegisterHandler(context =>
        {
            shown = context.Input.Clashes;
            context.SetOutput(true);
        });
        var top = project.Records!.Rows.Single(r => r.Name == "Top");
        var plain = project.Records.Rows.Single(r => r.Name == "Plain");

        await ProjectSetup.ApplySuggestions(project, [top, plain]).ConfigureAwait(true);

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
        using var asked = project.ShowRunResult.RegisterHandler(context => context.SetOutput(true));
        var top = project.Records!.Rows.Single();
        project.Records.Flag(FlagKind.Done, [top]);
        await Ui.Until(() => top.Flag == FlagKind.Done, "Top flagged Done").ConfigureAwait(true);

        await ProjectSetup.ApplySuggestions(project, [top]).ConfigureAwait(true);

        await Ui.Until(() => top.Flag == FlagKind.Suspect, "Top flagged Suspect over Done").ConfigureAwait(true);
    });

    [Fact]
    public Task ClosingTheClashListFlagsNothing() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Top").Name = "Top";
        using var project = await Opened(game, 1, Clashing()).ConfigureAwait(true);
        using var asked = project.ShowRunResult.RegisterHandler(context => context.SetOutput(false));

        await ProjectSetup.ApplySuggestions(project, [.. project.Records!.Rows]).ConfigureAwait(true);

        project.Project.Actions(TestOrder.Plain).ShouldNotContain(a => a is SetFlag);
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

        using var accepting = ProjectSetup.AcceptingSuggestions(project);
        var applying = project.RunRecipesFor.Execute([.. project.Records!.Rows]).ToTask();
        (await held.WaitAsync(TimeSpan.FromSeconds(20), TestContext.Current.CancellationToken).ConfigureAwait(true)).ShouldBeTrue("the Recipe to be asked");
        await Ui.Until(() => project.Busy!.Shown?.Cancel is not null, "the work shown with a way to cancel it").ConfigureAwait(true);
        project.Busy!.Shown!.Cancel!.Execute(null);
        release.Set();
        await applying.ConfigureAwait(true);

        project.Project.Actions(TestOrder.Plain).ShouldBeEmpty();
        await Ui.Until(() => project.Busy!.Shown is null, "the work to stop showing").ConfigureAwait(true);
    });

    [Fact]
    public Task CountsEachRecordDoneWhileAnEarlierOneIsStillWorkedOn() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var armory = game.Mod("Armory");
        armory.Armors.AddNew("Slow").Name = "Slow";
        armory.Armors.AddNew("Quick").Name = "Quick";
        armory.Armors.AddNew("Quicker").Name = "Quicker";
        using var release = new ManualResetEventSlim();
        var patcher = new FakePatcher("p", [new FakeTrait("tag", _ => [])], [new FakeRecipe("suggest", r =>
        {
            if (r.EditorId == "Slow")
            {
                release.Wait(TimeSpan.FromSeconds(20));
            }
            return ["p:tag"];
        })]);
        using var project = await Opened(game, 3, patcher).ConfigureAwait(true);
        var slow = project.Records!.Rows.Single(r => r.Name == "Slow");

        using var accepting = ProjectSetup.AcceptingSuggestions(project);
        var applying = project.RunRecipesFor.Execute([slow, .. project.Records.Rows.Where(r => r != slow)]).ToTask();
        await Ui.Until(() => project.Busy!.Shown?.Text == Formats.Format(Formats.ApplyingSuggestions, 2, 3), "the two quick records counted").ConfigureAwait(true);
        release.Set();
        await applying.ConfigureAwait(true);

        project.Session!.Replay.Traits.Keys.Count(k => project.Records.Rows.Any(r => r.Record.FormKey == k)).ShouldBe(3);
        await Ui.Until(() => project.Busy!.Shown is null, "the work to stop showing").ConfigureAwait(true);
    });

    [Fact]
    public Task ShowsTheWorkFromTheStartAndEveryRecordDoneAtTheEndOfAManyRecordRun() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var armory = game.Mod("Armory");
        for (var i = 0; i < 250; i++)
        {
            armory.Armors.AddNew($"Many{i:D3}").Name = $"Many {i:D3}";
        }
        using var release = new ManualResetEventSlim();
        var patcher = new FakePatcher("p", [new FakeTrait("tag", _ => [])], [new FakeRecipe("suggest", _ =>
        {
            release.Wait(TimeSpan.FromSeconds(20));
            return ["p:tag"];
        })]);
        using var project = await Opened(game, 250, patcher).ConfigureAwait(true);
        List<string?> shown = [];
        using var watching = project.Busy!.WhenAnyValue(b => b.Shown).Subscribe(w => shown.Add(w?.Text));

        using var accepting = ProjectSetup.AcceptingSuggestions(project);
        var applying = project.RunRecipesFor.Execute([.. project.Records!.Rows]).ToTask();
        await Ui.Until(() => project.Busy!.Shown?.Text == Formats.Format(Formats.ApplyingSuggestions, 0, 250), "the work shown as started").ConfigureAwait(true);
        project.Busy!.Shown!.Timed.ShouldBeTrue();
        release.Set();
        await applying.ConfigureAwait(true);

        shown.ShouldContain(Formats.Format(Formats.ApplyingSuggestions, 250, 250));
        // every second record at most, a percent of 250 rounded down
        shown.Count(t => Enumerable.Range(0, 251).Any(n => t == Formats.Format(Formats.ApplyingSuggestions, n, 250))).ShouldBeLessThanOrEqualTo(127);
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

        using var accepting = ProjectSetup.AcceptingSuggestions(project);
        var applying = project.RunRecipesFor.Execute([.. project.Records!.Rows]).ToTask();
        (await held.WaitAsync(TimeSpan.FromSeconds(20), TestContext.Current.CancellationToken).ConfigureAwait(true)).ShouldBeTrue("the Recipe to be asked");
        project.Dispose();
        release.Set();
        await applying.ConfigureAwait(true);

        project.Project.Actions(TestOrder.Plain).ShouldBeEmpty();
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

        project.Project.Actions(TestOrder.Plain).ShouldBeEmpty();
    });

    private static FakePatcher Clashing() =>
        new("p", [new FakeTrait("covered", _ => [], "chest"), new FakeTrait("exposed", _ => [], "chest"), new FakeTrait("tag", _ => [])],
            [new FakeRecipe("suggest", r => r.EditorId == "Top" ? ["p:covered", "p:exposed", "p:tag"] : [])]);

    [Fact]
    public Task ListsTheMeshesMeshShapeCouldNotReadWhenDone() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var race = game.Master.Races.AddNew("Wearer");
        race.Flags = Race.Flag.Playable;
        game.Files("Meshes", "meshes/test/broken.nif", [0x47, 0x61, 0x6d, 0x65, 0x62, 0x72, 0x79, 0x6f, 0x0a, 0x00]);
        var armory = game.Mod("Armory");
        var addon = armory.ArmorAddons.AddNew("BrokenAA");
        addon.Race.SetTo(race);
        addon.BodyTemplate = new BodyTemplate { FirstPersonFlags = BipedObjectFlag.Body };
        addon.WorldModel = new GenderedItem<Model?>(null, new Model { File = @"test\broken.nif" });
        var armor = armory.Armors.AddNew("Broken");
        armor.Name = "Broken";
        armor.Race.SetTo(race);
        armor.BodyTemplate = new BodyTemplate { FirstPersonFlags = BipedObjectFlag.Body };
        armor.Armature.Add(addon);
        ProjectViewModel? opened = null;
        MeshShapeCheck[] chest = [new(new BodyPoint(BodyRegion.Chest), new Aim(0), new Fan(60, 7))];
        var measuring = new FakePatcher("p", [new FakeTrait("tag", _ => [])], [new FakeRecipe("measure", r =>
        {
            opened!.Session!.Modlist.MeshShape!.Check(r, MaleFemaleGender.Female, chest);
            return [];
        })]);
        using var project = opened = await Opened(game, 1, measuring, SessionOptions.Default with { MeshShape = true }).ConfigureAwait(true);
        IReadOnlyList<string>? shown = null;
        using var listed = project.ShowRunResult.RegisterHandler(context =>
        {
            shown = context.Input.Problems;
            context.SetOutput(false);
        });

        await ProjectSetup.ApplySuggestions(project, [.. project.Records!.Rows]).ConfigureAwait(true);

        shown.ShouldBe([Punctuation.Labeled("Broken", ProblemText.Of(new UnreadableFile("Meshes/test/broken.nif", FileKind.Nif, FileFault.DoesNotParse)))]);
        project.Project.Actions(TestOrder.Plain).ShouldBeEmpty();
    });

    private static async Task<ProjectViewModel> Opened(SkyrimMo2 game, int armors, FakePatcher? patcher = null, SessionOptions? options = null)
    {
        var project = ProjectSetup.Open(game.Write(), options: options, patchers: patcher is null ? null : [patcher]);
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == armors, "the armors to be listed").ConfigureAwait(true);
        return project;
    }
}
