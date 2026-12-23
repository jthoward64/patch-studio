// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.VoiceSynth;

/// <summary>A plugin with silent lines.</summary>
/// <param name="Plugin">The plugin.</param>
/// <param name="Lines">How many of them have words to say.</param>
/// <param name="Player">How many of those only the player says.</param>
/// <param name="IsGame">Whether it is the game's own.</param>
public sealed record SilentPlugin(ModKey Plugin, int Lines, int Player, bool IsGame);
