// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Projects;

namespace PatchStudio.Core.Projects;

/// <summary>Which behavior patches a Pandora layer applies, and in what order; only what differs from all of them by name.</summary>
public sealed record BehaviorPatching : ILayerSettings
{
    /// <summary>Every patch, by name.</summary>
    public static BehaviorPatching Default { get; } = new();

    /// <summary>The codes of the patches left out, each once.</summary>
    public IReadOnlyList<string> Off { get; init; } = [];

    /// <summary>The codes of patches in the order they are applied, each once; those not among them come after by name. Null for all by name.</summary>
    public IReadOnlyList<string>? Order { get; init; }

    ToolKind? ILayerSettings.Tool => ToolKind.Pandora;

    FileBuild ILayerSettings.Built => FileBuild.Together;

    /// <inheritdoc/>
    public bool Equals(BehaviorPatching? other) =>
        other is not null && Off.ToHashSet(StringComparer.OrdinalIgnoreCase).SetEquals(other.Off)
        && (Order is null ? other.Order is null : other.Order is not null && Order.SequenceEqual(other.Order, StringComparer.OrdinalIgnoreCase));

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Off.Count, Order?.Count);
}
