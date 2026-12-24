// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Modlists;

/// <summary>What a mod manager recorded about a mod. Everything but the name is optional.</summary>
/// <param name="Name">The mod's name in the mod manager.</param>
public sealed record ModMetadata(string Name)
{
    public int? NexusId { get; init; }

    public string? Version { get; init; }
}
