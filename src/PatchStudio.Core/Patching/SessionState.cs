// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <summary>What a session's readers read without waiting on a change, published whole so they never pair parts of two changes.</summary>
/// <param name="Replay">The project's Edits as the actions produce them.</param>
/// <param name="EditVersion">Counts each change to <paramref name="Replay"/> and to what the frameworks make of it.</param>
/// <param name="Frameworks">The patchers and runtime frameworks.</param>
/// <param name="Project">The project, each layer with its actions now.</param>
/// <param name="ActiveLayer">The ID of the layer edits go into; null when the project has no layers.</param>
/// <param name="Actions">The actions <paramref name="Replay"/> replays: the enabled layers' in game order.</param>
/// <param name="CanUndo">Whether a step can be undone.</param>
/// <param name="CanRedo">Whether an undone step can be done again.</param>
/// <param name="FrameworksPending">Whether <paramref name="Frameworks"/> read the framework layers as an earlier change left them, the rebuild running.</param>
internal sealed record SessionState(
    ReplayResult Replay, long EditVersion, SessionFrameworks Frameworks, Project Project, string? ActiveLayer, IReadOnlyList<ProjectAction> Actions, bool CanUndo, bool CanRedo,
    bool FrameworksPending = false)
{
    /// <summary>The layer edits go into.</summary>
    public RulesLayer? Active => Project.Layers.FirstOrDefault(l => l.Id == ActiveLayer);
}
