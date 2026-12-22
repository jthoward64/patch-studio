// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Buffers.Binary;

namespace PatchStudio.Core.Voice;

/// <summary>Fallout 4's lip data: for each frame, how strongly each speech sound shapes the mouth, then gestures.</summary>
internal static class LipFile
{
    private const int HeaderSize = 12;
    // counted in the header's size but not in the file
    private const int Uncounted = 16;
    private const int FramesStart = 12;
    private const int Columns = 60;

    /// <summary>Whether any frame has a speech sound other than silence.</summary>
    /// <exception cref="InvalidDataException">It is not Fallout 4 lip data, or it is cut short.</exception>
    public static bool Speaks(ReadOnlySpan<byte> file) => Read(file).Frames.Any(f => f.Where((strength, sound) => strength > 0 && !SpeechSounds.IsSilence(sound)).Any());

    /// <summary>The frame it starts at, and how strong each of <see cref="SpeechSounds.Names"/> is in each frame.</summary>
    /// <exception cref="InvalidDataException">It is not Fallout 4 lip data, or it is cut short.</exception>
    public static (int Start, IReadOnlyList<float[]> Frames) Read(ReadOnlySpan<byte> file)
    {
        var data = Unpack(file);
        var count = BinaryPrimitives.ReadInt32LittleEndian(data);
        if (BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(8)) != SpeechSounds.Names.Count
            || count < 0 || FramesStart + ((long)count * Columns * sizeof(float)) != data.Length)
        {
            throw Damaged();
        }
        var frames = new float[count][];
        for (var frame = 0; frame < count; frame++)
        {
            frames[frame] = new float[SpeechSounds.Names.Count];
            for (var sound = 0; sound < SpeechSounds.Names.Count; sound++)
            {
                frames[frame][sound] = BinaryPrimitives.ReadSingleLittleEndian(data.AsSpan(FramesStart + (((frame * Columns) + sound) * sizeof(float))));
            }
        }
        return (BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(4)), frames);
    }

    // a zero byte is followed by how many zeros it stands for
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
