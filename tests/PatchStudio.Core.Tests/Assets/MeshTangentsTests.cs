// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Assets;
using Shouldly;

namespace PatchStudio.Core.Tests.Assets;

public sealed class MeshTangentsTests
{
    [Fact]
    public void TangentsFollowTheUvAxesAlongTheSurface()
    {
        var quad = new MeshPart(
            "Quad",
            new float[] { 0, 0, 0, 1, 0, 0, 1, 1, 0, 0, 1, 0 },
            new float[] { 0, 0, 1, 0, 0, 1, 0, 0, 1, 0, 0, 1 },
            new float[] { 0, 0, 1, 0, 1, 1, 0, 1 },
            new uint[] { 0, 1, 2, 0, 2, 3 },
            new NifShape("Quad", [], null));

        var (tangents, bitangents) = MeshTangents.Of(quad);

        tangents.ShouldBe([1, 0, 0, 1, 0, 0, 1, 0, 0, 1, 0, 0], tolerance: 1e-5);
        bitangents.ShouldBe([0, 1, 0, 0, 1, 0, 0, 1, 0, 0, 1, 0], tolerance: 1e-5);
    }
}
