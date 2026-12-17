// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.DynDolod;

/// <summary>FasterNGIO.</summary>
/// <param name="Path">What starts it.</param>
public sealed record GrassProgram(string Path)
{
    public static string FileName { get; } = OperatingSystem.IsWindows() ? "FasterNGIO.exe" : "FasterNGIO";

    /// <summary>The folder it is in, with everything it needs.</summary>
    public string Folder => System.IO.Path.GetDirectoryName(Path)!;

    /// <summary>Tells it from any other version of it.</summary>
    public string Version() => ProgramFiles.Version(Path);
}
