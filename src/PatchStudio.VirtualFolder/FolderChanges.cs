// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.VirtualFolder;

/// <summary>What was done to a virtual folder's files.</summary>
/// <param name="Written">Each file created, written to or moved there, by its path in the folder.</param>
/// <param name="Deleted">The files the folder started with that are no longer at their path in it.</param>
public sealed record FolderChanges(IReadOnlyDictionary<string, FolderFile> Written, IReadOnlyList<string> Deleted);
