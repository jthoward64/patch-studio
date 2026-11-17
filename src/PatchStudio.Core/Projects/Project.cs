// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Export;

namespace PatchStudio.Core.Projects;

/// <summary>What the user did to a modlist's records, and how to export it: what a project file stores.</summary>
/// <param name="ModlistId">The modlist the project patches.</param>
/// <param name="Actions">The user's actions, oldest first.</param>
public sealed record Project(Guid ModlistId, IReadOnlyList<ProjectAction> Actions)
{
    /// <summary>The writer ID chosen for each kind of Edit a patcher config export writes; a kind not listed is not exported.</summary>
    public IReadOnlyDictionary<EditType, string> Formats { get; init; } = new Dictionary<EditType, string>();

    /// <summary>Whether the projects hold the same actions and formats.</summary>
    public bool SameAs(Project other) =>
        Actions.SequenceEqual(other.Actions)
        && Formats.Count == other.Formats.Count
        && Formats.All(f => other.Formats.GetValueOrDefault(f.Key) == f.Value);
}
