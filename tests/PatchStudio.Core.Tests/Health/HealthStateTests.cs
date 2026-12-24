// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Extensions.Logging;
using PatchStudio.Contract;
using PatchStudio.Contract.Health;
using PatchStudio.Core.Health;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Tests.Tools;
using PatchStudio.Tools;
using Shouldly;

namespace PatchStudio.Core.Tests.Health;

public sealed class HealthStateTests
{
    private const string Texture = $"{ToolProjects.Mods}/Base/textures/a.dds";

    private static readonly FakeMachine Machine = new();

    private static readonly FakeProject Project = new();

    private static HealthResult Found(HealthLevel level) => new("x", [new Finding(level, "c", new PatcherText("t"), [])]);

    private static HealthResult LooksForTexture(HealthAsk ask) => ask.Modlist.FileExists("textures/a.dds") ? HealthResult.Ok("there") : Found(HealthLevel.Problem);

    [Fact]
    public void ARefreshCancelledBeforeItBeginsRunsNoCheck()
    {
        using var tree = new TempTree();
        var modlist = ToolProjects.Open(tree, Ran(tree)).Modlist;
        var live = new FakeCheck("live", live: true, _ => HealthResult.Ok("fine"));
        var state = HealthState.Of(PatcherSessions.Open([new FakePatcher("p", [], checks: [live])], modlist));

        Should.Throw<OperationCanceledException>(() => state.Refresh(modlist, Project, Machine, new CancellationToken(canceled: true)));

        live.Runs.ShouldBe(0);
    }

    [Fact]
    public void OnlyLiveChecksRunOnTheirOwnAndAgainOnlyWhenWhatTheyReadChanged()
    {
        using var tree = new TempTree();
        var project = Ran(tree);
        var file = new FakeCheck("file", live: true, LooksForTexture);
        var nothing = new FakeCheck("nothing", live: true, _ => HealthResult.Ok("fine"));
        var asked = new FakeCheck("asked", live: false, LooksForTexture);
        var session = ToolProjects.Open(tree, project);
        var state = HealthState.Of(PatcherSessions.Open([new FakePatcher("p", [], checks: [file, nothing, asked])], session.Modlist));

        state.Checks.Select(c => (c.Check.Name, c.Result)).ShouldBe([("p:file", null), ("p:nothing", null), ("p:asked", null)]);
        state = state.Refresh(session.Modlist, Project, Machine, TestContext.Current.CancellationToken).Refresh(session.Modlist, Project, Machine, TestContext.Current.CancellationToken);
        (file.Runs, nothing.Runs, asked.Runs).ShouldBe((1, 1, 0));

        state = state.Run("p:asked", thorough: false, session.Modlist, Project, Machine);
        asked.Runs.ShouldBe(1);
        tree.File(Texture, "changed");
        var now = ToolProjects.Open(tree, project).Modlist;
        state.Checks.Select(c => c.Outdated(now, Project, Machine)).ShouldBe([true, false, true]);

        state = state.Refresh(now, Project, Machine, TestContext.Current.CancellationToken);
        (file.Runs, nothing.Runs, asked.Runs).ShouldBe((2, 1, 1));
    }

    [Fact]
    public void ALiveCheckRunsAgainWhenAFactOfTheComputerItReadChangesAndNotForOneItDidNotRead()
    {
        using var tree = new TempTree();
        var modlist = ToolProjects.Open(tree, Ran(tree)).Modlist;
        var machine = new FakeMachine { DefenderScans = true };
        var excluded = new FakeCheck("excluded", live: true, ask => ask.Machine.FolderHelperExcluded ? HealthResult.Ok("left alone") : Found(HealthLevel.Warning));
        var state = HealthState.Of(PatcherSessions.Open([new FakePatcher("p", [], checks: [excluded])], modlist)).Refresh(modlist, Project, machine, TestContext.Current.CancellationToken);

        machine.DefenderScans = false;
        state = state.Refresh(modlist, Project, machine, TestContext.Current.CancellationToken);
        excluded.Runs.ShouldBe(1);
        state.Worst(Acknowledged.None).ShouldBe(HealthLevel.Warning);

        machine.FolderHelperExcluded = true;
        state.Checks.Single().Outdated(modlist, Project, machine).ShouldBeTrue();
        state = state.Refresh(modlist, Project, machine, TestContext.Current.CancellationToken);
        excluded.Runs.ShouldBe(2);
        state.Worst(Acknowledged.None).ShouldBe(HealthLevel.Ok);
    }

