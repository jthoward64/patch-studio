// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using NiflySharp;
using PatchStudio.Core.Assets;
using Shouldly;

namespace PatchStudio.EndToEnd.Tests.Coverage;

public sealed class NifCacheTests
{
    private const string Mesh = "Meshes/test/leggings/leggings.nif";

    [Fact]
    public void ReadersOfOneMeshShareOneParse()
    {
        using var tree = new TempTree();
        var (session, _) = Fallout4Wearers.Open(tree, "cbbe", "zex");

        var first = NifCache.Use(session.Modlist, Mesh, file => file);
        var second = NifCache.Use(session.Modlist, Mesh.ToUpperInvariant(), file => file);

        first.ShouldNotBeNull();
        second.ShouldBeSameAs(first);
        NifGeometry.Read(first).Count.ShouldBeGreaterThan(0);
    }

    [Fact]
    public void AMeshTheDataFolderLacksReadsAsTheDefault()
    {
        using var tree = new TempTree();
        var (session, _) = Fallout4Wearers.Open(tree, "cbbe", "zex");

        NifCache.Use<NifFile>(session.Modlist, "Meshes/missing.nif", file => file).ShouldBeNull();
        NifCache.Use(session.Modlist, "Meshes/missing.nif", file => (float?)1).ShouldBeNull();
    }
}
