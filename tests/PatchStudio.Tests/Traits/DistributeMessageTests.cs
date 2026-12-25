// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Threading;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Traits;
using Shouldly;

namespace PatchStudio.Tests.Traits;

public sealed class DistributeMessageTests
{
    [Fact]
    public Task APlacesTargetsArrivingAfterANumberIsRefusedLeaveTheRefusalShown() => Headless.Run(async () =>
    {
        var armor = FormKey.Factory("000800:Armory.esp");
        static (DistributePick, string) List(uint id, string name) => (new DistributePick(null, Into: new FormKey(ModKey.FromFileName("Skyrim.esm"), id), IntoType: "LeveledItem"), name);
        List<TaskCompletionSource<IReadOnlyList<(DistributePick, string)>>> asked = [];
        using var distribute = new DistributeViewModel(
            (_, _) =>
            {
                var choices = new TaskCompletionSource<IReadOnlyList<(DistributePick, string)>>(TaskCreationOptions.RunContinuationsAsynchronously);
                asked.Add(choices);
                return choices.Task;
            },
            (_, _) => Task.FromResult<IReadOnlyList<DistributeSuggestion>>([]),
            _ => Task.CompletedTask,
            (_, _) => Task.CompletedTask);
        distribute.Show(new DistributeState("Armor", [armor], [DistributionPlace.LeveledList], [], target => target.ToString()));
        asked.ShouldHaveSingleItem().SetResult([List(0x801, "LItemHelmets")]);
        await Ui.Until(() => distribute.Given.Choices.Count == 1, "the leveled lists").ConfigureAwait(true);

        distribute.Place = distribute.Places.Single();
        distribute.Level = "none";
        distribute.Given.Adding = distribute.Given.Choices.Single();
        await Ui.Until(() => distribute.Message is not null, "the level refused").ConfigureAwait(true);
        asked[1].SetResult([List(0x801, "LItemHelmets"), List(0x802, "LItemBoots")]);
        await Ui.Until(() => distribute.Given.Choices.Count == 2, "the place's targets asked again").ConfigureAwait(true);

        distribute.Message.ShouldBe(Formats.Format(Formats.DistributeBadNumber, Strings.DistributeLevel, short.MaxValue));
    });

    [Fact]
    public Task APlacesTargetsArrivingAsAnotherPlaceIsPickedAreNotOfferedThere() => Headless.Run(() =>
    {
        // completed inline, so the answer is on its way to the UI thread once SetResult returns
        List<TaskCompletionSource<IReadOnlyList<(DistributePick, string)>>> asked = [];
        using var distribute = new DistributeViewModel(
            (_, _) =>
            {
                asked.Add(new());
                return asked[^1].Task;
            },
            (_, _) => Task.FromResult<IReadOnlyList<DistributeSuggestion>>([]),
            _ => Task.CompletedTask,
            (_, _) => Task.CompletedTask);
        distribute.Show(new DistributeState("Armor", [FormKey.Factory("000800:Armory.esp")], [DistributionPlace.LeveledList, DistributionPlace.Container], [], target => target.ToString()));
        var answer = new Thread(() => asked[0].SetResult([(new DistributePick(null, Into: FormKey.Factory("000801:Skyrim.esm"), IntoType: "LeveledItem"), "LItemHelmets")]));
        answer.Start();
        answer.Join();

        distribute.Place = distribute.Places[1];
        Dispatcher.UIThread.RunJobs();

        distribute.Given.Choices.ShouldBeEmpty();
        return Task.CompletedTask;
    });
}
