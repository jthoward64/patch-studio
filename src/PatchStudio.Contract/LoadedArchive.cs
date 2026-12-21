// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract;

/// <summary>An archive the game loads.</summary>
/// <param name="Name">Its file name in the data folder.</param>
/// <param name="Textures">Whether the game counts it as a texture archive, as Fallout 4 does its DX10 BA2s; general otherwise.</param>
/// <param name="Version">A BA2's format version; null for a BSA, or when unread.</param>
public sealed record LoadedArchive(string Name, bool Textures, uint? Version = null);
