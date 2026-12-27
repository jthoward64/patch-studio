// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.ComponentModel;
using System.Reactive;
using PatchStudio.Core.Export;
using PatchStudio.Core.Projects;
using PatchStudio.Pandora;
using PatchStudio.PgPatcher;
using PatchStudio.Resources;
using PatchStudio.Tests.Projects;
using PatchStudio.Tools;
using PatchStudio.ViewModels.Projects;
using PatchStudio.ViewModels.Tools;
using Shouldly;

namespace PatchStudio.Tests.Tools;

/// <summary>What the user is told when a program run for a layer gives nothing.</summary>
public sealed class LayerBuildsTests
{
    [Fact]
    public Task AFailedRunIsToldInWordsWhetherOrNotItsBuilderKnewTheFailureAndEndsTheWork() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null, "the project").ConfigureAwait(true);
        var session = project.Session!;
        var layer = "";
        _ = session.AddLayer(id => new RulesLayer(layer = id, "My Behaviors", EspWriter.Id) { Settings = BehaviorPatching.Default });
        using var working = new ProjectWork();
        var notices = new Notices(new Interaction<NoticeList, Unit>());
        List<string> problems = [];
        var ended = 0;
        var builds = new LayerBuilds(
            () => session, _ => throw new InvalidOperationException("nothing was made"), working, problems.AddRange, notices,
            new ModlistWatch(() => session, () => session.Records.Data.Source, _ => Task.CompletedTask, notices), new BuiltModFolder(problems.AddRange), () => ended++);
        Task Fail(Exception failure) => builds.RunAsync(layer, (_, _, _, _) => throw failure, RunFailureText.Of, CancellationToken.None);

        await Fail(new PatchFailedException(PatchFailure.GaveUp, "no GPU")).ConfigureAwait(true);
        await Fail(new BehaviorFailedException(new ToolFailedException(ToolFailure.DidNotStart, new Win32Exception("the system's own words"), "PatchStudio.Pandora.Helper"))).ConfigureAwait(true);
        await Fail(new ToolFailedException(ToolFailure.WineNotReady, "")).ConfigureAwait(true);

        problems.ShouldBe([
            "PGPatcher stopped before it was done: no GPU",
            "Pandora stopped before it was done: PatchStudio.Pandora.Helper did not start",
            "The layer \"My Behaviors\" could not be built: Wine could not be set up",
        ]);
        (ended, working.IsGoing).ShouldBe((3, false));
        await Should.ThrowAsync<InvalidOperationException>(() => Fail(new InvalidOperationException("a bug"))).ConfigureAwait(true);
        (problems.Count, ended, working.IsGoing).ShouldBe((3, 4, false));
    });

    [Fact]
    public Task AProgramOfTheUsersThatDoesNotStartIsNamedAndTheSystemsWordsAreInTheLog() => Headless.Run(async () =>
    {
        using var log = LogCapture.Start();
        using var game = new SkyrimMo2();
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null, "the project").ConfigureAwait(true);

        await project.ToolLayers.RunAsync("xEdit", null, _ => throw new ToolFailedException(ToolFailure.DidNotStart, new Win32Exception("permission denied"), "xEdit.exe"), game.Tree.Path("tools")).ConfigureAwait(true);

        project.Problems.ShouldBe(["xEdit did not run: xEdit.exe did not start"]);
        log.Text.ShouldContain("permission denied");
    });
}
