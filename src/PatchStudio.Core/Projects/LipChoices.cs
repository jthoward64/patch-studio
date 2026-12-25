// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Projects;

namespace PatchStudio.Core.Projects;

/// <summary>Which mods' voice files a LipGenerator layer makes lip data for.</summary>
public sealed record LipChoices : ILayerSettings
{
    /// <summary>None.</summary>
    public static LipChoices None { get; } = new();

    /// <summary>The names of the mods, and of the game's own folder, in any case.</summary>
    public IReadOnlySet<string> Mods
    {
        get;
        init => field = value.ToHashSet(StringComparer.OrdinalIgnoreCase);
    } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    /// <summary>Whether it makes it too for the voice files the project's other layers make.</summary>
    public bool Own { get; init; }

    ToolKind? ILayerSettings.Tool => ToolKind.LipGenerator;

    FileBuild ILayerSettings.Built => FileBuild.Apart;

    /// <inheritdoc/>
    public bool Equals(LipChoices? other) => other is not null && Own == other.Own && Mods.SetEquals(other.Mods);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Mods.Count, Own);
}
