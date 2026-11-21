// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using NiflySharp.Blocks;
using PatchStudio.Core.Assets;
using Shouldly;

namespace PatchStudio.Core.Tests.Assets;

public sealed class NifShapesTests
{
    [Fact]
    public void EveryShapeOfAnOrdinaryArmorIsDrawn() =>
        NifShapes.Read(Open("skyrimse/outfits/guard/cuirassf_1.nif")).ShouldAllBe(s => s.Drawn);

    [Fact]
    public void AShapeWhoseLightingShaderHasNoAlphaIsNotDrawnAndTheOthersAre()
    {
        var file = NifFiles.Load(Open("skyrimse/outfits/guard/cuirassf_1.nif"));
        var shapes = file.GetShapes().ToList();
        shapes.Count.ShouldBeGreaterThan(1);
        var hidden = shapes.First(s => file.GetShader(s) is BSLightingShaderProperty);
        ((BSLightingShaderProperty)file.GetShader(hidden)!).Alpha = 0;

        var read = NifShapes.Read(file);

        read.Single(s => s.Name == hidden.Name?.String).Drawn.ShouldBeFalse();
        read.Where(s => s.Name != hidden.Name?.String).ShouldAllBe(s => s.Drawn);
    }

    [Theory]
    [InlineData("", null, false, false)]
    [InlineData("", null, true, true)]
    [InlineData("", "Armor/Raider/Raider.bgsm", false, true)]
    [InlineData("cloth.dds", null, false, true)]
    public void AShapeLeftWithNoTextureAndNoMaterialIsNotDrawnThoughSkinIs(string diffuse, string? material, bool skin, bool drawn) =>
        new NifShape("Shape", [diffuse, ""], material, Skin: skin).Textured().Drawn.ShouldBe(drawn);

    private static MemoryStream Open(string relative) => new(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "assets", relative)));
}
