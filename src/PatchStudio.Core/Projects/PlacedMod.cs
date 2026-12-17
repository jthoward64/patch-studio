// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Projects;

/// <summary>A mod PGPatcher takes otherwise than the mod order has it.</summary>
/// <param name="Mod">The mod's name.</param>
/// <param name="Place">Where it goes instead.</param>
/// <param name="Other">The mod it goes by; null for an ignored one.</param>
public sealed record PlacedMod(string Mod, ModPlace Place, string? Other = null);
