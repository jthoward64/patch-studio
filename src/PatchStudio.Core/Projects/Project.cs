// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Export;

namespace PatchStudio.Core.Projects;

/// <summary>What the user did to a modlist's records, and how to export it: what a project file stores.</summary>
/// <param name="ModlistId">The modlist the project patches.</param>
/// <param name="Actions">The user's actions, oldest first.</param>
public sealed record Project(Guid ModlistId, IReadOnlyList<ProjectAction> Actions)
{
    /// <summary>The writer ID chosen for each kind of Edit a patcher config export writes; a kind not listed is not exported.</summary>
    public IReadOnlyDictionary<EditType, string> Formats { get; init; } = new Dictionary<EditType, string>();

    /// <summary>The ID each keyword no plugin defines takes in a plugin export, by editor ID, given on the first export that needs it and kept.</summary>
    public IReadOnlyDictionary<string, uint> KeywordIds { get; init; } = new Dictionary<string, uint>(StringComparer.OrdinalIgnoreCase);

    /// <summary>The type each record the actions name was last found as, by FormKey, so opening the project looks for it there first.</summary>
    public IReadOnlyDictionary<FormKey, string> RecordTypes { get; init; } = new Dictionary<FormKey, string>();

    /// <summary>Whether the editor reads only plugins, leaving every installed framework config unread.</summary>
    public bool PluginsOnly { get; init; }

    /// <summary>Whether the projects hold the same actions, formats, keyword IDs and setting; <see cref="RecordTypes"/> are only where to look.</summary>
    public bool SameAs(Project other) =>
        Actions.SequenceEqual(other.Actions)
        && PluginsOnly == other.PluginsOnly
        && Formats.Count == other.Formats.Count
        && Formats.All(f => other.Formats.GetValueOrDefault(f.Key) == f.Value)
        && KeywordIds.Count == other.KeywordIds.Count
        && KeywordIds.All(k => other.KeywordIds.TryGetValue(k.Key, out var id) && id == k.Value);
}
