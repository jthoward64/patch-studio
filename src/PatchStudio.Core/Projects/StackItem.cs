// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Projects;

/// <summary>A place in the project's layer stack, lowest first.</summary>
public closed record StackItem;

/// <param name="Layer">The layer's ID.</param>
/// <param name="Enabled">Whether it counts anywhere: shown, exported and seen by the layers above.</param>
public sealed record LayerItem(string Layer, bool Enabled = true) : StackItem;

/// <param name="Name">What the user calls the folder.</param>
/// <param name="Items">What it holds, lowest first.</param>
public sealed record FolderItem(string Name, IReadOnlyList<StackItem> Items) : StackItem
{
    /// <inheritdoc/>
    public bool Equals(FolderItem? other) => other is not null && Name == other.Name && Items.SequenceEqual(other.Items);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Name, Items.Count);
}
