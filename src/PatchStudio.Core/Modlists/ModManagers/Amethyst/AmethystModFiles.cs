// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Modlists.ModManagers.Amethyst;

/// <summary>A mod's per-file settings, keyed by path within the mod; Amethyst stores them lowercased.</summary>
internal sealed class AmethystModFiles
{
    public static readonly AmethystModFiles None = new();

    /// <summary>Files the user disabled.</summary>
    public HashSet<string> Excluded { get; } = [with(StringComparer.OrdinalIgnoreCase)];

    /// <summary>Files sent to the game root.</summary>
    public HashSet<string> Root { get; } = [with(StringComparer.OrdinalIgnoreCase)];

    /// <summary>Folders dropped from the start of a path, besides those dropped in every mod: a name as often as it comes, a path once.</summary>
    public HashSet<string> StripPrefixes { get; } = [with(StringComparer.OrdinalIgnoreCase)];
}
