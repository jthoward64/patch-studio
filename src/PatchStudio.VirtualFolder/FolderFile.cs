// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.VirtualFolder;

/// <summary>What is behind a file of a virtual folder.</summary>
/// <param name="Real">The file on disk with its content.</param>
/// <param name="Written">The last write time the folder shows for it; that of the file on disk when null.</param>
public sealed record FolderFile(string Real, DateTime? Written = null);
