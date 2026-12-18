// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Contract;

/// <summary>The records a plugin makes anew, not overrides of its masters' records.</summary>
/// <param name="Plugin">The plugin.</param>
/// <param name="Count">How many.</param>
/// <param name="Lowest">The lowest form ID among them, without its plugin's index; null with none.</param>
/// <param name="Highest">The highest one; null with none.</param>
public sealed record NewForms(ModKey Plugin, int Count, uint? Lowest, uint? Highest);
