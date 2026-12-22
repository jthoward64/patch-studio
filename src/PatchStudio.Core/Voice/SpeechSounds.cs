// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text;

namespace PatchStudio.Core.Voice;

/// <summary>The speech sounds Fallout 4's lip data has a column each for, in order.</summary>
internal static class SpeechSounds
{
    /// <summary>As LipGenerator knows them: it leaves out, without an error, a sound named in any other case.</summary>
    public static IReadOnlyList<string> Names { get; } =
    [
        "IY", "IH", "EH", "EY", "AE", "AA", "AW", "AY", "AH", "AO", "OY", "OW", "UH", "UW", "ER", "AX", "S", "SH", "Z", "ZH", "F", "TH",
        "V", "DH", "M", "N", "NG", "L", "R", "W", "Y", "HH", "B", "D", "JH", "G", "P", "T", "K", "CH", "SIL", "SHORTSIL", "FLAP",
    ];

    public static bool IsSilence(int sound) => Names[sound] is "SIL" or "SHORTSIL";

    /// <summary>A phoneme map file for LipGenerator giving each sound its own column.</summary>
    public static byte[] Map()
    {
        using var file = new MemoryStream();
        using var writer = new BinaryWriter(file, Encoding.ASCII);
        writer.Write(Names.Count);
        for (var sound = 0; sound < Names.Count; sound++)
        {
            writer.Write(Encoding.ASCII.GetBytes(Names[sound]));
            writer.Write((byte)0);
            for (var column = 0; column < Names.Count; column++)
            {
                writer.Write(column == sound ? 1f : 0f);
            }
        }
        writer.Flush();
        return file.ToArray();
    }
}
