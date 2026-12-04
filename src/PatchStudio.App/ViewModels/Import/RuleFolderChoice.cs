// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Import;

/// <summary>A folder a framework reads rule files from, offered for a picked file.</summary>
/// <param name="Path">Relative to the data folder.</param>
internal sealed record RuleFolderChoice(string Path)
{
    /// <summary>The folder's own name, as it shows on disk.</summary>
    public string Name { get; } = Path.Split('/')[^1];
}
