// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;

namespace PatchStudio.ViewModels.Traits;

/// <summary>Records as one undo step the actions <paramref name="plan"/> works out from the shown records' Trait states, by qualified name, as the
/// change finds them, after every change asked before it.</summary>
/// <param name="plan">Runs off the UI thread.</param>
internal delegate void PlanOnStates(Func<IReadOnlyDictionary<string, TraitState>, IReadOnlyList<ProjectAction>> plan);
