// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Tests.Support;

/// <summary>A writer's files written into a folder laid out like the data folder, for a test to read back.</summary>
/// <param name="folder">The folder.</param>
public sealed class FolderFiles(string folder) : IWrittenFiles
{
    public void Write(string path, byte[] content)
    {
        var full = Path.Combine(folder, path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllBytes(full, content);
    }
}
