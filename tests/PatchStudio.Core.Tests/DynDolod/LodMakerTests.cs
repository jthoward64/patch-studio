// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Projects;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.DynDolod;
using PatchStudio.Tools;
using Shouldly;

namespace PatchStudio.Core.Tests.DynDolod;

/// <summary>Runs with scripts in the place of TexGen and DynDOLOD.</summary>
public sealed class LodMakerTests : IDisposable
{
    private readonly SkyrimMo2 _game = new();
    private readonly LodProgram _program;
    private readonly FormKey _lever;
    private readonly FormKey _cuirass;

    // written once, as a plugin written again counts as another
    private Modlist? _modlist;

    public LodMakerTests()
    {
        _lever = _game.Master.Activators.AddNew("Lever").FormKey;
        _cuirass = _game.Master.Armors.AddNew("Cuirass").FormKey;
        _game.Master.Worldspaces.AddNew("Tamriel");
        _game.Files("Detail", "meshes/lod/rock.nif", "rock");
        foreach (var world in new[] { "Tamriel", "Other", "TestWorld" })
        {
            _game.Files("Detail", $"lodsettings/{world}.lod", world);
        }
        _game.Files("Detail", "textures/armor.dds", "armor");
        _program = new(FakeDynDolod.Write(_game.Tree));
        FakeDynDolod.Preset(_game.Tree, "[DynDOLOD]\nOutputPath=C:\\Old\\\nPreset=Medium\nDoGrass=0\nLoadCandles=0\nTamriel=1\nOther=0\n\n[Skyrim LODGen]\nLODGen1=tree,Level0\nLODGen2=/,Static LOD4\n");
    }

    private TempTree Tree => _game.Tree;

    private string Mod => Tree.Path("out");

    public void Dispose() => _game.Dispose();

    [Fact]
    public void DynDolodGetsWhatTexGenMadeAndTheModTakesBothAndTellsWhenWhatItIsMadeFromChanges()
    {
        var session = Open(LodSettings.Default);

        var outcome = Run(session);

        (outcome.Files, outcome.LeftOut.Count).ShouldBe((3, 0));
        outcome.Messages.ShouldBe(["Error: odd rock"]);
        Made("textures/lod/rock.dds").ShouldBe("rock texture\n");
        Made("meshes/terrain/rock.bto").ShouldBe("rock texture in detail\n");
        Seen("presses").ShouldBe("Start\nExit TexGen\nAdvanced >>>\nOK\nSave and Exit\n");
        Seen("plugins").ShouldBe("*Skyrim.esm\r\n".Replace("\r\n", Environment.NewLine, StringComparison.Ordinal));
        Seen("preset.ini").ReplaceLineEndings("\n").ShouldBe("[DynDOLOD]\nPreset=Medium\nDoGrass=0\nLoadCandles=0\nTamriel=1\nOther=0\nTestWorld=1\n\n[Skyrim LODGen]\nLODGen1=tree,Level0\nLODGen2=/,Static LOD4\n");
        Status(session).ShouldBe((true, false, false));
        session.StalenessOf("d").Reasons.ShouldBeEmpty();
        Directory.Exists(Tree.Path("cache/run")).ShouldBeFalse();

        _game.Files("Detail", "textures/armor.dds", "another armor");
        Status(Open(session.Project)).ShouldBe((true, false, false));
        // looked at, but only run in the game
        _game.Files("Detail", "scripts/a.pex", "script");
        Status(Open(session.Project)).ShouldBe((true, false, false));
        _game.Files("Detail", "meshes/lod/rock.nif", "another rock");
        Status(Open(session.Project)).ShouldBe((true, false, true));
        session.Edit(p => LayerOperations.Choose(p, "d", new LodSettings { Quality = "High" }));
        Status(session).ShouldBe((true, true, false));
        File.Delete(Path.Combine(Mod, "DynDOLOD.esp"));
        LodStatus.Of(session, session.Project.Layers.Single(l => l.Id == "d")).Built!.Broken.ShouldBeTrue();
    }

    [Fact]
    public void ItsSummaryIsKeptWithTheLayerUntilARunWritesNone()
    {
        var session = Open(LodSettings.Default);
        Tree.File("summary", "");

        var kept = Run(session).Summary.ShouldNotBeNull();

        kept.ShouldBe(Tree.Path("project/layers/d/summary/DynDOLOD_Index.html"));
        File.ReadAllText(kept).ShouldBe("index\n");
        File.ReadAllText(Tree.Path("project/layers/d/summary/DynDOLOD_Summary_Links.html")).ShouldBe("links\n");
        File.Delete(Tree.Path("summary"));
        Run(session).Summary.ShouldBeNull();
        Directory.Exists(Tree.Path("project/layers/d/summary")).ShouldBeFalse();
    }

