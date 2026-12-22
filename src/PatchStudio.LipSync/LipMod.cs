// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.LipSync;

/// <summary>A mod with voice files that have no lip data.</summary>
/// <param name="Name">Its name, as a layer's choices have it.</param>
/// <param name="IsGame">Whether it is the game's own folder.</param>
/// <param name="Files">How many of them lip data can be made for.</param>
/// <param name="LeftOut">How many it cannot be made for: the line has no words, or its speakers have no mouth LipGenerator can move.</param>
public sealed record LipMod(string Name, bool IsGame, int Files, int LeftOut);
