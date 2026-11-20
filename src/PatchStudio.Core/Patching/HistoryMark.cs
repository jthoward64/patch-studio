// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <summary>An <see cref="ActionHistory"/> as it stood, to go back to.</summary>
/// <param name="Done">The steps done, oldest first.</param>
/// <param name="Undone">The steps undone, the next to redo first.</param>
public sealed record HistoryMark(IReadOnlyList<IReadOnlyList<ProjectAction>> Done, IReadOnlyList<IReadOnlyList<ProjectAction>> Undone);
