// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract;

/// <summary>The archives in the data folder: those the game loads and those it does not.</summary>
/// <param name="Loaded">The archives the game loads, lowest priority first: those its INIs list, then each active plugin's.</param>
/// <param name="Unloaded">The archives in the data folder that neither an INI list nor an active plugin's name brings in, by name.</param>
public sealed record ArchiveListing(IReadOnlyList<LoadedArchive> Loaded, IReadOnlyList<string> Unloaded);
