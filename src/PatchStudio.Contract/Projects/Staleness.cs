// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.Projects;

/// <summary>Why a generated layer no longer says what running it again would.</summary>
public enum StaleReason
{
    /// <summary>What made it is a different version now, or gone.</summary>
    Generator,

    /// <summary>The load order changed: a plugin added, taken out, moved or changed.</summary>
    LoadOrder,

    /// <summary>The Edits the layers below make on records of the types it read changed.</summary>
    Records,

    /// <summary>A file it read, a folder it listed, or a rule file installed for a framework that changes records of the types it read changed, appeared
    /// or went away.</summary>
    Files,

    /// <summary>The layer's own settings changed since it ran.</summary>
    Settings,

    /// <summary>The project's plugin has another name now than the one its files were made for.</summary>
    PluginName,
}

/// <summary>Whether a generated layer is stale, and why.</summary>
/// <param name="Reasons">Why, each once; none when it is not stale.</param>
public sealed record Staleness(IReadOnlyList<StaleReason> Reasons)
{
    /// <summary>Why the program building a tool's layer would build it again, in its own words; none when it would not.</summary>
    public IReadOnlyList<string> Build { get; init; } = [];

    /// <inheritdoc/>
    public bool Equals(Staleness? other) => other is not null && Reasons.SequenceEqual(other.Reasons) && Build.SequenceEqual(other.Build, StringComparer.Ordinal);

    /// <inheritdoc/>
    public override int GetHashCode() => Reasons.Count;

    /// <summary>A layer that is not stale.</summary>
    public static Staleness Fresh { get; } = new([]);

    /// <summary>Whether running it again would say something else.</summary>
    public bool Stale => Reasons.Count > 0 || Build.Count > 0;
}
