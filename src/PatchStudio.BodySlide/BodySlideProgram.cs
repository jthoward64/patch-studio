// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Security.Cryptography;

namespace PatchStudio.BodySlide;

/// <summary>An installed native BodySlide.</summary>
/// <param name="Path">What starts it.</param>
public sealed record BodySlideProgram(string Path)
{
    /// <summary>Tells it from any other build of it, as another may build differently.</summary>
    public string Version()
    {
        // a portable one is started by a script
        var real = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Path)!, "shared", "bin", "BodySlide");
        using var content = File.OpenRead(File.Exists(real) ? real : Path);
        return Convert.ToHexStringLower(SHA256.HashData(content))[..16];
    }

    /// <summary>The one a mod manager installed; null when none did.</summary>
    /// <param name="config">The folder of Amethyst's settings; null when there is none.</param>
    public static BodySlideProgram? Find(string? config) =>
        config is not null && System.IO.Path.Combine(config, "tools", "BodySlide-Linux", "current", "BodySlide") is var path && File.Exists(path) ? new(path) : null;
}
