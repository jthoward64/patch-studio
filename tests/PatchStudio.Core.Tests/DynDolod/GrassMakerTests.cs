// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Projects;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.DynDolod;
using PatchStudio.Tools;
using Shouldly;

namespace PatchStudio.Core.Tests.DynDolod;

/// <summary>Runs with a script in the place of FasterNGIO.</summary>
public sealed class GrassMakerTests : IDisposable
{
    private const string Control = "SKSE/Plugins/GrassControl.ini";

    private readonly SkyrimMo2 _game = new();
    private readonly GrassProgram _program;

    private Modlist? _modlist;

    public GrassMakerTests()
    {
        var tamriel = _game.Master.Worldspaces.AddNew("Tamriel");
        _game.Master.Worldspaces.AddNew("Other");
        foreach (var borrowing in new[] { "Hold", "City" })
        {
            _game.Master.Worldspaces.AddNew(borrowing).Parent = new WorldspaceParent { Worldspace = tamriel.ToLink<IWorldspaceGetter>(), Flags = WorldspaceParent.Flag.UseLandData };
        }
        _game.Master.Worldspaces.AddNew("Bare").Flags = Worldspace.Flag.NoGrass;
        _game.Files("Land", "meshes/landscape/grass/grass.nif", "grass");
        Files(Control, "[RayCastConfig]\nRay-cast-enabled = true\n[GrassConfig]\nUse-grass-cache = true\nSkip-pregenerate-world-spaces = Other;City\n");
        _game.Files("Old", "Grass/Tamrielx0000y0000.cgid", "old");
        _game.Files("Old", "Grass/Tamrielx0001y0001.cgid", "old, no grass there now");
        _game.Files("Old", "Grass/Tamrielx0005y-003.cgid", "old, not looked at");
        _game.Files("Old", "Grass/Cityx0001y0001.cgid", "old, on land it cannot read");
        _program = new(FakeFasterNgio.Write(_game.Tree));
    }

    private TempTree Tree => _game.Tree;

    private string Mod => Tree.Path("out");

    public void Dispose() => _game.Dispose();

    [Fact]
    public void TheCacheGoesIntoTheModHidesWhatIsLeftOfAnOlderOneAndTellsWhenGrassChanges()
    {
        Files(Control, "[RayCastConfig]\nRay-cast-enabled = true\n[GrassConfig]\nUse-grass-cache = true\n");
        var session = Open(GrassSettings.Default);
        var told = new List<LodProgress>();

        var outcome = Run(session, new Told(told.Add));

        (outcome.Files, string.Join('|', outcome.Messages)).ShouldBe((3, "odd grass"));
        Made().ShouldBe(["Otherx0000y0000.cgid", "Tamrielx0000y0000.cgid", "Tamrielx0001y0001.cgid"]);
        File.ReadAllText(Path.Combine(Mod, "Grass/Tamrielx0000y0000.cgid")).ShouldBe("grass of Tamriel\n");
        File.ReadAllBytes(Path.Combine(Mod, "Grass/Tamrielx0001y0001.cgid")).ShouldBe(new byte[4]);
        File.ReadAllText(Tree.Path("MO2/mods/Old/Grass/Tamrielx0001y0001.cgid")).ShouldBe("old, no grass there now");
        // City keeps what the older one has
        outcome.Skipped.ShouldBe(["Hold"]);
        Seen("grass-arguments").ShouldBe("--world all --placement smooth --overwrite --reject cpu\n");
        Seen("grass-plugins").ShouldNotContain("Skyrim.esm");
        Seen("grass-ini").ShouldContain("Skyrim.ini");
        told.ShouldBe([new(LodStage.Preparing), new(LodStage.Grass), new(LodStage.Grass, "Tamriel"), new(LodStage.Grass, "Other"), new(LodStage.Taking)]);
        Status(session).ShouldBe((true, false, false));

        Files("textures/armor.dds", "no grass");
        Status(Open(session.Project)).ShouldBe((true, false, false));
        Files("meshes/landscape/grass/grass.nif", "other grass");
        Status(Open(session.Project)).ShouldBe((true, false, true));
        session.Edit(p => LayerOperations.Choose(p, "g", new GrassSettings { AsInGame = true }));
        Status(session).ShouldBe((true, true, false));
    }

    [Fact]
    public void TheSettingsOfNoGrassInObjectsCountAndItsOwnFilesOfAnEarlierRunDoNot()
    {
        var session = Open(GrassSettings.Default);
        Run(session);
        Files(Control, "[GrassConfig]\nGlobal-grass-scale = 2\n");

        session = Open(session.Project);
        Status(session).ShouldBe((true, false, true));
        Run(session);
        Status(session).ShouldBe((true, false, false));
        Directory.Delete(Tree.Path("MO2/mods/Old/Grass"), recursive: true);

        session = Open(session.Project);
        Status(session).ShouldBe((true, false, true));
        Run(session).Files.ShouldBe(2);
        Status(session).ShouldBe((true, false, false));
    }

