// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Pandora;

/// <summary>A behavior patch in the modlist, in Nemesis' format or Pandora's.</summary>
/// <param name="Code">What tells it from others, in any case.</param>
/// <param name="Name">Its name.</param>
/// <param name="Author">Who made it.</param>
/// <param name="Mod">The mod it is in; null for the game's own folder.</param>
/// <param name="Folder">Its folder in the data folder.</param>
/// <param name="Info">The file on disk that says what it is, also when the mod manager leaves that file out of the data folder.</param>
/// <param name="HasCode">Whether it comes with a program of its own, which is never run, so it cannot be applied.</param>
public sealed record BehaviorPatch(string Code, string Name, string Author, string? Mod, string Folder, string Info, bool HasCode);
