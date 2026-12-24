// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Core.Export;
using PatchStudio.Core.Health;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Tests.Tools;
using PatchStudio.Tools;
using Shouldly;

namespace PatchStudio.Core.Tests.Health;

/// <summary>A check's inputs change with what it read and nothing else; each change is seen by a session opened after it, as the app reopens one.</summary>
public sealed class CheckInputsTests
{
    private static readonly FakeMachine Machine = new();

    private static readonly FormKey Boots = new(ModKey.FromFileName("Base.esm"), 0x800);
    private const string Texture = $"{ToolProjects.Mods}/Base/textures/a.dds";

    [Fact]
    public void ACheckThatReadAFileIsChangedByThatFileAndNotByAPlugin()
    {
        using var tree = new TempTree();
        var project = Ran(tree);
        var inputs = Read(tree, project, read => read.FileExists("textures/a.dds"));

        ToolProjects.Plugin(tree, "Base.esm", "Other name");
        Changed(tree, project, inputs).ShouldBeFalse();

        tree.File(Texture, "changed");
        Changed(tree, project, inputs).ShouldBeTrue();
    }

    [Fact]
    public void ACheckThatReadFaceGenIsChangedByAFaceMeshAndOneThatReadAMeshsFloatByThatMesh()
    {
        using var tree = new TempTree();
        var project = Ran(tree);
        var faces = Read(tree, project, read => read.FaceGen());
        var heel = Read(tree, project, read => read.MeshFloat("meshes/heels.nif", "HHS"));

        tree.File(Texture, "changed");
        Changed(tree, project, faces).ShouldBeFalse();
        Changed(tree, project, heel).ShouldBeFalse();

        tree.File($"{ToolProjects.Mods}/Base/meshes/actors/character/facegendata/facegeom/Base.esm/00000800.nif", "face");
        Changed(tree, project, faces).ShouldBeTrue();
        Changed(tree, project, heel).ShouldBeFalse();

        tree.File($"{ToolProjects.Mods}/Base/meshes/heels.nif", "heels");
        Changed(tree, project, heel).ShouldBeTrue();
    }

    [Fact]
    public void ACheckThatReadARecordOrTheLoadOrderIsChangedByAPluginAndNotByAFile()
    {
        using var tree = new TempTree();
        var project = Ran(tree);
        var record = Read(tree, project, read => read.Record(Boots, "Armor"));
        var loadOrder = Read(tree, project, read => read.IsActive(Boots.ModKey));

        tree.File(Texture, "changed");
        Changed(tree, project, record).ShouldBeFalse();
        Changed(tree, project, loadOrder).ShouldBeFalse();

        ToolProjects.Plugin(tree, "Base.esm", "Other name");
        Changed(tree, project, record).ShouldBeTrue();
        Changed(tree, project, loadOrder).ShouldBeTrue();
    }

    [Fact]
    public void ACheckThatReadEveryListedPluginIsChangedByEnablingOneThatCannotLoadAndOneThatReadTheLoadOrderIsNot()
    {
        using var tree = new TempTree();
        var project = Ran(tree);
        const string PluginsTxt = $"{TestAmethyst.Skyrim}/profiles/P/plugins.txt";
        tree.File(PluginsTxt, "*Base.esm\nOrphan.esp\n");
        var listed = Read(tree, project, read => _ = read.Plugins);
        var loadOrder = Read(tree, project, read => _ = read.LoadOrder);

        tree.File(PluginsTxt, "*Base.esm\n*Orphan.esp\n");

        Changed(tree, project, listed).ShouldBeTrue();
        Changed(tree, project, loadOrder).ShouldBeFalse();
        ToolProjects.Open(tree, project).Modlist.Plugins.ShouldBe([
            new ListedPlugin(Boots.ModKey, true, new PluginHeader([], false, 1.71f, 44), null, null),
            new ListedPlugin(ModKey.FromFileName("Orphan.esp"), true, null, PluginProblem.Missing, null)]);
    }

    [Fact]
    public void ACheckThatReadNothingIsNotChangedByPluginsFilesOrTheProject()
    {
        using var tree = new TempTree();
        var project = Ran(tree);
        var session = ToolProjects.Open(tree, project);
        var inputs = CheckInputs.Of(session.Modlist, new InputRecorder(session.Modlist), new ProjectViewRecorder(new SessionProjectView(session)), new MachineRecorder(Machine));

        ToolProjects.Plugin(tree, "Base.esm", "Other name");
        tree.File(Texture, "changed");
        var now = ToolProjects.Open(tree, project);
        inputs.Changed(now.Modlist, new SessionProjectView(now), Machine).ShouldBeFalse();
    }