    [Fact]
    public void WorldsOfYourOwnAreAskedForInPlaceOfThoseTheSettingsTellAndNothingElseOfThemChanges()
    {
        var session = Open(new GrassSettings { Worlds = ["Other"], AsInGame = true, OnGraphicsCard = true });

        var outcome = Run(session);

        Made().ShouldBe(["Otherx0000y0000.cgid"]);
        outcome.Skipped.ShouldBeEmpty();
        Seen("grass-arguments").ShouldBe("--world all --placement vanilla --overwrite --reject auto\n");
        Seen("GrassControl.ini").ShouldBe(
            "[RayCastConfig]\nRay-cast-enabled = true\n[GrassConfig]\nOnly-pregenerate-world-spaces = Other\nUse-grass-cache = true\nSkip-pregenerate-world-spaces = Other;City\n");
        File.ReadAllText(Tree.Path("MO2/mods/Land/" + Control)).ShouldNotContain("Only-");
    }

    [Theory]
    [InlineData("Skip-pregenerate-world-spaces = Other; city", "Hold,Tamriel")]
    [InlineData("Only-pregenerate-world-spaces = other\nSkip-pregenerate-world-spaces = Other", "Other")]
    [InlineData("", "City,Hold,Other,Tamriel")]
    public void TheWorldsItTellsAreReadFromTheSettings(string lines, string told)
    {
        Files(Control, "[GrassConfig]\n" + lines);

        var worlds = GrassWorlds.Of(Open(GrassSettings.Default));

        string.Join(',', worlds.All).ShouldBe("City,Hold,Other,Tamriel");
        string.Join(',', worlds.Told).ShouldBe(told);
        string.Join(',', worlds.Borrowing).ShouldBe("City,Hold");
    }

    [Theory]
    [InlineData("false")]
    [InlineData("0")]
    [InlineData("Off")]
    public void ObjectsAreLeftAloneWhenTheSettingsSaySo(string value)
    {
        Files(Control, $"[RayCastConfig]\nRay-cast-enabled = {value}\n");

        Run(Open(GrassSettings.Default));

        Seen("grass-arguments").ShouldBe("--world all --placement smooth --overwrite\n");
    }

    [Fact]
    public void AFailureAndWorldsThatAreGoneGiveNothing()
    {
        var session = Open(GrassSettings.Default);
        Tree.File("crash", "");
        Failed(session).ShouldBe((LodFailure.Stopped, "no memory left"));
        File.Delete(Tree.Path("crash"));

        session.Edit(p => LayerOperations.Choose(p, "g", new GrassSettings { Worlds = ["Gone"] }));
        Failed(session).ShouldBe((LodFailure.Stopped, "Gone"));

        session.Edit(p => LayerOperations.Choose(p, "g", GrassSettings.Default));
        File.WriteAllText(_program.Path, "#!/gone\n");
        var broken = Should.Throw<LodFailedException>(() => Run(session));
        // the .cmd in its place on Windows always starts
        if (!OperatingSystem.IsWindows())
        {
            broken.InnerException.ShouldBeOfType<ToolFailedException>().Failure.ShouldBe(ToolFailure.DidNotStart);
        }
        Directory.Exists(Path.Combine(Mod, "Grass")).ShouldBeFalse();
    }

    private void Files(string path, string contents) => _game.Files("Land", path, contents);

    private string Seen(string name) => File.ReadAllText(Tree.Path("seen/" + name)).ReplaceLineEndings("\n");

    private IEnumerable<string?> Made() => Directory.EnumerateFiles(Path.Combine(Mod, "Grass")).Select(Path.GetFileName).Order(StringComparer.Ordinal);

    private static (bool Built, bool Settings, bool Changed) Status(ProjectSession session)
    {
        var status = LodStatus.Of(session, session.Project.Layers.Single(l => l.Id == "g"));
        return (status.Built is { Broken: false, Edited: null }, status.Settings, status.Changed || session.StalenessOf("g").Reasons.Contains(StaleReason.Files));
    }

    private ProjectSession Open(GrassSettings settings) => Open(new Project("P", null, [new RulesLayer("g", "Grass", EspWriter.Id) { Settings = settings }], [new LayerItem("g")]));

    private ProjectSession Open(Project project) =>
        new(GameData.Load((_modlist ??= _game.Write()).Open().Source), project, Tree.Dir("project"), BuiltPatchers.All) { BuiltFolder = Mod };

    private (LodFailure, string) Failed(ProjectSession session)
    {
        var failed = Should.Throw<LodFailedException>(() => Run(session));
        return (failed.Failure, failed.Said);
    }

    private LodOutcome Run(ProjectSession session, IProgress<LodProgress>? progress = null)
    {
        var outcome = new GrassMaker(session, _program, Tree.Path("cache")).Run("g", Mod, progress, cancel: TestContext.Current.CancellationToken);
        session.Rerun("g", outcome.Step);
        return outcome;
    }

    private sealed class Told(Action<LodProgress> tell) : IProgress<LodProgress>
    {
        public void Report(LodProgress value) => tell(value);
    }
}