    [Fact]
    public void WhatTheLayerSetsGoesOverThePresetAndAnotherQualityIsPressedForItsRules()
    {
        var session = Open(new LodSettings
        {
            Quality = "High",
            Worlds = ["Other"],
            Options = new Dictionary<string, string> { ["DoGrass"] = "1" },
            TexGen = new Dictionary<string, string> { ["Billboards"] = "0" },
        });

        Run(session);

        Seen("presses").ShouldBe("Start\nExit TexGen\nAdvanced >>>\nHigh\nOK\nSave and Exit\n");
        Seen("preset.ini").ReplaceLineEndings("\n").ShouldBe("[DynDOLOD]\nPreset=High\nDoGrass=1\nLoadCandles=0\nTamriel=0\nOther=1\nTestWorld=0\n\n[Skyrim LODGen]\n");
        Seen("texgen.ini").ReplaceLineEndings("\n").ShouldStartWith("[TexGen]\nBillboards=0\n");
        _program.Worlds(session.Records.Data).ShouldBe(["Other", "Tamriel"]);
    }

    [Fact]
    public void WhatTheLayerSetsNeverChoosesTheOutputFolderNorAddsLines()
    {
        var session = Open(new LodSettings
        {
            Options = new Dictionary<string, string> { [" outputPath "] = "C:\\Elsewhere", ["OutputPath=C:\\Elsewhere"] = "", ["DoGrass"] = "1\r\nOutputPath=C:\\Elsewhere", ["[Other"] = "a]", ["Wind"] = "1" },
            Rules = ["tree,Level1\nLODGen9=/,Level2", "/,Level0"],
            TexGen = new Dictionary<string, string> { ["OutputPath"] = "C:\\Elsewhere", ["Billboards\nOutputPath"] = "C:\\Elsewhere", ["Billboards"] = "0" },
        });

        Run(session);

        Seen("preset.ini").ReplaceLineEndings("\n").ShouldBe("[DynDOLOD]\nPreset=Medium\nLoadCandles=0\nTamriel=1\nOther=0\nWind=1\nTestWorld=1\n\n[Skyrim LODGen]\nLODGen1=/,Level0\n");
        Seen("texgen.ini").ReplaceLineEndings("\n").ShouldStartWith("[TexGen]\nBillboards=0\n\n");
    }

