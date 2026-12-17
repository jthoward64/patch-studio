// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Tools;

/// <summary>What a tool's output depends on: a layer of it is stale once any of it changes.</summary>
/// <param name="Records">Whether it reads records, so any change to the load order or to the Edits of the layers below counts.</param>
/// <param name="Files">Files in the data folder, there or not.</param>
/// <param name="Folders">Folders in the data folder, with every file under them.</param>
public sealed record ToolReads(bool Records, IReadOnlyCollection<string> Files, IReadOnlyCollection<string> Folders)
{
    /// <summary>A tool that reads records and whose other files are not told.</summary>
    public static ToolReads RecordsAlone { get; } = new(true, [], []);
}
