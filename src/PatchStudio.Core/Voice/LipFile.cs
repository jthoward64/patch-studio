// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Buffers.Binary;

namespace PatchStudio.Core.Voice;

/// <summary>Fallout 4's lip data, by frame, packed; as <see cref="LipLayout"/> has it.</summary>
internal static class LipFile
{
    /// <summary>How much of the file <see cref="LayoutOf"/> needs.</summary>
    public const int HeaderSize = 12;

    // counted in the header's size but not in the file
    private const int Uncounted = 16;
    private const int FramesStart = 12;
    private const int Shapes = 16;
    // what the header's flags are for each
    private const int SoundsFlags = 0xD;
    private const int ShapesFlags = 0x9;

    /// <summary>What its frames hold.</summary>
    /// <param name="start">Its first <see cref="HeaderSize"/> bytes.</param>
    public static LipLayout LayoutOf(ReadOnlySpan<byte> start) =>
        start.Length < HeaderSize || BinaryPrimitives.ReadInt32LittleEndian(start) != 1 ? LipLayout.Other : BinaryPrimitives.ReadInt32LittleEndian(start[8..]) switch
        {
            SoundsFlags => LipLayout.Sounds,
            ShapesFlags => LipLayout.Shapes,
            _ => LipLayout.Other,
        };

    /// <summary>Whether any frame moves the mouth.</summary>
    /// <exception cref="InvalidDataException">It is no lip data of <see cref="LipLayout.Sounds"/> or <see cref="LipLayout.Shapes"/>, or it is cut short.</exception>
    public static bool Speaks(ReadOnlySpan<byte> file)
    {
        var sounds = LayoutOf(file) == LipLayout.Sounds;
        return Read(file).Frames.Any(f => f.Where((strength, column) => strength > 0 && !(sounds && SpeechSounds.IsSilence(column))).Any());
    }

    /// <summary>The frame it starts at, and how strong each sound or shape is in each frame.</summary>
    /// <exception cref="InvalidDataException">It is no lip data of <see cref="LipLayout.Sounds"/> or <see cref="LipLayout.Shapes"/>, or it is cut short.</exception>
    public static (int Start, IReadOnlyList<float[]> Frames) Read(ReadOnlySpan<byte> file)
    {
        var targets = LayoutOf(file) switch
        {
            LipLayout.Sounds => SpeechSounds.Names.Count,
            LipLayout.Shapes => Shapes,
            _ => throw Damaged(),
        };
        var data = Unpack(file);
        var count = BinaryPrimitives.ReadInt32LittleEndian(data);
        var floats = (data.Length - FramesStart) / sizeof(float);
        // gestures take up the columns after
        if (BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(8)) != targets || count <= 0 || floats % count != 0 || (floats / count is var columns && columns < targets)
            || FramesStart + (floats * sizeof(float)) != data.Length)
        {
            throw Damaged();
        }
        var frames = new float[count][];
        for (var frame = 0; frame < count; frame++)
        {
            frames[frame] = new float[targets];
            for (var column = 0; column < targets; column++)
            {
                frames[frame][column] = BinaryPrimitives.ReadSingleLittleEndian(data.AsSpan(FramesStart + (((frame * columns) + column) * sizeof(float))));
            }
        }
        return (BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(4)), frames);
    }

    /// <summary>The lip data LipGenerator makes without a map, which has the 16 shapes in the first of as many columns as there are sounds, with those alone.</summary>
    /// <exception cref="InvalidDataException">It is no lip data of <see cref="LipLayout.Sounds"/>, or it is cut short.</exception>
    public static byte[] ShapesOf(ReadOnlySpan<byte> file)
    {
        var (start, frames) = LayoutOf(file) == LipLayout.Sounds ? Read(file) : throw Damaged();
        var data = new byte[FramesStart + (frames.Count * Shapes * sizeof(float))];
        BinaryPrimitives.WriteInt32LittleEndian(data, frames.Count);
        BinaryPrimitives.WriteInt32LittleEndian(data.AsSpan(4), start);
        BinaryPrimitives.WriteInt32LittleEndian(data.AsSpan(8), Shapes);
        for (var frame = 0; frame < frames.Count; frame++)
        {
            for (var shape = 0; shape < Shapes; shape++)
            {
                BinaryPrimitives.WriteSingleLittleEndian(data.AsSpan(FramesStart + (((frame * Shapes) + shape) * sizeof(float))), frames[frame][shape]);
            }
        }
        return Pack(data, ShapesFlags);
    }

    // zeros are one zero byte, then how many
    private static byte[] Pack(ReadOnlySpan<byte> data, int flags)
    {
        using var file = new MemoryStream();
        using var writer = new BinaryWriter(file);
        writer.Write(1);
        writer.Write(data.Length + Uncounted);
        writer.Write(flags);
        while (!data.IsEmpty)
        {
            var zeros = data.IndexOfAnyExcept((byte)0) is var next && next < 0 ? data.Length : next;
            if (zeros == 0)
            {
                writer.Write(data[0]);
                data = data[1..];
                continue;
            }
            zeros = Math.Min(zeros, ushort.MaxValue);
            writer.Write((byte)0);
            writer.Write((ushort)zeros);
            data = data[zeros..];
        }
        writer.Flush();
        return file.ToArray();
    }

    private static byte[] Unpack(ReadOnlySpan<byte> file)
    {
        if (file.Length < HeaderSize || BinaryPrimitives.ReadInt32LittleEndian(file) != 1)
        {
            throw Damaged();
        }
        var size = BinaryPrimitives.ReadInt32LittleEndian(file[4..]) - Uncounted;
        using var data = new MemoryStream();
        for (var i = HeaderSize; i < file.Length; i++)
        {
            if (file[i] != 0)
            {
                data.WriteByte(file[i]);
                continue;
            }
            if (i + 2 >= file.Length)
            {
                throw Damaged();
            }
            data.SetLength(data.Length + BinaryPrimitives.ReadUInt16LittleEndian(file[(i + 1)..]));
            data.Position = data.Length;
            i += 2;
        }
        return data.Length == size && size >= FramesStart ? data.ToArray() : throw Damaged();
    }

    private static InvalidDataException Damaged() => new("Not whole Fallout 4 lip data.");
}
