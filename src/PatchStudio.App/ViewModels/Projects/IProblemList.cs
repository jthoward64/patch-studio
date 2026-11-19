// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using PatchStudio.Core.Projects;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>What the problems window lists and acts through.</summary>
internal interface IProblemList
{
    IReadOnlyList<ProblemRowViewModel> Problems { get; }

    /// <summary>Records a step on the project, as taking a rule back.</summary>
    ReactiveCommand<IReadOnlyList<ProjectAction>, Unit> Act { get; }
}
