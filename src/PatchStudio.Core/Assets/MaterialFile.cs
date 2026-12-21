// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text;

namespace PatchStudio.Core.Assets;

/// <summary>What a Fallout 4 material file (<c>.bgsm</c>, or <c>.bgem</c> for effects) sets, read up to its texture names.</summary>
/// <param name="Effect">Whether it is an effect material.</param>
/// <param name="Version">Its format version; Fallout 4 reads up to 2.</param>
/// <param name="Alpha">The shape's alpha, as the material sets it.</param>
/// <param name="AnyBlend">Whether it blends its alpha in any mode, a custom one among them.</param>
/// <param name="Decal">Whether it is a decal.</param>
/// <param name="Textures">Its texture slots in file order, <c>/</c> separated, null where empty; fewer when the file ends early, and only the first four of
/// a later version's.</param>
internal sealed record MaterialFile(bool Effect, uint Version, ShapeAlpha Alpha, bool AnyBlend, bool Decal, IReadOnlyList<string?> Textures)
{
    private const uint Bgsm = 0x4D534742;
    private const uint Bgem = 0x4D454742;

    /// <summary>The latest format version Fallout 4 reads.</summary>
    public const uint LatestVersion = 2;

    /// <returns>Null when it is not a material file or ends before its textures.</returns>
    /// <param name="stream">The file.</param>
    public static MaterialFile? Read(Stream stream)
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
            reader.ReadBytes(4); // depth write and test, reflections
            var decal = reader.ReadByte() != 0;
            reader.ReadBytes(3 + 2 + 4); // sides, decal fade, occluder; refraction and its power
            reader.ReadBytes(version < 10 ? 5 : 1); // environment mapping and its scale, or depth bias
            reader.ReadBytes(version >= 6 ? 2 : 1); // greyscale to palette, mask writes
            // blending is on in the standard, additive and multiplicative modes
            var blends = (enabled, source, destination) is (1, 6, 7) or (1, 6, 0) or (1, 4, 1);
            var effect = magic == Bgem;
            return new(effect, version, new ShapeAlpha(blends, tested, threshold), enabled != 0, decal,
                Strings(reader, version > LatestVersion ? 4 : effect ? 5 : 9));
        }
        catch (EndOfStreamException)
        {
            return null;
        }
    }

    private static List<string?> Strings(BinaryReader reader, int count)
    {
        var strings = new List<string?>(count);
        try
        {
            while (strings.Count < count)
            {
                strings.Add(ReadString(reader));
            }
        }
        catch (EndOfStreamException)
        {
        }
        return strings;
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
