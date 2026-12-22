// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Security.Cryptography;

namespace PatchStudio.LipSync;

/// <summary>LipGenerator, which comes with Fallout 4's Creation Kit.</summary>
/// <param name="Path">Its <c>.exe</c>.</param>
public sealed record LipProgram(string Path)
{
    public const string FileName = "LipGenerator.exe";

    /// <summary>Where the Creation Kit puts it, in the game's folder.</summary>
    public const string InGame = "Tools/LipGen/LipGenerator/" + FileName;

    /// <summary>Whether what it needs is beside it.</summary>
    public bool IsWhole => File.Exists(SpeechData) && File.Exists(Decoder);

    /// <summary>What turns the game's audio into what it reads.</summary>
    internal string Decoder => Beside("ffmpeg.exe");

    /// <summary>What it knows speech from; without it beside it, it makes nothing.</summary>
    internal string SpeechData => Beside("FonixData.cdf");

    /// <summary>Tells it from any other version of it.</summary>
    public string Version()
    {
        using var content = File.OpenRead(Path);
        return Convert.ToHexStringLower(SHA256.HashData(content))[..16];
    }

    private string Beside(string file) => System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Path)!, file);
}
