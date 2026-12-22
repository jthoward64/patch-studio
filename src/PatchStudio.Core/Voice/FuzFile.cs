// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Buffers.Binary;

namespace PatchStudio.Core.Voice;

/// <summary>A voice file holding its lip data and its xWMA audio in one.</summary>
internal static class FuzFile
{
    /// <summary>How much of a file tells whether it has lip data.</summary>
    public const int HeaderSize = 12;

    private const uint Version = 1;

    private static ReadOnlySpan<byte> Magic => "FUZE"u8;

    /// <param name="start">The file's first <see cref="HeaderSize"/> bytes, or more of it.</param>
    /// <exception cref="InvalidDataException">It is not a voice file of this kind.</exception>
    public static bool HasLip(ReadOnlySpan<byte> start) => start.Length >= HeaderSize ? LipSize(start) > 0 : throw Damaged();

    /// <summary>The audio as it is in the file.</summary>
    /// <exception cref="InvalidDataException">It is not a voice file of this kind, or it is cut short.</exception>
    public static ReadOnlyMemory<byte> Audio(ReadOnlyMemory<byte> file)
    {
        if (file.Length < HeaderSize)
        {
            throw Damaged();
        }
        var start = HeaderSize + (long)LipSize(file.Span);
        return start < file.Length ? file[(int)start..] : throw Damaged();
    }

    public static byte[] Join(ReadOnlySpan<byte> lip, ReadOnlySpan<byte> audio)
    {
        var file = new byte[HeaderSize + lip.Length + audio.Length];
        Magic.CopyTo(file);
        BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(4), Version);
        BinaryPrimitives.WriteInt32LittleEndian(file.AsSpan(8), lip.Length);
        lip.CopyTo(file.AsSpan(HeaderSize));
        audio.CopyTo(file.AsSpan(HeaderSize + lip.Length));
        return file;
    }

    private static uint LipSize(ReadOnlySpan<byte> header) =>
        header.StartsWith(Magic) && BinaryPrimitives.ReadUInt32LittleEndian(header[4..]) == Version
            ? BinaryPrimitives.ReadUInt32LittleEndian(header[8..])
            : throw Damaged();

    private static InvalidDataException Damaged() => new("Not a whole .fuz voice file.");
}
