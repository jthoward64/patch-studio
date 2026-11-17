// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.GameSetup.ModManagers.Amethyst;

/// <summary>A mod's per-file settings, keyed by path within the mod; Amethyst stores them lowercased.</summary>
internal sealed class AmethystModFiles
{
    public static readonly AmethystModFiles None = new();

    /// <summary>Files the user disabled.</summary>
    public HashSet<string> Excluded { get; } = [with(StringComparer.OrdinalIgnoreCase)];

    /// <summary>Files sent to the game root.</summary>
    public HashSet<string> Root { get; } = [with(StringComparer.OrdinalIgnoreCase)];

    /// <summary>Top folders dropped from files no routing rule claims.</summary>
    public HashSet<string> StripPrefixes { get; } = [with(StringComparer.OrdinalIgnoreCase)];
}
