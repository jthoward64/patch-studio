// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.IO.Compression;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace PatchStudio.Patchers.Kit;

/// <summary>
/// A learned model as its trainer writes it: four magic letters, the length of a JSON header, the header, then the arrays
/// the header's <c>arrays</c> lists one after another, little-endian.
/// </summary>
/// <param name="Header">The header.</param>
/// <param name="Arrays">The arrays by name: <c>float32</c> and <c>float16</c> read as float, <c>int16</c> as short,
/// <c>int32</c> as int and <c>int8</c> as sbyte.</param>
/// <param name="Id">A fingerprint of the file.</param>
public sealed record ModelFile(JsonElement Header, IReadOnlyDictionary<string, Array> Arrays, string Id)
{
    /// <summary>A model embedded gzipped in an assembly; null when it has none by that name.</summary>
    /// <param name="assembly">The assembly.</param>
    /// <param name="name">The resource's logical name.</param>
    /// <param name="magic">The letters the file starts with.</param>
    public static ModelFile? Embedded(Assembly assembly, string name, string magic)
    {
        using var stream = assembly.GetManifestResourceStream(name);
        if (stream is null)
        {
            return null;
        }
        using var plain = new GZipStream(stream, CompressionMode.Decompress);
        return Read(plain, magic);
    }

    /// <summary>Reads a model, not compressed.</summary>
    /// <param name="model">The model.</param>
    /// <param name="magic">The letters the file starts with.</param>
    public static ModelFile Read(Stream model, string magic)
    {
        using var buffer = new MemoryStream();
        model.CopyTo(buffer);
        ReadOnlySpan<byte> bytes = buffer.GetBuffer().AsSpan(0, (int)buffer.Length);
        if (bytes.Length < 8 || !bytes[..4].SequenceEqual(Encoding.ASCII.GetBytes(magic)))
        {
            throw new InvalidDataException($"not a {magic} model");
        }
        var length = MemoryMarshal.Read<int>(bytes[4..8]);
        var header = JsonElement.Parse(bytes.Slice(8, length));
        var at = 8 + length;
        Dictionary<string, Array> arrays = [with(StringComparer.Ordinal)];
        foreach (var array in header.GetProperty("arrays").EnumerateArray())
        {
            var type = array.GetProperty("type").GetString();
            var count = array.GetProperty("shape").EnumerateArray().Aggregate(1, (a, b) => a * b.GetInt32());
            var wide = type switch
            {
                "float32" or "int32" => 4,
                "int8" => 1,
                _ => 2,
            };
            var raw = bytes.Slice(at, count * wide);
            // little-endian as written, which is every platform the app runs on
            arrays[array.GetProperty("name").GetString()!] = type switch
            {
                "float32" => MemoryMarshal.Cast<byte, float>(raw).ToArray(),
                "float16" => Widen(MemoryMarshal.Cast<byte, Half>(raw)),
                "int16" => MemoryMarshal.Cast<byte, short>(raw).ToArray(),
                "int32" => MemoryMarshal.Cast<byte, int>(raw).ToArray(),
                "int8" => MemoryMarshal.Cast<byte, sbyte>(raw).ToArray(),
                _ => throw new InvalidDataException($"array type {type}"),
            };
            at += count * wide;
        }
        return new ModelFile(header, arrays, Convert.ToHexString(SHA256.HashData(bytes))[..16]);
    }

    /// <summary>A float array by name.</summary>
    /// <param name="name">Its name.</param>
    public float[] Floats(string name) => (float[])Arrays[name];

    private static float[] Widen(ReadOnlySpan<Half> halves)
    {
        var floats = new float[halves.Length];
        for (var i = 0; i < floats.Length; i++)
        {
            floats[i] = (float)halves[i];
        }
        return floats;
    }
}
