// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.VirtualFolder;

/// <summary>What was looked at in a virtual folder, by path in it.</summary>
/// <param name="Read">The files it started with whose content was read.</param>
/// <param name="Missing">What was looked for and not there.</param>
/// <param name="Listed">The folders whose files were listed; empty text for the top one.</param>
public sealed record FolderReads(IReadOnlyList<string> Read, IReadOnlyList<string> Missing, IReadOnlyList<string> Listed);