    [Fact]
    public void ProjectReadsAreChangedOnlyByWhatWasRead()
    {
        using var tree = new TempTree();
        var session = ToolProjects.Open(tree, Ran(tree));
        var view = new SessionProjectView(session);
        CheckInputs Reading(Action<ProjectViewRecorder> reads)
        {
            var recorder = new ProjectViewRecorder(view);
            reads(recorder);
            return CheckInputs.Of(session.Modlist, new InputRecorder(session.Modlist), recorder, new MachineRecorder(Machine));
        }
        var staleness = Reading(r => r.StalenessOf("t"));
        var layers = Reading(r => _ = r.Layers);
        var problems = Reading(r => _ = r.Problems);

        session.AddLayer(id => new RulesLayer(id, "Added", EspWriter.Id));

        staleness.Changed(session.Modlist, view, Machine).ShouldBeFalse();
        problems.Changed(session.Modlist, view, Machine).ShouldBeFalse();
        layers.Changed(session.Modlist, view, Machine).ShouldBeTrue();
    }

    [Fact]
    public void MachineReadsAreChangedOnlyByTheFactsThatWereRead()
    {
        using var tree = new TempTree();
        var session = ToolProjects.Open(tree, Ran(tree));
        var machine = new FakeMachine();
        CheckInputs Reading(Action<MachineRecorder> reads)
        {
            var recorder = new MachineRecorder(machine);
            reads(recorder);
            return CheckInputs.Of(session.Modlist, new InputRecorder(session.Modlist), new ProjectViewRecorder(new SessionProjectView(session)), recorder);
        }
        var scans = Reading(r => _ = r.DefenderScans);
        var excluded = Reading(r => _ = r.FolderHelperExcluded);
        var helper = Reading(r => _ = r.FolderHelper);

        machine.FolderHelperExcluded = true;

        scans.Changed(session.Modlist, new SessionProjectView(session), machine).ShouldBeFalse();
        helper.Changed(session.Modlist, new SessionProjectView(session), machine).ShouldBeFalse();
        excluded.Changed(session.Modlist, new SessionProjectView(session), machine).ShouldBeTrue();
        machine.FolderHelper = "D:/Elsewhere/PatchStudio.VirtualFolder.Helper.exe";
        helper.Changed(session.Modlist, new SessionProjectView(session), machine).ShouldBeTrue();
    }

    [Fact]
    public void ACheckThatReadBodySlideBuildsIsChangedByAMeshTheyNameAndByTheBodySlideFolderButNotByAnotherFile()
    {
        using var tree = new TempTree();
        var project = Ran(tree);
        var builds = new BodySlideBuilds([], [], [], [], []) { Files = ["meshes/a_0.nif"], Folders = ["CalienteTools/BodySlide"] };
        CheckInputs Reading()
        {
            var session = ToolProjects.Open(tree, project);
            var recorder = new InputRecorder(new Building(session.Modlist, builds));
            recorder.BodySlideBuilds().ShouldBe(builds);
            return CheckInputs.Of(session.Modlist, recorder, new ProjectViewRecorder(new SessionProjectView(session)), new MachineRecorder(Machine));
        }

        var inputs = Reading();
        tree.File(Texture, "changed");
        Changed(tree, project, inputs).ShouldBeFalse();
        tree.File($"{ToolProjects.Mods}/Base/meshes/a_0.nif", "built");
        Changed(tree, project, inputs).ShouldBeTrue();

        inputs = Reading();
        tree.File($"{ToolProjects.Mods}/Base/CalienteTools/BodySlide/SliderSets/new.osp", "set");
        Changed(tree, project, inputs).ShouldBeTrue();
    }

    private static Project Ran(TempTree tree) => ToolProjects.Ran(tree, new ToolReads(false, [], ["Meshes"]));

    private static CheckInputs Read(TempTree tree, Project project, Action<InputRecorder> reads)
    {
        var session = ToolProjects.Open(tree, project);
        var recorder = new InputRecorder(session.Modlist);
        reads(recorder);
        return CheckInputs.Of(session.Modlist, recorder, new ProjectViewRecorder(new SessionProjectView(session)), new MachineRecorder(Machine));
    }

    private sealed class Building(IModlistContext modlist, BodySlideBuilds builds) : ForwardedModlist(modlist)
    {
        public override BodySlideBuilds? BodySlideBuilds() => builds;
    }

    private static bool Changed(TempTree tree, Project project, CheckInputs inputs) => Changed(ToolProjects.Open(tree, project), inputs);

    private static bool Changed(ProjectSession session, CheckInputs inputs) => inputs.Changed(session.Modlist, new SessionProjectView(session), Machine);
}
