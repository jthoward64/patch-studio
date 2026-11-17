// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.GameSetup;

/// <summary>A file as the game sees it.</summary>
/// <param name="Path">Relative to the data folder, <c>/</c> separated.</param>
/// <param name="Source">The loose file or archive entry that wins this path.</param>
public sealed record GameFile(string Path, FileSource Source);
