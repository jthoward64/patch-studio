// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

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

/// <summary>Builds a lodlite layer of a small Skyrim game for real, over it and the layers below.</summary>
public sealed class LodliteMakerTests : IDisposable
{
    private readonly TempTree _tree = new();
    private readonly ToolLog _log = new();

    public LodliteMakerTests()
    {
        if (!Mounting.Works)
        {
            Assert.Skip(Mounting.Missing);
        }
    }

    private string Mod => _tree.Path("out");

    public void Dispose() => _tree.Dispose();

    [Fact]
    public void TheModGetsWhatTheGameReadsAndTheRestIsKeptForTheNextBuild()
    {
        var session = Open();

        var outcome = Build(session);

        var made = Made();
        outcome.Files.ShouldBe(made.Count);
        (outcome.Unread.Count, outcome.Undrawn.Count).ShouldBe((0, 0));
        (outcome.Step.Run.Generator, outcome.Step.Run.Version).ShouldBe((LodliteMaker.Generator, LodliteMaker.Version));
        LodliteMaker.Version.Length.ShouldBe(40);
        made.Keys.ToHashSet(StringComparer.OrdinalIgnoreCase).IsSupersetOf([DistantSkyrim.Near, DistantSkyrim.Far, "lodlite/testworld.ring", "lodlite/testworld.tvdt"]).ShouldBeTrue();
        made.Keys.Where(f => f.StartsWith("lodlite/", StringComparison.OrdinalIgnoreCase)).ShouldAllBe(f => Path.GetExtension(f) == ".ring" || Path.GetExtension(f) == ".tvdt" || Path.GetExtension(f) == ".standins" || Path.GetExtension(f) == ".dynamic");
        var kept = Directory.EnumerateFiles(session.KeptOf("l")!, "*", SearchOption.AllDirectories).Select(f => Path.GetRelativePath(session.KeptOf("l")!, f).Replace('\\', '/')).ToList();
        kept.ShouldContain(f => f.StartsWith("lodlite/"));
        kept.ShouldContain(f => f.StartsWith("trees/"));
        Status(session).ShouldBe((true, false, false, false));
    }

    [Fact]
    public void ALaterBuildMakesOnlyWhatChanged()
    {
        var session = Open();
        Build(session);
        var (before, times) = (Made(), Times());

        Build(session);
        Said().ShouldContain("up to date");
        Same(Made(), before);
        Times().ShouldBe(times, ignoreOrder: true);

        DistantSkyrim.Game(_tree, farRock: 2000);
        session = Open(session.Project);
        Status(session).Changed.ShouldBeTrue();
        Build(session);
        Made()[DistantSkyrim.Near].ShouldBe(before[DistantSkyrim.Near]);
        Made()[DistantSkyrim.Far].ShouldNotBe(before[DistantSkyrim.Far]);
        Times()[DistantSkyrim.Near].ShouldBe(times[DistantSkyrim.Near]);
        var after = Made();

        Build(session, fresh: true);
        Said().ShouldNotContain("up to date");
        Same(Made(), after);
        Build(session);
        Said().ShouldContain("up to date");
    }

    [Fact]
    public void ItIsOutOfDateOnceSomethingItIsMadeFromChangesAndNotForAnythingElse()
    {
        var session = Open();
        Build(session);

        _tree.File("game/Data/Textures/Armor/Other.dds", "no LOD");
        _tree.File("game/Data/Meshes/Armor/Other.nif", "no LOD");
        _tree.File("game/Data/Other.ini", "no LOD");
        Status(Open(session.Project)).ShouldBe((true, false, false, false));

        foreach (var found in (string[])["game/Data/Meshes/LOD/New_lod.nif", "game/Data/Test_SWAP.ini", "game/Data/Textures/LOD/New.dds"])
        {
            _tree.File(found, "x");
            Status(Open(session.Project)).ShouldBe((true, false, true, false), found);
            File.Delete(_tree.Path(found));
        }
        _tree.File("game/Data/Textures/Leaves.dds", DistantSkyrim.Dds((10, 200, 10)));
        Status(Open(session.Project)).ShouldBe((true, false, false, true), "over the archive's");
        File.Delete(_tree.Path("game/Data/Textures/Leaves.dds"));

        session.Edit(p => LayerOperations.Choose(p, "l", new LodliteSettings { Trees = false }));
        Status(session).ShouldBe((true, true, false, false));
    }

    [Fact]
    public void FilesAndEditsOfTheLayersBelowCount()
    {
        var session = Open();
        Build(session);
        var before = Made();
        var world = session.Records.Data.LoadOrder.Active.Single().ModKey;

        session.Activate("below");
        session.Do([new AddRule(new Edit(new(world, 0x803), new SetName("Pine")))]);

        Status(session).Changed.ShouldBeTrue("a layer below edits an object that is placed");
        Build(session);
        Made().Keys.ShouldBe(before.Keys, ignoreOrder: true);
    }

