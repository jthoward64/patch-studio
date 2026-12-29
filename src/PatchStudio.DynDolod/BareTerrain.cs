// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.DynDolod;

/// <summary>A world with parts of its terrain left out, as no texture for far away is installed for them.</summary>
/// <param name="World">Its editor ID.</param>
/// <param name="Tiles">How many tiles were left out.</param>
/// <param name="Of">Of how many.</param>
public sealed record BareTerrain(string World, int Tiles, int Of);
