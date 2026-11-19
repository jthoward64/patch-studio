// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Core.Modlists.ModManagers;

/// <param name="Profile">The Amethyst profile, whose state and config both lack the game's folder.</param>
public sealed record NoGamePath(string Profile) : Problem;

/// <param name="Ini">The mod manager's INI file.</param>
/// <param name="Key">The key it lacks.</param>
public sealed record IniKeyMissing(string Ini, string Key) : Problem;

/// <summary>A Windows path on a drive other than <c>Z:</c> with no Wine prefix to find the drive in.</summary>
public sealed record DriveNeedsPrefix(char Drive) : Problem;

/// <param name="Name">The name the mod manager gives the game.</param>
public sealed record UnsupportedGame(string Name) : Problem;
