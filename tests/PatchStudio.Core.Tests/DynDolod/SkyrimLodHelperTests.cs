// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.DynDolod;
using PatchStudio.Lod.Skyrim;
using PatchStudio.Tools;
using Shouldly;

namespace PatchStudio.Core.Tests.DynDolod;

/// <summary>Runs lodlite's code over a small world, which draws a tree on the graphics card.</summary>
public sealed class SkyrimLodHelperTests : IDisposable
{
    private const string Texture = "textures/lod/rock.dds";

    private readonly TempTree _tree = new();
    private readonly List<ModFile> _files = [];
    private readonly List<string> _worlds = [];
    private readonly ToolLog _log = new();

    public SkyrimLodHelperTests()
    {
        Assert.SkipUnless(GraphicsCard.Works, GraphicsCard.Missing);
        foreach (var (path, bytes) in DistantSkyrim.Files)
        {
            _files.Add(new(path, _tree.File("loose/" + path, bytes)));
        }
        DistantSkyrim.Textures(_tree.Path("World.bsa"));
        Plugin(farRock: 1000);
    }

    public void Dispose() => _tree.Dispose();

    [Fact]
    public void ItMakesTheLodAndTellsWhatItLookedAt()
    {
        var reply = Run();

        (reply.Built, reply.Unread.Count, reply.Undrawn.Count).ShouldBe((1, 0, 0));
        _worlds.ShouldBe(["TestWorld"]);
        Made().Keys.ToHashSet(StringComparer.OrdinalIgnoreCase).IsSupersetOf(
            [DistantSkyrim.Near, DistantSkyrim.Far, "meshes/terrain/testworld/testworld.4.0.0.btr", "textures/terrain/testworld/testworld.4.0.0.dds", "textures/lodlite/trees/testworld.dds"]).ShouldBeTrue();
        File.Exists(_tree.Path("out/lodlite/TestWorld.ring")).ShouldBeTrue();
        ((string[])["lodsettings/testworld.lod", "meshes/lod/rock_lod.nif", "meshes/tree.nif", Texture, "textures/leaves.dds", "textures/landscape/dirt.dds"]).ShouldBeSubsetOf(reply.Files);
        reply.Folders.ShouldContain("lodsettings");
    }

    [Fact]
    public void WhatDidNotChangeIsKept()
    {
        var looked = Run();
        var before = Made();

        var again = Run();
        again.Built.ShouldBe(0);
        again.Files.ToHashSet().IsSupersetOf(["meshes/lod/rock_lod.nif", "textures/leaves.dds"]).ShouldBeTrue("a later run is made from the same");
        looked.Files.Count.ShouldBeGreaterThan(0);
        Changed(before).ShouldBeEmpty();

        Plugin(farRock: 2000);
        Run().Built.ShouldBe(1);
        Changed(before).ShouldContain(DistantSkyrim.Far, StringComparer.OrdinalIgnoreCase);
        Changed(before).ShouldAllBe(f => f.EndsWith(".8.0.bto", StringComparison.OrdinalIgnoreCase));

        Run(new(Terrain: false));
        Made().Keys.ShouldNotContain(f => f.EndsWith(".btr", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void ALooseFileWinsOverAnArchiveAndTheFirstLooseOneOverTheOthers()
    {
        Run();
        var gray = Made();

        _files.Add(Loose("top", 200));
        _files.Add(Loose("bottom", 20));
        Run().Built.ShouldBe(1);
        var light = Made();
        Changed(gray).ShouldNotBeEmpty();

        _files.RemoveAll(f => f.Path == Texture);
        _files.Add(Loose("top", 200));
        _files.Add(Loose("bottom", 40));
        Run();
        Changed(light).ShouldBeEmpty("one that the game does not take changes nothing drawn");
    }

    [Fact]
    public void ANewModelForFarAwayIsFound()
    {
        Run();
        _files.Add(new("meshes/lod/other_lod.nif", _tree.File("new/other_lod.nif", DistantSkyrim.Files["Meshes/LOD/Rock_lod.nif"])));

        Run().Built.ShouldBe(1);
    }

    [Fact]
    public void AWorldNoPluginHasStopsIt() =>
        Should.Throw<LodFailedException>(() => Run(worlds: ["Elsewhere"])).Failure.ShouldBe(LodFailure.Stopped);

    private ModFile Loose(string mod, byte shade) => new(Texture, _tree.File($"{mod}/{Guid.NewGuid():N}.dds", DistantSkyrim.Dds((shade, shade, shade))), mod == "top" ? 0 : 1);

    private SkyrimLodReply Run(SkyrimLodSettings? settings = null, IReadOnlyList<string>? worlds = null)
    {
        _worlds.Clear();
        var run = _tree.Dir($"runs/{Guid.NewGuid():N}");
        return LodHelper.Run(
            new SkyrimLodRequest(
                [new("Test.esm", _tree.Path("Test.esm"))], [.. _files, new("Test.esm", _tree.Path("Test.esm"))], [new("World.bsa", _tree.Path("World.bsa"))], ["Top", "Bottom"], "", "", _tree.Dir("out"), _tree.Dir("trees"),
                worlds ?? [], settings ?? new()),
            run, _worlds.Add, null, _log, TestContext.Current.CancellationToken);
    }

    private Dictionary<string, byte[]> Made() => ((string[])["meshes", "textures"]).Select(f => _tree.Path("out/" + f)).Where(Directory.Exists)
        .SelectMany(f => Directory.EnumerateFiles(f, "*", SearchOption.AllDirectories))
        .ToDictionary(f => Path.GetRelativePath(_tree.Path("out"), f).Replace('\\', '/'), File.ReadAllBytes, StringComparer.OrdinalIgnoreCase);

    private List<string> Changed(Dictionary<string, byte[]> before) =>
        [.. Made().Where(f => !before.TryGetValue(f.Key, out var was) || !f.Value.AsSpan().SequenceEqual(was)).Select(f => f.Key)];

    private void Plugin(float farRock) => DistantSkyrim.Plugin(_tree.Path("Test.esm"), farRock);
}
