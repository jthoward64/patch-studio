// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.DynDolod;
using Shouldly;

namespace PatchStudio.Core.Tests.DynDolod;

/// <summary>Runs with a script in the place of xLODGen.</summary>
public sealed class TerrainMakerTests : IDisposable
{
    private readonly SkyrimMo2 _game = new();
    private readonly TerrainProgram _program;

    private Modlist? _modlist;

    public TerrainMakerTests()
    {
        _game.Master.Worldspaces.AddNew("Tamriel");
        _game.Files("Land", "textures/landscape/dirt.dds", "dirt");
        _game.Files("Land", "lodsettings/Tamriel.lod", "t");
        _game.Files("Land", "lodsettings/Other.lod", "o");
        _program = new(FakeXLodGen.Write(_game.Tree));
        _game.Tree.File("apps/xLODGen/SSELODGen_log.txt", "[00:01] [Old] Generating Terrain LOD\nLOD generation done.\n");
    }

    private TempTree Tree => _game.Tree;

    private string Mod => Tree.Path("out");

    public void Dispose() => _game.Dispose();

    [Fact]
    public void EveryWorldIsMadeIntoTheModAndItTellsWhenTheGroundChanges()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "the program is a shell script");
        var session = Open(TerrainSettings.Default);
        var told = new List<LodProgress>();

        var outcome = Run(session, new Told(told.Add));

        (outcome.Files, string.Join('|', outcome.Errors)).ShouldBe((2, "<Error: odd dirt>"));
        File.ReadAllText(Path.Combine(Mod, "meshes/terrain/Other/Other.4.0.0.btr")).ShouldBe("dirt of Other\n");
        Seen("terrain-presses").ShouldBe("check l 1\npress Generate\nclose m\n");
        Seen("terrain.ini").ShouldStartWith("[SSE LOD Options]\n");
        Seen("terrain.ini").ShouldContain("\nTerrainDiffuseSizeLOD4=512\n");
        File.Exists(Tree.Path("seen/temp")).ShouldBeFalse();
        told.ShouldBe([new(LodStage.Preparing), new(LodStage.Terrain), new(LodStage.Terrain, "Tamriel", 0), new(LodStage.Terrain, "Other", 0.5), new(LodStage.Taking)]);
        Status(session).ShouldBe((true, false, false));

        _game.Files("Land", "meshes/lod/rock.nif", "no ground");
        Status(Open(session.Project)).ShouldBe((true, false, false));
        _game.Files("Land", "textures/landscape/dirt.dds", "other dirt");
        Status(Open(session.Project)).ShouldBe((true, false, true));
        session.Edit(p => LayerOperations.Choose(p, "t", new TerrainSettings { Worlds = ["Other"] }));
        Status(session).ShouldBe((true, true, false));
    }

    [Fact]
    public void OnlyTheChosenWorldsAreMadeWithTheLayersOptionsAndADynDolodLayerAboveReadsThem()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "the programs are shell scripts");
        var session = Open(new TerrainSettings { Worlds = ["other"], Options = new Dictionary<string, string> { ["TerrainQualityLOD4"] = "1" } });

        Run(session).Files.ShouldBe(1);

        Seen("terrain-presses").ShouldBe("check l 0\ncheck l 1\npress Generate\nclose m\n");
        Seen("terrain.ini").ShouldContain("\nTerrainQualityLOD4=1\n");

        _game.Files("Land", "meshes/lod/rock.nif", "rock");
        session = Open(session.Project);
        new LodMaker(session, new(FakeDynDolod.Write(Tree)), Tree.Path("cache"), f => new ShellHost(f), q => throw new InvalidOperationException(q.Text))
            .Run("d", Mod, cancel: TestContext.Current.CancellationToken);
        Seen("files").ShouldContain("./meshes/terrain/Other/Other.4.0.0.btr");
    }

    [Fact]
    public void ACrashAWorldNobodyAskedForAndNoneItHasGiveNothing()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "the program is a shell script");
        var session = Open(new TerrainSettings { Worlds = ["Tamriel"] });
        Tree.File("crash", "");
        Failed(session).ShouldBe((LodFailure.Stopped, "<Error: odd dirt>"));
        File.Delete(Tree.Path("crash"));

        Tree.File("wrong", "");
        Failed(session).ShouldBe((LodFailure.Stopped, "Other"));
        File.Delete(Tree.Path("wrong"));

        session.Edit(p => LayerOperations.Choose(p, "t", new TerrainSettings { Worlds = ["Gone"] }));
        Failed(session).ShouldBe((LodFailure.Stopped, "Gone"));
        Directory.Exists(Path.Combine(Mod, "meshes")).ShouldBeFalse();
    }

    [Fact]
    public void WhatTheUserGeneratesInItsOwnWindowIsKeptWithItsSettings()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "the program is a shell script");
        var session = Open(new TerrainSettings { Worlds = ["Tamriel"] });
        Maker(session).SetUp("t", Mod, cancel: TestContext.Current.CancellationToken).ShouldBe((new TerrainSettings { Worlds = ["Tamriel"] }, null));

        Tree.File("saved.ini", "[SSE LOD Options]\r\nAtlasWidth=4096\r\nTerrainQualityLOD4=3\r\nTerrainQualityLOD8=8\r\n");
        var (settings, outcome) = Maker(session).SetUp("t", Mod, cancel: TestContext.Current.CancellationToken);

        settings.ShouldBe(new TerrainSettings { Options = new Dictionary<string, string> { ["TerrainQualityLOD4"] = "3" } });
        session.Edit(p => LayerOperations.Choose(p, "t", settings));
        session.Rerun("t", outcome.ShouldNotBeNull().Step);
        Status(session).ShouldBe((true, false, false));
    }

    private string Seen(string name) => File.ReadAllText(Tree.Path("seen/" + name)).ReplaceLineEndings("\n");

    private static (bool Built, bool Settings, bool Changed) Status(ProjectSession session)
    {
        var status = LodStatus.Of(session, session.Project.Layers.Single(l => l.Id == "t"));
        return (status.Built is { Broken: false, Edited: null }, status.Settings, status.Changed);
    }

    private ProjectSession Open(TerrainSettings settings)
    {
        var session = Open(new Project(
            "P", null, [new RulesLayer("t", "Terrain", EspWriter.Id) { Terrain = settings }, new RulesLayer("d", "Detail", EspWriter.Id) { Lod = LodSettings.Default }], [new LayerItem("t"), new LayerItem("d")]));
        session.Activate("t");
        return session;
    }

    private ProjectSession Open(Project project) =>
        new(GameData.Load((_modlist ??= _game.Write()).Open().Source), project, BuiltPatchers.All) { Folder = Tree.Dir("project"), BuiltFolder = Mod };

    private TerrainMaker Maker(ProjectSession session) =>
        new(session, _program, Tree.Path("cache"), f => new ShellHost(f), q => throw new InvalidOperationException(q.Text));

    private (LodFailure, string) Failed(ProjectSession session)
    {
        var failed = Should.Throw<LodFailedException>(() => Run(session));
        return (failed.Failure, failed.Said);
    }

    private LodOutcome Run(ProjectSession session, IProgress<LodProgress>? progress = null)
    {
        var outcome = Maker(session).Run("t", Mod, progress, TestContext.Current.CancellationToken);
        session.Rerun("t", outcome.Step);
        return outcome;
    }

    private sealed class Told(Action<LodProgress> tell) : IProgress<LodProgress>
    {
        public void Report(LodProgress value) => tell(value);
    }
}
