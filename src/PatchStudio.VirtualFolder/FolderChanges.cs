// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.VirtualFolder;

/// <summary>What was done to a virtual folder's files.</summary>
/// <param name="Written">Where the content of each file created, written to or moved there is on disk, by its path in the folder.</param>
/// <param name="Deleted">The files the folder started with that are no longer at their path in it.</param>
public sealed record FolderChanges(IReadOnlyDictionary<string, string> Written, IReadOnlyList<string> Deleted);
