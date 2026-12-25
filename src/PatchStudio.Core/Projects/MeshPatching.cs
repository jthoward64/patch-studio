// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Projects;

namespace PatchStudio.Core.Projects;

/// <summary>How a PGPatcher layer patches meshes; anything it does not say is as PGPatcher has it.</summary>
public sealed record MeshPatching : ILayerSettings
{
    /// <summary>PGPatcher as it comes.</summary>
    public static MeshPatching Default { get; } = new();

    /// <summary>Whether each switch the user set is on.</summary>
    public IReadOnlyDictionary<MeshOption, bool> Options { get; init; } = new Dictionary<MeshOption, bool>();

    /// <summary>The only meshes patched, as paths with <c>*</c>; every one when empty, null for PGPatcher's own list.</summary>
    public IReadOnlyList<string>? Only { get; init; }

    /// <summary>Meshes never patched, as paths with <c>*</c>; null for PGPatcher's own list.</summary>
    public IReadOnlyList<string>? Never { get; init; }

    /// <summary>The mods not taken in mod order, each once, applied in turn.</summary>
    public IReadOnlyList<PlacedMod> Mods { get; init; } = [];

    ToolKind? ILayerSettings.Tool => ToolKind.PgPatcher;

    FileBuild ILayerSettings.Built => FileBuild.Together;

    /// <inheritdoc/>
    public bool Equals(MeshPatching? other) =>
        other is not null && Options.Count == other.Options.Count && Options.All(o => other.Options.TryGetValue(o.Key, out var on) && on == o.Value)
        && Same(Only, other.Only) && Same(Never, other.Never) && Mods.SequenceEqual(other.Mods);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Options.Count, Only?.Count, Never?.Count, Mods.Count);

    private static bool Same(IReadOnlyList<string>? one, IReadOnlyList<string>? other) => one is null ? other is null : other is not null && one.SequenceEqual(other);
}
