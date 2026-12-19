// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Health;
using PatchStudio.Contract.Projects;
using Shouldly;
using Skyrim = Mutagen.Bethesda.Skyrim;

namespace PatchStudio.Patchers.Tests.Health;

public sealed class OutsideRunsTests
{
    private static readonly OutsideRun Stale = new(ToolKind.Pandora, "Behaviors Output", ["One", "old"],
        [new("one", "One", "Moves"), new("two", "Two", "Moves"), new("three", "Three", null)]);

    [Fact]
    public void InputsInstalledSinceTheRunAndThoseItRanWithNowGoneAreWarningsUnlessTheProjectHasALayerOfTheProgram()
    {
        var found = Check(Stale, null);

        found.Findings.Select(f => (f.Code, ((PatcherText)f.Problem).Text, string.Join("|", f.Subjects), f.Action)).ShouldBe([
            ("OutsideAdded", "Pandora's output in Behaviors Output was made before these behavior patches were installed, so it leaves them out: Two, Three.",
                $"{new ModSubject("Behaviors Output")}|{new ModSubject("Moves")}", new AddToolLayer(ToolKind.Pandora)),
            ("OutsideGone", "Pandora's output in Behaviors Output was made with behavior patches that are no longer installed: old.",
                $"{new ModSubject("Behaviors Output")}", new AddToolLayer(ToolKind.Pandora))]);
        Check(Stale, new View([new ProjectLayer("p", "Behaviors", "pandora", false, GeneratorKind.Tool, ToolKind.Pandora)])).Findings.ShouldBeEmpty();
        var current = Check(Stale with { RanWith = ["one", "two", "three"] }, new View([]));
        (current.Findings.Count, current.Text).ShouldBe((0, "No output made outside PatchStudio is out of step with the modlist."));
    }

    private static HealthResult Check(OutsideRun run, IProjectView? project)
    {
        var modlist = new Runs(run);
        return BuiltPatchers.Open("health", modlist).HealthChecks.Single(c => c.Info.Name == "outside").Run(new HealthAsk(modlist, new FakeMachine(), project));
    }

    private sealed class Runs(OutsideRun run)
        : ForwardedModlist(new TestModlist(GameRelease.SkyrimSE, new Skyrim.SkyrimMod(ModKey.FromFileName("Skyrim.esm"), Skyrim.SkyrimRelease.SkyrimSE)))
    {
        public override IReadOnlyList<OutsideRun> OutsideRuns => [run];
    }

    private sealed class View(IReadOnlyList<ProjectLayer> layers) : IProjectView
    {
        public IReadOnlyList<ProjectLayer> Layers => layers;

        public IReadOnlyList<ProjectProblem> Problems => [];

        public Staleness StalenessOf(string layer) => Staleness.Fresh;
    }
}
