// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.DynDolod;
using PatchStudio.Lod.Helper;
using PatchStudio.Tools;
using Shouldly;

namespace PatchStudio.Core.Tests.DynDolod;

/// <summary>Runs EasyLODF4's code over a small world: two cells far apart, each with ground and a box, whose textures are in an archive.</summary>
public sealed class LodHelperTests : IDisposable
{
    private readonly TempTree _tree = new();
    private readonly Dictionary<string, GivenFile> _files = [with(StringComparer.OrdinalIgnoreCase)];
    private readonly List<string> _archives = [];
    private readonly List<string> _worlds = [];
    private readonly ToolLog _log = new();

    public LodHelperTests()
    {
        Plugin(farBox: 1000);
        foreach (var (path, bytes) in DistantWorld.Files)
        {
            Loose(path, bytes);
        }
        Textures("Boxes - Textures.ba2", 0x80);
    }

    public void Dispose() => _tree.Dispose();

    [Fact]
    public void ItMakesTheLodAndTellsWhatItLookedAtAndLeftOut()
    {
        var reply = Run();

        (reply.TerrainTiles, reply.ObjectTiles, reply.Kept, reply.Removed).ShouldBe((2, 4, 0, 0));
        reply.Skipped.ShouldBe([new("TestWorld", 2, 4)]);
        Made().Count.ShouldBe(reply.Written);
        Made().IsSupersetOf([DistantWorld.Near, DistantWorld.Far, "meshes/terrain/testworld/testworld.8.0.0.btr"]).ShouldBeTrue();
        _worlds.ShouldBe(["TestWorld"]);
        _log.Lines.ShouldContain(l => l.StartsWith("TestWorld: objects: 2 placed statics, 4 tiles", StringComparison.Ordinal));
        reply.Files.ShouldContain("lodsettings/testworld.lod");
        reply.Files.ShouldContain("meshes/lod/box.nif");
        reply.Files.ShouldContain("textures/lod/rock_d.dds");
        reply.Files.ShouldContain("textures/terrain/testworld/testworld.4.8.0.dds", "a texture that is missing changes what is made once it is there");
    }

    [Fact]
    public void WhatDidNotChangeIsKeptAndWhatNothingAsksForAnyMoreGoes()
    {
        var first = Run();
        var before = Bytes();

        var again = Run();
        (again.Written, again.Kept, again.Removed).ShouldBe((0, first.Written, 0));

        Plugin(farBox: 2000);
        var moved = Run();
        (moved.Written, moved.Removed).ShouldBe((2, 0));
        Bytes()[DistantWorld.Near].ShouldBe(before[DistantWorld.Near]);
        Bytes()[DistantWorld.Far].ShouldNotBe(before[DistantWorld.Far]);

        var bare = Run(new Fallout4LodSettings(Terrain: false, TextureSize: 0));
        bare.TerrainTiles.ShouldBe(0);
        Made().ShouldAllBe(f => f.EndsWith(".bto"));
        Made().Count.ShouldBe(4);
    }

    [Fact]
    public void AFileCountsAsTheSameWhereverItIsByWhenItWasWritten()
    {
        const string texture = "textures/lod/rock_d.dds";
        var written = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        _files[texture] = new(_tree.File("one/texture", DistantWorld.Dds(0x10)), written);
        Run();

        _files[texture] = new(_tree.File("two/texture", DistantWorld.Dds(0x10)), written);
        Run().Written.ShouldBe(0);

        _files[texture] = new(_tree.File("three/texture", DistantWorld.Dds(0x20)), written.AddSeconds(1));
        Run().Written.ShouldBeGreaterThan(0);
    }

    [Fact]
    public void ALooseFileWinsOverAnArchiveAndALaterArchiveOverAnEarlier()
    {
        Run();
        var gray = Sheet();

        Textures("Later - Textures.ba2", 0xF0);
        Run();
        var light = Sheet();
        light.ShouldNotBe(gray);

        Loose("textures/lod/rock_d.dds", DistantWorld.Dds(0x10));
        Run();
        Sheet().ShouldNotBe(light);
        Sheet().ShouldNotBe(gray);
    }

    [Fact]
    public void OnlyTheWorldsAskedForAreMade()
    {
        Should.Throw<LodFailedException>(() => Run(worlds: ["Elsewhere"])).Failure.ShouldBe(LodFailure.Stopped);
        _worlds.ShouldBeEmpty();

        Run(worlds: ["TESTWORLD"]).ObjectTiles.ShouldBe(4);
        _worlds.ShouldBe(["TestWorld"]);
    }

    [Fact]
    public void AFileThatIsGoneStopsItAndSaysWhich()
    {
        File.Delete(_files["Meshes/LOD/Box.nif"].Real);

        Should.Throw<LodFailedException>(() => Run()).Message.ShouldContain("Box.nif");
    }

    [Fact]
    public void ASaveThatCannotBeReadIsToldAndTheRestIsMade()
    {
        Run(save: _tree.File("broken.fos", "no save")).ObjectTiles.ShouldBe(4);

        _log.Lines.ShouldContain(l => l.Contains("broken.fos could not be read", StringComparison.Ordinal));
    }

    private LodReply Run(Fallout4LodSettings? settings = null, IReadOnlyList<string>? worlds = null, string? save = null)
    {
        _worlds.Clear();
        var (output, run) = (_tree.Dir("out"), _tree.Dir($"runs/{Guid.NewGuid():N}"));
        return LodHelper.Run(
            new Fallout4LodRequest([new("Test.esm", _tree.Path("Test.esm"))], _files, _archives, output, _tree.Dir("cache"), save, worlds ?? [], settings ?? new()),
            run, _worlds.Add, null, _log, TestContext.Current.CancellationToken);
    }

    private void Loose(string path, byte[] bytes) => _files[path] = new(_tree.File("loose/" + path, bytes));

    private void Textures(string archive, byte shade)
    {
        DistantWorld.Textures(_tree.Path(archive), shade);
        _archives.Add(_tree.Path(archive));
    }

    private Dictionary<string, byte[]> Bytes() => Directory.EnumerateFiles(_tree.Path("out"), "*", SearchOption.AllDirectories)
        .ToDictionary(f => Path.GetRelativePath(_tree.Path("out"), f).Replace('\\', '/'), File.ReadAllBytes, StringComparer.OrdinalIgnoreCase);

    private HashSet<string> Made() => Bytes().Keys.ToHashSet(StringComparer.OrdinalIgnoreCase);

    private byte[] Sheet() => Bytes()["textures/terrain/testworld/objects/easylodf4_objects0.dds"];

    private void Plugin(float farBox) => DistantWorld.Plugin(_tree.Path("Test.esm"), farBox);
}
