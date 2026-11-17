// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.GameSetup.VirtualFiles;

/// <summary>A folder in the data folder, with the files and folders directly inside it.</summary>
/// <param name="Path">Relative to the data folder; <c>""</c> is the data folder.</param>
internal sealed record DataFolder(string Path)
{
    public Dictionary<string, GameFile> Files { get; } = [with(StringComparer.OrdinalIgnoreCase)];

    public Dictionary<string, DataFolder> Folders { get; } = [with(StringComparer.OrdinalIgnoreCase)];
}
