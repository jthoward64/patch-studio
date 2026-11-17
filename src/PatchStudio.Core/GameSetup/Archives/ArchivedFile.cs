// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.GameSetup.Archives;

/// <summary>A file inside an archive the game loads.</summary>
/// <param name="Path">Relative to the data folder, <c>/</c> separated.</param>
/// <param name="Archive">The archive that wins this path.</param>
public sealed record ArchivedFile(string Path, DataFile Archive);
