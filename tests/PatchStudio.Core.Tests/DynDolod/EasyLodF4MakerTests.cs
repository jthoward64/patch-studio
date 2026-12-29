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

/// <summary>Builds an EasyLODF4 layer of a small Fallout 4 game for real, over it and the layers below.</summary>
public sealed class EasyLodF4MakerTests : IDisposable
{
    private const string Sheet = "textures/terrain/testworld/objects/easylodf4_objects0.dds";

    private readonly TempTree _tree = new();
    private readonly ToolLog _log = new();

    public EasyLodF4MakerTests()
    {
        if (!Mounting.Works)
        {
            Assert.Skip(Mounting.Missing);
        }
    }

    private string Mod => _tree.Path("out");

    public void Dispose() => _tree.Dispose();

    [Fact]
    public void ItIsBuiltIntoTheModAndIsOutOfDateOnceWhatItWasMadeFromChanges()
    {
        var session = Open();
        var told = new List<LodProgress>();

        var outcome = Build(session, new Told(told.Add));

        File.Exists(Path.Combine(Mod, DistantWorld.Near)).ShouldBeTrue();
        outcome.Files.ShouldBe(Made().Count);
        outcome.Bare.ShouldBe([new("TestWorld", 2, 4)]);
        outcome.Messages.ShouldBeEmpty();
        told.ShouldBe([new(LodStage.Preparing), new(LodStage.Distance), new(LodStage.Distance, "TestWorld", 0), new(LodStage.Taking)]);
        (outcome.Step.Run.Generator, outcome.Step.Run.Version).ShouldBe((EasyLodF4Maker.Generator, EasyLodF4Maker.Version));
        EasyLodF4Maker.Version.Length.ShouldBe(40);
        Status(session).ShouldBe((true, false, false, false));

        _tree.File("game/Data/Textures/Other.dds", "no LOD");
        Status(Open(session.Project)).ShouldBe((true, false, false, false));
        _tree.File("game/Data/Textures/Terrain/TestWorld/TestWorld.4.8.0.dds", [1]);
        Status(Open(session.Project)).ShouldBe((true, false, false, true), "a missing texture it looked for is there");
        File.Delete(_tree.Path("game/Data/Textures/Terrain/TestWorld/TestWorld.4.8.0.dds"));

        session.Edit(p => LayerOperations.Choose(p, "l", new EasyLodF4Settings { Terrain = false }));
        Status(session).ShouldBe((true, true, false, false));
        session.Edit(p => LayerOperations.Choose(p, "l", EasyLodF4Settings.Default));

        Game(farBox: 2000);
        Status(Open(session.Project)).Changed.ShouldBeTrue();
    }

    [Fact]
    public void ALaterBuildWritesOnlyWhatChangedAndAFreshOneOrOneWithNothingKeptAll()
    {
        var session = Open();
        Build(session);
        var (before, times) = (Made(), Times());
        Directory.EnumerateFiles(session.KeptOf("l")!, "manifest.bin", SearchOption.AllDirectories).ShouldHaveSingleItem();

        Game(farBox: 2000);
        session = Open(session.Project);
        Build(session);
        var after = Made();
        after[DistantWorld.Near].ShouldBe(before[DistantWorld.Near]);
        after[DistantWorld.Far].ShouldNotBe(before[DistantWorld.Far]);
        Times()[DistantWorld.Near].ShouldBe(times[DistantWorld.Near]);
        Said().ShouldContain("tiles rebuilt");

        Build(session, fresh: true);
        Said().ShouldNotContain("tiles rebuilt");
        Same(Made(), after);

        session.Edit(p => p with { CacheBuildData = false });
        session.DropBuildData(session.Project);
        Build(session);
        Said().ShouldNotContain("tiles rebuilt");
        session.BuildData!.Root.ShouldSatisfyAllConditions(r => (Directory.Exists(r) && Directory.EnumerateFileSystemEntries(r).Any()).ShouldBeFalse());
        Same(Made(), after);
    }

    [Fact]
    public void ABuildThatFailsLeavesTheLastOneAndTheNextGoesOnFromThat()
    {
        var session = Open();
        Build(session);
        var before = Made();
        var box = File.ReadAllBytes(_tree.Path("game/Data/Meshes/LOD/Box.nif"));

        session.Edit(p => LayerOperations.Choose(p, "l", new EasyLodF4Settings { Worlds = ["Gone"] }));
        Should.Throw<LodFailedException>(() => Build(session)).Failure.ShouldBe(LodFailure.Stopped);
        Same(Made(), before);

        session.Edit(p => LayerOperations.Choose(p, "l", EasyLodF4Settings.Default));
        File.Delete(_tree.Path("game/Data/Meshes/LOD/Box.nif"));
        Should.Throw<LodFailedException>(() => Build(session));
        Same(Made(), before);
        _tree.File("game/Data/Meshes/LOD/Box.nif", box);

        Game(farBox: 2000);
        Build(Open(session.Project));
        Said().ShouldContain("tiles rebuilt");
    }

    [Fact]
    public void FilesAndEditsOfTheLayersBelowCount()
    {
        var session = Open();
        Build(session);
        var gray = Made()[Sheet];
        var box = session.Records.Data.LoadOrder.Active.Single().ModKey;

        session.Activate("below");
        session.Do([new AddRule(new Edit(new(box, 0x800), new SetName("Crate")))]);
        Status(session).Changed.ShouldBeTrue("a layer below edits an object that is placed");
        session.Undo();
        Status(session).ShouldBe((true, false, false, false));

        _tree.File("game/Data/textures/lod/rock_d.dds", DistantWorld.Dds(0x10));
        session = Open(session.Project);
        Status(session).Stale.ShouldBeTrue();
        Build(session);
        Made()[Sheet].ShouldNotBe(gray);
    }

