// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Contract;

/// <summary>What a plugin's header says.</summary>
/// <param name="Masters">Its masters in order.</param>
/// <param name="Light">Whether it loads as a light plugin: flagged so, or an <c>.esl</c>.</param>
/// <param name="Version">The header's version, such as 1.71.</param>
/// <param name="FormVersion">The form version it was saved with, such as 44; null where the game has none.</param>
public sealed record PluginHeader(IReadOnlyList<ModKey> Masters, bool Light, float Version, short? FormVersion)
{
    /// <inheritdoc/>
    public bool Equals(PluginHeader? other) =>
        other is not null && Light == other.Light && Version.Equals(other.Version) && FormVersion == other.FormVersion && Masters.SequenceEqual(other.Masters);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Light, Version, FormVersion);
}
