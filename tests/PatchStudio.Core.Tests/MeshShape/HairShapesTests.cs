// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Assets;
using PatchStudio.Core.MeshShape;
using Shouldly;

namespace PatchStudio.Core.Tests.MeshShape;

public sealed class HairShapesTests
{
    private static readonly Func<string, bool> HairChains = bone => bone.StartsWith("Hair", StringComparison.Ordinal);

    [Fact]
    public void AWigWeightedToTheHeadAndItsOwnChainsIsHair() =>
        HairShapes.Of(Part(hair: true, ["NPC Head [Head]", "Hair1", "NPC Spine2 [Spn2]"], [0, 0, 1, 1, 2]), HairChains).ShouldBeTrue();

    [Fact]
    public void ClothTintedWithTheHairShaderButWeightedToTheBodyIsNotHair() =>
        HairShapes.Of(Part(hair: true, ["NPC L Thigh [LThg]", "NPC L Calf [LClf]", "NPC Head [Head]"], [0, 0, 1, 1, 2]), HairChains).ShouldBeFalse();

    [Fact]
    public void AHoodWeightedToTheHeadIsNotHairWithoutTheHairShader() =>
        HairShapes.Of(Part(hair: false, ["NPC Head [Head]"], [0, 0, 0]), HairChains).ShouldBeFalse();

    private static MeshPart Part(bool hair, IReadOnlyList<string> bones, ushort[] vertexBones) =>
        new("Shape", new float[vertexBones.Length * 3], Array.Empty<float>(), Array.Empty<float>(), Array.Empty<uint>(), new NifShape("Shape", [], null, Hair: hair))
        {
            Bones = bones,
            VertexBones = vertexBones,
        };
}