    [Fact]
    public void TexturesThatAreNotInstalledAreToldOfAlsoWhenNothingChanged()
    {
        var session = Open();
        Build(session).Missing.ShouldBeEmpty();

        File.Delete(_tree.Path("game/Data/World - Textures.ba2"));
        session = Open(session.Project);
        Build(session).Missing.ShouldBe(["textures/lod/rock_d.dds"]);
        Build(session).Missing.ShouldBe(["textures/lod/rock_d.dds"]);
        Said().ShouldNotContain("rebuilt");

        Game(farBox: 1000);
        Build(Open(session.Project)).Missing.ShouldBeEmpty();
    }

    [Fact]
    public void ASaveCountsByWhatItHolds()
    {
        var save = _tree.File("saves/one.fos", "no save");
        var session = Open(new EasyLodF4Settings { Save = save });

        Build(session).Messages.ShouldHaveSingleItem().ShouldContain("one.fos could not be read");
        Status(session).ShouldBe((true, false, false, false));

        File.SetLastWriteTimeUtc(save, DateTime.UtcNow.AddHours(1));
        Status(session).ShouldBe((true, false, false, false));
        _tree.File("saves/one.fos", "on save");
        File.SetLastWriteTimeUtc(save, DateTime.UtcNow.AddHours(2));
        Status(session).ShouldBe((true, false, true, false));

        File.Delete(save);
        Status(session).ShouldBe((true, false, false, false));
        var failed = Should.Throw<LodFailedException>(() => Build(session));
        (failed.Failure, failed.Said).ShouldBe((LodFailure.NoSave, save));
    }

    [Fact]
    public void AModThatHoldsWhatEasyLodF4MadeItselfIsToldOf()
    {
        var ini = TestMo2.Instance(_tree, "+Old\n+New\n+Other\n", game: "Fallout 4");
        _tree.File("MO2/mods/Old/Textures/Terrain/Commonwealth/Objects/EasyLODF4_Objects0.dds", "o");
        _tree.File("MO2/mods/New/EasyLODF4.txt", "n");
        _tree.File("MO2/mods/Other/Textures/Terrain/Commonwealth/Commonwealth.4.0.0.dds", "x");
        _tree.File("MO2/profiles/P/plugins.txt", "");
        var data = GameData.Load(Modlist.Discovered(new Core.Modlists.Sources.Mo2Profile(ini, "P")).Open().Source);

        EasyLodF4Maker.Earlier.In(data).Select(s => s.Name).ShouldBe(["Old", "New"], ignoreOrder: true);
    }

    private LodOutcome Build(ProjectSession session, IProgress<LodProgress>? progress = null, bool fresh = false)
    {
        _said = _log.Lines.Count;
        var outcome = new EasyLodF4Maker(session, _tree.Path("cache")).Run("l", Mod, fresh, progress, _log, TestContext.Current.CancellationToken);
        session.Rerun("l", outcome.Step);
        return outcome;
    }

    private int _said;

    private string Said() => string.Join('\n', _log.Lines.Skip(_said));

    private void Game(float farBox) => DistantWorld.Game(_tree, farBox);

    private ProjectSession Open(EasyLodF4Settings? settings = null)
    {
        Game(farBox: 1000);
        return Open(new Project(
            "P", null, [new RulesLayer("below", "Below", EspWriter.Id), new RulesLayer("l", "LOD", EspWriter.Id) { Settings = settings ?? EasyLodF4Settings.Default }], [new LayerItem("below"), new LayerItem("l")]));
    }

    private ProjectSession Open(Project project) => new(
        GameData.Load(DataSource.FromGameData(Mutagen.Bethesda.GameRelease.Fallout4, _tree.Path("game"), _tree.Path("plugins.txt"))), project, _tree.Dir("project"), BuiltPatchers.All,
        options: SessionOptions.Default with { Caches = _tree.Path("caches") })
    {
        BuiltFolder = Mod,
    };

    private static (bool Built, bool Settings, bool Changed, bool Stale) Status(ProjectSession session)
    {
        var layer = session.Project.Layers.Single(l => l.Id == "l");
        var status = LodStatus.Of(session, layer);
        return (status.Built is { Broken: false, Edited: null }, status.Settings, status.Changed, session.StalenessOf("l").Reasons.Except([StaleReason.Settings]).Any());
    }

    private Dictionary<string, byte[]> Made() => Files().ToDictionary(f => f.Path, f => File.ReadAllBytes(f.Real), StringComparer.OrdinalIgnoreCase);

    private Dictionary<string, DateTime> Times() => Files().ToDictionary(f => f.Path, f => File.GetLastWriteTimeUtc(f.Real), StringComparer.OrdinalIgnoreCase);

    private IEnumerable<(string Path, string Real)> Files() => ((string[])["meshes", "textures"]).Select(f => Path.Combine(Mod, f)).Where(Directory.Exists)
        .SelectMany(f => Directory.EnumerateFiles(f, "*", SearchOption.AllDirectories)).Select(f => (Path.GetRelativePath(Mod, f).Replace('\\', '/'), f));

    private static void Same(Dictionary<string, byte[]> made, Dictionary<string, byte[]> expected)
    {
        made.Keys.ShouldBe(expected.Keys, ignoreOrder: true);
        foreach (var (path, bytes) in expected)
        {
            made[path].AsSpan().SequenceEqual(bytes).ShouldBeTrue(path);
        }
    }

    private sealed class Told(Action<LodProgress> told) : IProgress<LodProgress>
    {
        public void Report(LodProgress value) => told(value);
    }
}
