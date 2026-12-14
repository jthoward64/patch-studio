// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Projects;

/// <summary>A layer of the project made by hand: the user's actions, written by one target.</summary>
/// <param name="Id">Stable for the layer's life; names its file.</param>
/// <param name="Name">What the user calls it.</param>
/// <param name="Target">The ID of the writer that writes it, such as <see cref="Export.EspWriter.Id"/>.</param>
/// <param name="Actions">The actions, oldest first.</param>
public sealed record RulesLayer(string Id, string Name, string Target, IReadOnlyList<ProjectAction> Actions)
{
    /// <inheritdoc/>
    public bool Equals(RulesLayer? other) =>
        other is not null && Id == other.Id && Name == other.Name && Target == other.Target && Actions.SequenceEqual(other.Actions);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Id, Name, Target, Actions.Count);
}
