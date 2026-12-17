// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Tools;

/// <summary>A version of a program PatchStudio was tested with, to download from where its authors publish it.</summary>
/// <param name="Name">The program's name.</param>
/// <param name="Version">The version, as its authors name it.</param>
/// <param name="File">Its archive: a <c>.zip</c> or <c>.tar.zst</c>.</param>
/// <param name="Size">The archive's length.</param>
/// <param name="Sha256">The archive's checksum, in lower case.</param>
/// <param name="Program">The name of the file that starts it.</param>
public sealed record ToolDownload(string Name, string Version, Uri File, long Size, string Sha256, string Program)
{
    public static ToolDownload PgPatcher { get; } = new(
        "PGPatcher", "2.6.0", new("https://github.com/hakasapl/PGPatcher/releases/download/2.6.0/PGPatcher-2.6.0.zip"), 99215574,
        "8a9d964db4b2358adb4506e51367d71c9ab760aede6a37f64aab20cdbaea8ed3", "PGPatcher.exe");

    /// <summary>BodySlide for Linux.</summary>
    public static ToolDownload BodySlide { get; } = new(
        "BodySlide", "6.0.0",
        new("https://github.com/ChrisDKN/BodySlide-and-Outfit-Studio-Appimage/releases/download/v6.0.0-Appimage.1/BodySlide-and-Outfit-Studio-6.0.0-Appimage.1-x86_64.tar.zst"), 65374993,
        "85bc7dde4611141c4b5daed9670a74368256e07336f9edcf8a773071e9a2c730", "BodySlide");
}
