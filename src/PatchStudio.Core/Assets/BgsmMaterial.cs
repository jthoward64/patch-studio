// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text;

namespace PatchStudio.Core.Assets;

/// <summary>A Fallout 4 material file (<c>.bgsm</c>, or <c>.bgem</c> for effects), read up to its texture names as Outfit Studio reads it (<c>MaterialFile::Read</c>).</summary>
/// <param name="Diffuse">The colour texture, relative to <c>Textures</c>; an effect material's base texture.</param>
/// <param name="Normal">The normal map, relative to <c>Textures</c>.</param>
/// <param name="Alpha">The shape's alpha, as the material sets it.</param>
public sealed record BgsmMaterial(string? Diffuse, string? Normal, ShapeAlpha Alpha)
{
    private const uint Bgsm = 0x4D534742;
    private const uint Bgem = 0x4D454742;

    /// <returns>Null when it is not a material file or ends early.</returns>
    /// <param name="stream">The file.</param>
    public static BgsmMaterial? Read(Stream stream)
    {
        try
        {
            using var reader = new BinaryReader(stream, Encoding.UTF8, leaveOpen: true);
            var magic = reader.ReadUInt32();
            if (magic is not (Bgsm or Bgem))
            {
                return null;
            }
            var version = reader.ReadUInt32();
            reader.ReadBytes(4 + 8 + 8 + 4); // tiling, uv offset, uv scale, alpha
            var (enabled, source, destination) = (reader.ReadByte(), reader.ReadUInt32(), reader.ReadUInt32());
            var threshold = reader.ReadByte();
            var tested = reader.ReadByte() != 0;
            reader.ReadBytes(8 + 2 + 4); // depth, reflections, decal, sides, occluder; refraction and its power
            reader.ReadBytes(version < 10 ? 5 : 1); // environment mapping and its scale, or depth bias
            reader.ReadBytes(version >= 6 ? 2 : 1); // greyscale to palette, mask writes
            // blending is on in the standard, additive and multiplicative modes
            var blends = (enabled, source, destination) is (1, 6, 7) or (1, 6, 0) or (1, 4, 1);
            var diffuse = ReadString(reader);
            var second = ReadString(reader);
            if (magic == Bgem)
            {
                ReadString(reader); // environment map
                return new BgsmMaterial(diffuse, ReadString(reader), new ShapeAlpha(blends, tested, threshold));
            }
            return new BgsmMaterial(diffuse, second, new ShapeAlpha(blends, tested, threshold));
        }
        catch (EndOfStreamException)
        {
            return null;
        }
    }

    // length-prefixed, with a terminating null that is dropped
    private static string? ReadString(BinaryReader reader)
    {
        var length = reader.ReadUInt32();
        if (length is 0 or > 4096)
        {
            return null;
        }
        var text = Encoding.UTF8.GetString(reader.ReadBytes((int)length));
        text = text.IndexOf('\0', StringComparison.Ordinal) is >= 0 and var end ? text[..end] : text;
        return text.Length == 0 ? null : text.Replace('\\', '/');
    }
}