    [Fact]
    public void ABuildThatFailsLeavesTheLastOneAndTheNextGoesOnFromThat()
    {
        var session = Open();
        Build(session);
        var before = Made();

        session.Edit(p => LayerOperations.Choose(p, "l", new LodliteSettings { Worlds = ["Gone"] }));
        Should.Throw<LodFailedException>(() => Build(session)).Failure.ShouldBe(LodFailure.Stopped);
        Same(Made(), before);

        session.Edit(p => LayerOperations.Choose(p, "l", LodliteSettings.Default));
        Build(session);
        Said().ShouldContain("up to date");
        Same(Made(), before);
    }

    [Fact]
    public void AModThatHoldsWhatLodliteMadeItselfIsLeftOut()
    {
        var ini = TestMo2.Instance(_tree, "+Made\n+Other\n", game: "Skyrim Special Edition");
        _tree.File("MO2/mods/Made/lodlite/output", "o");
        _tree.File("MO2/mods/Made/lodlite/Tamriel.ring", "o");
        _tree.File("MO2/mods/Other/Textures/x.dds", "x");
        _tree.File("MO2/profiles/P/plugins.txt", "");
        var data = GameData.Load(Modlist.Discovered(new Core.Modlists.Sources.Mo2Profile(ini, "P")).Open().Source);

        LodliteMaker.Earlier.In(data).Select(s => s.Name).ShouldBe(["Made"]);
        LodInputs.Of(data).Left.ShouldBe(["Made"]);
    }

    [Fact]
    public void ThePluginOfAModlistIsFoundWithItsVersion()
    {
        Version? Found() => LodlitePlugin.In(Open().Records.Data);

        LodlitePlugin.Wanted.ShouldBe(new Version(0, 10, 0));
        Found().ShouldBeNull();
        _tree.File("game/Data/SKSE/Plugins/lodlite.dll", TestDll.Plugin("SKSE", TestDll.SkseData(5, 2, [], plugin: new(0, 9, 1, 0))));
        Found().ShouldBe(new Version(0, 9, 1));
        _tree.File("game/Data/SKSE/Plugins/lodlite.dll", TestDll.Plugin("SKSE", TestDll.SkseData(5, 2, [], plugin: new(0, 10, 0, 0))));
        Found().ShouldBe(LodlitePlugin.Wanted);
    }

    private LodOutcome Build(ProjectSession session, bool fresh = false)
    {
        Assert.SkipUnless(GraphicsCard.Works, GraphicsCard.Missing);
        _said = _log.Lines.Count;
        var outcome = new LodliteMaker(session, _tree.Path("cache")).Run("l", Mod, fresh, null, _log, TestContext.Current.CancellationToken);
        session.Rerun("l", outcome.Step);
        return outcome;
    }

    private int _said;

    private string Said() => string.Join('\n', _log.Lines.Skip(_said));

    private ProjectSession Open()
    {
        DistantSkyrim.Game(_tree);
        return Open(new Project(
            "P", null, [new RulesLayer("below", "Below", EspWriter.Id), new RulesLayer("l", "LOD", EspWriter.Id) { Settings = LodliteSettings.Default }], [new LayerItem("below"), new LayerItem("l")]));
    }

    private ProjectSession Open(Project project) => new(
        GameData.Load(DataSource.FromGameData(Mutagen.Bethesda.GameRelease.SkyrimSE, _tree.Path("game"), _tree.Path("plugins.txt"))), project, _tree.Dir("project"), BuiltPatchers.All,
        options: SessionOptions.Default with { Caches = _tree.Path("caches") })
    {
        BuiltFolder = Mod,
    };

    private static (bool Built, bool Settings, bool Changed, bool Stale) Status(ProjectSession session)
    {
        var status = LodStatus.Of(session, session.Project.Layers.Single(l => l.Id == "l"));
        return (status.Built is { Broken: false, Edited: null }, status.Settings, status.Changed, session.StalenessOf("l").Reasons.Except([StaleReason.Settings]).Any());
    }

    private Dictionary<string, byte[]> Made() => Files().ToDictionary(f => f.Path, f => File.ReadAllBytes(f.Real), StringComparer.OrdinalIgnoreCase);

    private Dictionary<string, DateTime> Times() => Files().ToDictionary(f => f.Path, f => File.GetLastWriteTimeUtc(f.Real), StringComparer.OrdinalIgnoreCase);

    private IEnumerable<(string Path, string Real)> Files() => ((string[])["lodlite", "meshes", "textures"]).Select(f => Path.Combine(Mod, f)).Where(Directory.Exists)
        .SelectMany(f => Directory.EnumerateFiles(f, "*", SearchOption.AllDirectories)).Select(f => (Path.GetRelativePath(Mod, f).Replace('\\', '/'), f));

    private static void Same(Dictionary<string, byte[]> made, Dictionary<string, byte[]> expected)
    {
        made.Keys.ShouldBe(expected.Keys, ignoreOrder: true);
        foreach (var (path, bytes) in expected)
        {
            made[path].AsSpan().SequenceEqual(bytes).ShouldBeTrue(path);
        }
    }
}
