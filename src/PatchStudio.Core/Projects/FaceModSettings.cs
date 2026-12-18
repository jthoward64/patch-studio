// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Projects;

/// <summary>How the faces of one mod are taken.</summary>
public sealed record FaceModSettings
{
    /// <summary>As a mod is taken until the user changes it: merged, with the game's default fields.</summary>
    public static FaceModSettings Default { get; } = new();

    /// <summary>Whether the mod's plugin stays a master of the output rather than being merged into it.</summary>
    public bool KeepAsMaster { get; init; }

    /// <summary>Fields copied besides the game's defaults, by Mutagen's names.</summary>
    public IReadOnlySet<string> Added { get; init; } = new HashSet<string>(StringComparer.Ordinal);

    /// <summary>The game's default fields not copied.</summary>
    public IReadOnlySet<string> Removed { get; init; } = new HashSet<string>(StringComparer.Ordinal);

    /// <inheritdoc/>
    public bool Equals(FaceModSettings? other) => other is not null && KeepAsMaster == other.KeepAsMaster && Added.SetEquals(other.Added) && Removed.SetEquals(other.Removed);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(KeepAsMaster, Added.Count, Removed.Count);
}
