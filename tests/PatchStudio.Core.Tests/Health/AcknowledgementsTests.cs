// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Health;
using PatchStudio.Core.Health;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Tests.Tools;
using PatchStudio.Tools;
using Shouldly;

namespace PatchStudio.Core.Tests.Health;

/// <summary>Acknowledgements against a modlist of one mod, <c>Base</c>; each change is seen by a session opened after it, as the app reopens one.</summary>
public sealed class AcknowledgementsTests
{
    private const string Check = "p:c";
    private static readonly ModKey Base = ModKey.FromFileName("Base.esm");
    private static readonly FormKey Boots = new(Base, 0x800);

    private static Finding Found(string code, params Subject[] subjects) => new(HealthLevel.Problem, code, new PatcherText("t"), subjects);

    [Fact]
    public void AFindingsAcknowledgementLapsesOnceAFileOrPluginItNamesChangesAndNeverForRecordsAndLayers()
    {
        using var tree = new TempTree();
        var project = Ran(tree);
        var file = Found("c", new FileSubject("textures/a.dds"), new RecordSubject(Boots, "Armor"));
        var plugin = Found("c", new PluginSubject(Base));
        var named = Found("c", new RecordSubject(Boots, "Armor"), new LayerSubject(Project.FirstLayer));
        var before = Modlist(tree, project);
        var acknowledged = new[] { file, plugin, named }.Select(f => Acknowledged.Of(project, before).Of(Check, f)).ToList<Acknowledgement>();
        bool Covers(Finding finding) => Acknowledged.Of(project with { Acknowledged = acknowledged }, Modlist(tree, project)).Covers(Check, finding);

        (Covers(file), Covers(plugin), Covers(named)).ShouldBe((true, true, true));
        Covers(Found("other", new FileSubject("textures/a.dds"), new RecordSubject(Boots, "Armor"))).ShouldBeFalse();
        Covers(Found("c", new FileSubject("textures/a.dds"))).ShouldBeFalse();

        tree.File($"{ToolProjects.Mods}/Base/textures/a.dds", "changed");
        (Covers(file), Covers(plugin), Covers(named)).ShouldBe((false, true, true));

        ToolProjects.Plugin(tree, "Base.esm", "Other name");
        (Covers(plugin), Covers(named)).ShouldBe((false, true));
    }

    [Fact]
    public void AModsAcknowledgementLapsesWithItsVersionOrWithoutOneWithAnyOfItsFiles()
    {
        using var tree = new TempTree();
        var project = Ran(tree);
        var mod = Found("c", new ModSubject("Base"));
        bool LapsesAfter(Action change)
        {
            var acknowledged = Acknowledged.Of(project, Modlist(tree, project)).Of(Check, mod);
            change();
            return !Acknowledged.Of(project with { Acknowledged = [acknowledged] }, Modlist(tree, project)).Covers(Check, mod);
        }
        const string Mesh = $"{ToolProjects.Mods}/Base/meshes/deep/a.nif";
        const string Meta = $"{ToolProjects.Mods}/Base/meta.ini";

        LapsesAfter(() => tree.File(Mesh, "unversioned change")).ShouldBeTrue();
        tree.File(Meta, "[General]\nversion=1.0\n");
        LapsesAfter(() => tree.File(Mesh, "versioned change")).ShouldBeFalse();
        LapsesAfter(() => tree.File(Meta, "[General]\nversion=1.1\n")).ShouldBeTrue();
    }

    [Fact]
    public void AcknowledgedFindingsLeaveTheLevelAndUnusedOnesAreThoseNothingMatches()
    {
        using var tree = new TempTree();
        var project = Ran(tree);
        var modlist = Modlist(tree, project);
        var findings = new FakeCheck("c", live: true, _ => new HealthResult("x", [Found("a"), Found("b", new PluginSubject(Base))]));
        var asked = new FakeCheck("asked", live: false, _ => HealthResult.Ok("fine"));
        var state = HealthState.Of(PatcherSessions.Open([new FakePatcher("p", [], checks: [findings, asked])], modlist)).Refresh(modlist, new FakeProject(), new FakeMachine(), TestContext.Current.CancellationToken);
        Acknowledged With(params Acknowledgement[] items) => Acknowledged.Of(project with { Acknowledged = items }, modlist);
        var one = With().Of(Check, Found("b", new PluginSubject(Base)));

        state.Worst(Acknowledged.None).ShouldBe(HealthLevel.Problem);
        state.Worst(With(new CheckAcknowledged(Check))).ShouldBe(HealthLevel.Ok);
        state.Worst(With(new CodeAcknowledged(Check, "a"))).ShouldBe(HealthLevel.Problem);
        state.Worst(With(new CodeAcknowledged(Check, "a"), one)).ShouldBe(HealthLevel.Ok);
        state.Checks[0].Findings.Count.ShouldBe(2);

        Acknowledgement[] all = [new CodeAcknowledged(Check, "a"), new CodeAcknowledged(Check, "gone"), new CheckAcknowledged("p:asked"), new CheckAcknowledged("q:removed"), one];
        With(all).Unused(state).ShouldBe([new CodeAcknowledged(Check, "gone"), new CheckAcknowledged("q:removed")]);
    }

    [Fact]
    public void AcknowledgingIsAnUndoableStepTheProjectSavesAndLoads()
    {
        using var tree = new TempTree();
        var session = ToolProjects.Open(tree, Ran(tree));
        Acknowledgement[] items =
        [
            new CheckAcknowledged(Check),
            new CodeAcknowledged(Check, "a"),
            Acknowledged.Of(session.Project, session.Modlist).Of(Check, Found(
                "b", new PluginSubject(Base), new RecordSubject(Boots, "Armor"), new FileSubject("textures/a.dds"), new ModSubject("Base"), new LayerSubject("t"))),
        ];

        session.Do([new AcknowledgeFindings(items)]);
        session.Do([new AcknowledgeFindings([items[1]], Clear: true)]);
        session.Project.Acknowledged.ShouldBe([items[0], items[2]]);
        session.Undo();
        session.Project.Acknowledged.ShouldBe(items);
        session.Undo();
        session.Project.Acknowledged.ShouldBeEmpty();
        session.Redo();
        session.Project.Acknowledged.ShouldBe(items);
        session.Project.SameAs(session.Project with { Acknowledged = [] }).ShouldBeFalse();

        var path = tree.Path("saved");
        ProjectFolder.Create(path, session.Project);
        var loaded = ProjectFolder.Load(path).Unwrap().Project;
        loaded.Acknowledged.ShouldBe(items);
        loaded.SameAs(session.Project).ShouldBeTrue();
    }

    private static Project Ran(TempTree tree) => ToolProjects.Ran(tree, new ToolReads(false, [], ["Meshes"]));

    private static ModlistContext Modlist(TempTree tree, Project project) => ToolProjects.Open(tree, project).Modlist;
}
