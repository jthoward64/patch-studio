// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text;
using PatchStudio.Core.Assets;
using Shouldly;

namespace PatchStudio.Core.Tests.Assets;

public sealed class BgsmMaterialTests
{
    [Theory]
    [InlineData(2u)]
    [InlineData(20u)]
    public void ReadsTheTexturesAndAlphaOfAnyVersion(uint version)
    {
        var material = BgsmMaterial.Read(new MemoryStream(Material("BGSM", version, (1, 6, 7), 100, true, @"Clothes\Suit_d.dds", "Clothes/Suit_n.dds", "spec.dds", "grey.dds")));

        material.ShouldBe(new BgsmMaterial("Clothes/Suit_d.dds", "Clothes/Suit_n.dds", new ShapeAlpha(true, true, 100)));
    }

    [Fact]
    public void AnEffectMaterialGivesItsBaseTextureAndNormalMap()
    {
        var material = BgsmMaterial.Read(new MemoryStream(Material("BGEM", 20, (0, 0, 0), 128, false, "glass.dds", "grey.dds", "env.dds", "glass_n.dds")));

        material.ShouldBe(new BgsmMaterial("glass.dds", "glass_n.dds", new ShapeAlpha(false, false, 128)));
    }

    [Fact]
    public void AFileThatIsNotAMaterialIsNone() => BgsmMaterial.Read(new MemoryStream("NOT A MATERIAL"u8.ToArray())).ShouldBeNull();

    private static byte[] Material(string magic, uint version, (byte Enabled, uint Source, uint Destination) blend, byte threshold, bool tested, params string[] textures)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(Encoding.ASCII.GetBytes(magic));
        writer.Write(version);
        writer.Write(new byte[4 + 8 + 8 + 4]);
        writer.Write(blend.Enabled);
        writer.Write(blend.Source);
        writer.Write(blend.Destination);
        writer.Write(threshold);
        writer.Write(tested ? (byte)1 : (byte)0);
        writer.Write(new byte[8 + 2 + 4]);
        writer.Write(new byte[version < 10 ? 5 : 1]);
        writer.Write(new byte[version >= 6 ? 2 : 1]);
        foreach (var texture in textures)
        {
            var bytes = Encoding.UTF8.GetBytes(texture + "\0");
            writer.Write((uint)bytes.Length);
            writer.Write(bytes);
        }
        return stream.ToArray();
    }
}
