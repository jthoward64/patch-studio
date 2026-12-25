// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Tools;
using Shouldly;

namespace PatchStudio.Tests.Tools;

/// <summary>What every tool with a settings window does with how the window was left.</summary>
public sealed class ToolRunnerTests
{
    private static readonly LipChoices One = new() { Mods = new HashSet<string> { "One" } };
    private static readonly LipChoices Two = new() { Mods = new HashSet<string> { "Two" } };

    [Fact]
    public Task ALayerIsAddedOrChangedOnlyWhenItsWindowIsSavedWithSomethingNew() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null, "the project").ConfigureAwait(true);
        var session = project.Session!;
        var other = "";
        _ = session.AddLayer(id => new RulesLayer(other = id, "Another tool's", EspWriter.Id) { Settings = MeshPatching.Default });
        var runner = new Runner(session);
        RulesLayer Layer(string id) => session.Project.Layers.Single(l => l.Id == id);

        (await runner.AddAsync().ConfigureAwait(true)).ShouldBeNull();
        runner.Changes.ShouldBe(0);

        runner.Answer = One;
        (await runner.AddAsync().ConfigureAwait(true)).ShouldBeNull();
        runner.Changes.ShouldBe(1);

        runner.Build = true;
        var added = (await runner.AddAsync().ConfigureAwait(true)).ShouldNotBeNull();
        (Layer(added).Name, Layer(added).Settings, runner.Changes).ShouldBe(("Tool", One, 2));

        runner.Asked.Clear();
        await runner.ChooseAsync(added).ConfigureAwait(true);
        await runner.ChooseAsync(other).ConfigureAwait(true);
        runner.Changes.ShouldBe(2);
        runner.Answer = Two;
        await runner.ChooseAsync(added, "mods").ConfigureAwait(true);
        (Layer(added).Settings, runner.Changes).ShouldBe((Two, 3));
        runner.Asked.ShouldBe([(added, One, false, null), (added, One, false, "mods")]);

        ILayerBuilder builder = runner;
        (builder.Builds(Layer(added)), builder.Builds(Layer(other))).ShouldBe((true, false));
        await builder.BuildAsync(Layer(added), CancellationToken.None).ConfigureAwait(true);
        runner.Built.ShouldBe([added]);
    });

    private sealed class Runner(ProjectSession session, Counter counter) : ToolRunner<LipChoices>(() => session, counter.Change(session), null!)
    {
        public Runner(ProjectSession session)
            : this(session, new())
        {
        }

        public LipChoices? Answer { get; set; }

        public bool Build { get; set; }

        public int Changes => counter.Changes;

        public List<(string? Layer, LipChoices? Before, bool Adding, string? Highlight)> Asked { get; } = [];

        public List<string> Built { get; } = [];

        protected override string Name => "Tool";

        protected override Task<LipChoices?> AskAsync(ProjectSession open, string? layer, LipChoices? before, SaveChoice saving)
        {
            Asked.Add((layer, before, saving.Adding, saving.Highlight));
            saving.Build = Build;
            return Task.FromResult(Answer);
        }

        protected override Task BuildAsync(string layer, CancellationToken batch)
        {
            Built.Add(layer);
            return Task.CompletedTask;
        }

        protected override string? Said(Exception failed) => null;
    }

    private sealed class Counter
    {
        public int Changes { get; private set; }

        public Func<Func<ProjectSession, IProgress<ChangeProgress>, ReplayResult>, Task> Change(ProjectSession session) => change =>
        {
            Changes++;
            _ = change(session, new Progress<ChangeProgress>());
            return Task.CompletedTask;
        };
    }
}
