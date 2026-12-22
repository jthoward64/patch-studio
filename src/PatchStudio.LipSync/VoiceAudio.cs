// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Buffers.Binary;

namespace PatchStudio.LipSync;

/// <summary>What of a sound file's header matters to decoding it.</summary>
internal static class VoiceAudio
{
    private const int ChunksStart = 12;
    private const int ChunkHeader = 8;
    private const int FormatSize = 16;
    private const int Wma2 = 0x161;

    /// <summary>How many samples the Creation Kit's decoder puts before the sound: a WMA stream's first two frames.</summary>
    /// <param name="audio">A <c>.wav</c> or <c>.xwm</c> file.</param>
    /// <exception cref="InvalidDataException">It is neither.</exception>
    public static int Padding(ReadOnlySpan<byte> audio)
    {
        if (audio.StartsWith("RIFF"u8))
        {
            for (long at = ChunksStart; at + ChunkHeader + FormatSize <= audio.Length;)
            {
                var chunk = audio[(int)at..];
                if (chunk.StartsWith("fmt "u8))
                {
                    var format = chunk[ChunkHeader..];
                    return BinaryPrimitives.ReadUInt16LittleEndian(format) == Wma2 ? 2 * Frame(BinaryPrimitives.ReadUInt32LittleEndian(format[4..])) : 0;
                }
                var size = BinaryPrimitives.ReadUInt32LittleEndian(chunk[4..]);
                at += ChunkHeader + (long)size + (size % 2);
            }
        }
        throw new InvalidDataException("Not a .wav or .xwm sound file.");
    }

    // as FFmpeg's ff_wma_get_frame_len_bits has it for version 2
    private static int Frame(uint rate) => rate switch
    {
        <= 16000 => 512,
        <= 22050 => 1024,
        _ => 2048,
    };
}
