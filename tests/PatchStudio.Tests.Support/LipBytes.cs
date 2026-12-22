// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Buffers.Binary;

namespace PatchStudio.Tests.Support;

/// <summary>Lip data in Fallout 4's packed form.</summary>
public static class LipBytes
{
    public const int Columns = 60;

    /// <param name="targets">The number of speech sounds it claims.</param>
    /// <param name="frames">The columns that are not zero in each frame.</param>
    public static byte[] Of(int targets, params IReadOnlyDictionary<int, float>[] frames)
    {
        ArgumentNullException.ThrowIfNull(frames);
        var data = new byte[12 + (frames.Length * Columns * sizeof(float))];
        BinaryPrimitives.WriteInt32LittleEndian(data, frames.Length);
        BinaryPrimitives.WriteInt32LittleEndian(data.AsSpan(4), -8);
        BinaryPrimitives.WriteInt32LittleEndian(data.AsSpan(8), targets);
        for (var frame = 0; frame < frames.Length; frame++)
        {
            foreach (var (column, value) in frames[frame])
            {
                BinaryPrimitives.WriteSingleLittleEndian(data.AsSpan(12 + (((frame * Columns) + column) * sizeof(float))), value);
            }
        }
        return Pack(data);
    }

    private static byte[] Pack(byte[] data)
    {
        using var file = new MemoryStream();
        using var writer = new BinaryWriter(file);
        writer.Write(1);
        writer.Write(data.Length + 16);
        writer.Write(13);
        for (var i = 0; i < data.Length;)
        {
            if (data[i] != 0)
            {
                writer.Write(data[i++]);
                continue;
            }
            var end = i;
            while (end < data.Length && data[end] == 0 && end - i < ushort.MaxValue)
            {
                end++;
            }
            writer.Write((byte)0);
            writer.Write((ushort)(end - i));
            i = end;
        }
        writer.Flush();
        return file.ToArray();
    }
}