    [Fact]
    public void ItIsWorseOnlyWhenItsWorstLevelRises()
    {
        using var tree = new TempTree();
        var modlist = ToolProjects.Open(tree, Ran(tree)).Modlist;
        HealthState With(params HealthLevel[] levels) =>
            HealthState.Of(PatcherSessions.Open([new FakePatcher("p", [], checks: [.. levels.Select((l, i) => new FakeCheck($"c{i}", true, _ => Found(l)))])], modlist)).Refresh(modlist, Project, Machine, TestContext.Current.CancellationToken);
        var ok = HealthState.Of(PatcherSessions.Open([], modlist));

        ok.Worst(Acknowledged.None).ShouldBe(HealthLevel.Ok);
        With(HealthLevel.Warning).WorseThan(ok, Acknowledged.None).ShouldBeTrue();
        With(HealthLevel.Warning, HealthLevel.Problem).Worst(Acknowledged.None).ShouldBe(HealthLevel.Problem);
        With(HealthLevel.Problem).WorseThan(With(HealthLevel.Warning), Acknowledged.None).ShouldBeTrue();
        With(HealthLevel.Warning).WorseThan(With(HealthLevel.Warning), Acknowledged.None).ShouldBeFalse();
        With(HealthLevel.Warning).WorseThan(With(HealthLevel.Problem), Acknowledged.None).ShouldBeFalse();
    }

    [Fact]
    public void InformationIsTheChecksOwnLevelButRaisesNoAlert()
    {
        using var tree = new TempTree();
        var modlist = ToolProjects.Open(tree, Ran(tree)).Modlist;
        var ok = HealthState.Of(PatcherSessions.Open([], modlist));
        var info = HealthState.Of(PatcherSessions.Open([new FakePatcher("p", [], checks: [new FakeCheck("c", true, _ => Found(HealthLevel.Info))])], modlist)).Refresh(modlist, Project, Machine, TestContext.Current.CancellationToken);

        info.Checks.Single().Level(Acknowledged.None).ShouldBe(HealthLevel.Info);
        (info.Worst(Acknowledged.None), info.WorseThan(ok, Acknowledged.None)).ShouldBe((HealthLevel.Ok, false));
        (HealthLevel.Info.Alerts(), HealthLevel.Warning.Alerts()).ShouldBe((false, true));
    }

    [Fact]
    public void AFailingCheckOrAPatcherWhoseChecksCannotBeReadStandsAsWorthALook()
    {
        using var tree = new TempTree();
        var modlist = ToolProjects.Open(tree, Ran(tree)).Modlist;
        var throws = new FakeCheck("throws", live: true, _ => throw new InvalidOperationException("broke"));

        var state = HealthState.Of(PatcherSessions.Open([new FakePatcher("p", [], checks: [throws]), new Unreadable()], modlist)).Refresh(modlist, Project, Machine, TestContext.Current.CancellationToken);

        state.Checks.Select(c => (c.Check.Patcher.Id, c.Level(Acknowledged.None), c.Result!.Problem is not null)).ShouldBe([("p", HealthLevel.Warning, true), ("unreadable", HealthLevel.Warning, true)]);
        state.Worst(Acknowledged.None).ShouldBe(HealthLevel.Warning);
    }

    private static Project Ran(TempTree tree) => ToolProjects.Ran(tree, new ToolReads(false, [], ["Meshes"]));

    private sealed class Unreadable : IPatcher, IPatcherSession
    {
        public PatcherManifest Manifest { get; } = new("unreadable", "Unreadable", new Version(1, 0), HostContract.Version);

        public IReadOnlyList<ITrait> Traits => [];

        public IReadOnlyList<IHealthCheck> HealthChecks => throw new InvalidOperationException("no checks");

        public PatcherOpening Open(IModlistContext modlist, ILogger log) => PatcherOpening.Opened(this);
    }
}