    [Fact]
    public void EditsOfLayersBelowAreAPluginTheyReadAndOnlyThoseOfPlacedThingsMakeItOutOfDate()
    {
        var session = Open(LodSettings.Default, new AddRule(new Edit(_lever, new SetName("Renamed"))));

        Run(session);

        Seen("plugins").Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries).ShouldBe(["*Skyrim.esm", "*PatchStudioProject.esp"]);
        Seen("files").ShouldContain("./PatchStudioProject.esp");
        session.Edit(p => LayerOperations.SetEnabled(p, "r", false));
        Status(session).ShouldBe((true, false, true));
        session.Edit(p => LayerOperations.SetEnabled(p, "r", true));
        Status(session).ShouldBe((true, false, false));
    }

    [Fact]
    public void ModsWithEarlierOutputAreNotShown()
    {
        _game.Files("Old LOD", "DynDOLOD.esp", "old");
        _game.Files("Old LOD", "meshes/old.bto", "old");
        _game.Files("Old Textures", "textures/DynDOLOD/LOD/TexGen_SSE.ini", "old");

        Run(Open(LodSettings.Default)).LeftOut.Order().ShouldBe(["Old LOD", "Old Textures"]);

        Seen("texgen-files").ShouldNotContain("old", Case.Insensitive);
        Seen("texgen-files").ShouldNotContain("TexGen_SSE.ini");
    }

    [Fact]
    public void AMessageItDoesNotKnowIsAskedAndStoppingLeavesTheModAsItWas()
    {
        var session = Open(LodSettings.Default);
        Tree.File("ask", "");
        var asked = new List<LodQuestion>();
        var answer = (string?)"Ignore";
        string? Answer(LodQuestion question)
        {
            asked.Add(question);
            return answer;
        }

        Run(session, Answer).Files.ShouldBe(3);
        var question = asked.ShouldHaveSingleItem();
        (question.Program, question.Text, string.Join('|', question.Buttons)).ShouldBe(("TexGen", "Old textures found", "Ignore|Exit TexGen"));

        answer = null;
        Should.Throw<OperationCanceledException>(() => Run(session, Answer, fresh: true));
        answer = "Exit TexGen";
        Should.Throw<LodFailedException>(() => Run(session, Answer, fresh: true)).Said.ShouldBe("Old textures found");
        File.Delete(Tree.Path("ask"));
        Tree.File("die", "");
        var failed = Should.Throw<LodFailedException>(() => Run(session, Answer));
        (failed.Failure, failed.Said).ShouldBe((LodFailure.Stopped, "Error: no large references"));
        Status(session).ShouldBe((true, false, false));
        Made("meshes/terrain/rock.bto").ShouldBe("rock texture in detail\n");

        // nothing starts in a folder that is not there
        Should.Throw<LodFailedException>(() => new LodMaker(session, _program, Tree.Path("cache"), _ => new ShellHost(Tree.Path("gone")), _ => null)
            .Run("d", Mod, cancel: TestContext.Current.CancellationToken)).InnerException.ShouldBeAssignableTo<ToolFailedException>();

        File.Delete(Tree.Path("apps/DynDOLOD/TexGenx64.exe"));
        Should.Throw<LodFailedException>(() => Run(session)).Failure.ShouldBe(LodFailure.NoTexGen);
    }

    [Fact]
    public void WhatTheUserSavesInItsOwnWindowsIsTheLayersAndWhatTheyMakeThereCounts()
    {
        var session = Open(LodSettings.Default);
        Tree.File("close", "");
        Maker(session).SetUp("d", Mod, cancel: TestContext.Current.CancellationToken).ShouldBe((LodSettings.Default, null));

        Tree.File("saved.ini", "[DynDOLOD]\nPreset=Low\nDoGrass=1\nLoadCandles=0\nTamriel=0\nOther=1\nTestWorld=1\n\n[Skyrim LODGen]\nLODGen1=mine,Level1\n");
        var (settings, nothing) = Maker(session).SetUp("d", Mod, cancel: TestContext.Current.CancellationToken);
        nothing.ShouldBeNull();
        settings.ShouldBe(new LodSettings { Quality = "Low", Worlds = ["Other", "TestWorld"], Options = new Dictionary<string, string> { ["DoGrass"] = "1" }, Rules = ["mine,Level1"] });
        File.Exists(Tree.Path("seen/presses")).ShouldBeFalse();
        Directory.Exists(Mod).ShouldBeFalse();

        File.Delete(Tree.Path("close"));
        var (again, outcome) = Maker(session).SetUp("d", Mod, cancel: TestContext.Current.CancellationToken);
        session.Edit(p => LayerOperations.Choose(p, "d", again));
        session.Rerun("d", outcome.ShouldNotBeNull().Step);
        Status(session).ShouldBe((true, false, false));

        File.Delete(Tree.Path("saved.ini"));
        Run(session);
        Seen("preset.ini").ReplaceLineEndings("\n").ShouldBe("[DynDOLOD]\nPreset=Low\nDoGrass=1\nLoadCandles=0\nTamriel=0\nOther=1\nTestWorld=1\n\n[Skyrim LODGen]\nLODGen1=mine,Level1\n");
    }

    [Fact]
    public void WhatTexGenMadeIsUsedAgainUntilSomethingItIsMadeFromChanges()
    {
        var session = Open(LodSettings.Default, new AddRule(new Edit(_cuirass, new SetName("Cuirass"))), new AddRule(new Edit(_lever, new SetName("Lever"))));

        Run(session).TexturesFrom.ShouldBeNull();
        TexGenRan().ShouldBeTrue();
        File.ReadAllText(Tree.Path("project/layers/d/texgen/files/textures/lod/rock.dds")).ShouldBe("rock texture\n");

        var again = Run(session);
        TexGenRan().ShouldBeFalse();
        again.TexturesFrom.ShouldNotBeNull();
        again.Files.ShouldBe(3);
        again.Messages.ShouldBe(["Error: odd rock"]);
        Made("textures/lod/rock.dds").ShouldBe("rock texture\n");
        Made("meshes/terrain/rock.bto").ShouldBe("rock texture in detail\n");
        Status(session).ShouldBe((true, false, false));
        _game.Files("Detail", "meshes/lod/rock.nif", "another rock");
        Status(Open(session.Project)).ShouldBe((true, false, true));
        _game.Files("Detail", "meshes/lod/rock.nif", "rock");

        session.Edit(p => LayerOperations.Choose(p, "d", new LodSettings { Quality = "High" }));
        Run(session);
        TexGenRan().ShouldBeFalse();
        session.Do([new AddRule(new Edit(_cuirass, new SetName("Renamed")))]);
        Run(session);
        TexGenRan().ShouldBeFalse();
        session.Do([new AddRule(new Edit(_lever, new SetName("Renamed")))]);
        Run(session).TexturesFrom.ShouldBeNull();
        TexGenRan().ShouldBeTrue();

        _game.Files("Detail", "meshes/lod/rock.nif", "another rock");
        session = Open(session.Project);
        Run(session);
        TexGenRan().ShouldBeTrue();
        Made("textures/lod/rock.dds").ShouldBe("another rock texture\n");

        session.Edit(p => LayerOperations.Choose(p, "d", new LodSettings { Quality = "High", TexGen = new Dictionary<string, string> { ["Billboards"] = "0" } }));
        Run(session);
        TexGenRan().ShouldBeTrue();
        Run(session, fresh: true).TexturesFrom.ShouldBeNull();
        TexGenRan().ShouldBeTrue();
        Run(session);
        TexGenRan().ShouldBeFalse();
    }

    [Fact]
    public void WhatTexGenWritesInItsLogComesAsItIsWrittenWithTheFoldersItWasGivenNamed()
    {
        var session = Open(LodSettings.Default);
        var log = new ToolLog();

        Run(session, log: log);

        var data = log.Folders.First(f => f.Kind == ToolFolder.Data).Folder;
        log.Lines.ShouldBe([$"[00:00] Using Data Path: {data}{Path.DirectorySeparatorChar}", "[00:01] \tCreating rock"]);
        log.Folders.Select(f => f.Kind).Distinct().ShouldBe([ToolFolder.Data, ToolFolder.Settings, ToolFolder.Program, ToolFolder.Temp], ignoreOrder: true);
    }

    // and forgets that it did
    private bool TexGenRan()
    {
        var presses = Tree.Path("seen/presses");
        var ran = File.ReadAllText(presses).StartsWith("Start\n", StringComparison.Ordinal);
        File.Delete(presses);
        return ran;
    }

    private string Seen(string name) => File.ReadAllText(Tree.Path("seen/" + name));

    private string Made(string path) => File.ReadAllText(Path.Combine(Mod, path));

    [Fact]
    public void AModelItReadAndOneItLookedForCountWhereverTheyAre()
    {
        _game.Files("Detail", "meshes/architecture/wall.nif", "wall");
        var session = Open(LodSettings.Default);
        Run(session);
        Status(session).ShouldBe((true, false, false));

        _game.Files("Detail", "textures/farm/other/door.dds", "its folder was not there");
        Status(Open(session.Project)).ShouldBe((true, false, true));
        session = Open(session.Project);
        Run(session);
        Status(session).ShouldBe((true, false, false));
        _game.Files("Detail", "textures/farm/gate.dds", "not looked for");
        Status(Open(session.Project)).ShouldBe((true, false, false));
        _game.Files("Detail", "textures/farm/wall.dds", "looked for");
        Status(Open(session.Project)).ShouldBe((true, false, true));

        session = Open(session.Project);
        Run(session);
        _game.Files("Detail", "meshes/architecture/wall.nif", "another wall");
        Status(Open(session.Project)).ShouldBe((true, false, true));
    }

    private static (bool Built, bool Settings, bool Changed) Status(ProjectSession session)
    {
        var status = LodStatus.Of(session, session.Project.Layers.Single(l => l.Id == "d"));
        return (status.Built is { Broken: false, Edited: null }, status.Settings, status.Changed || session.StalenessOf("d").Reasons.Contains(StaleReason.Files));
    }

    private ProjectSession Open(LodSettings settings, params ProjectAction[] below)
    {
        var session = Open(new Project("P", null, [new RulesLayer("r", "Edits", EspWriter.Id), new RulesLayer("d", "Detail", EspWriter.Id) { Settings = settings }], [new LayerItem("r"), new LayerItem("d")]));
        if (below.Length > 0)
        {
            session.Do(below);
        }
        return session;
    }

    private ProjectSession Open(Project project) =>
        new(GameData.Load((_modlist ??= _game.Write()).Open().Source), project, Tree.Dir("project"), BuiltPatchers.All) { BuiltFolder = Mod };

    private LodMaker Maker(ProjectSession session, Func<LodQuestion, string?>? ask = null) =>
        new(session, _program, Tree.Path("cache"), f => new ShellHost(f), ask ?? (q => throw new InvalidOperationException(q.Text)));

    private LodOutcome Run(ProjectSession session, Func<LodQuestion, string?>? ask = null, bool fresh = false, ToolLog? log = null)
    {
        var outcome = Maker(session, ask).Run("d", Mod, fresh, log: log, cancel: TestContext.Current.CancellationToken);
        session.Rerun("d", outcome.Step);
        return outcome;
    }
}
