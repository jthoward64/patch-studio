// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Patching;

/// <summary>Why a generated layer no longer says what running it again would.</summary>
public enum StaleReason
{
    /// <summary>What made it is a different version now, or gone.</summary>
    Generator,

    /// <summary>The load order changed, and the run read it whole.</summary>
    LoadOrder,

    /// <summary>A record it read changed: its winning plugin, that plugin, or the project's Edits on it in the layers below.</summary>
    Records,

    /// <summary>A file it read or a folder it listed changed, appeared or went away.</summary>
    Files,
}

/// <summary>Whether a generated layer is stale, why, and which of the records its run was asked about read what changed.</summary>
/// <param name="Reasons">Why, each once; none when it is not stale.</param>
/// <param name="Records">The records asked about whose reads changed; every one when the generator changed.</param>
public sealed record Staleness(IReadOnlyList<StaleReason> Reasons, IReadOnlyList<FormKey> Records)
{
    /// <summary>A layer that is not stale.</summary>
    public static Staleness Fresh { get; } = new([], []);

    public bool Stale => Reasons.Count > 0;
}
