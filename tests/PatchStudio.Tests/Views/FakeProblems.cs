// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using PatchStudio.Core.Projects;
using PatchStudio.ViewModels.Projects;
using ReactiveUI.Reactive;

namespace PatchStudio.Tests.Views;

/// <summary>Problems to list, keeping each step acted through them.</summary>
internal sealed class FakeProblems : IProblemList
{
    public FakeProblems(params ProblemRowViewModel[] problems)
    {
        Problems = problems;
        Act = ReactiveCommand.Create<IReadOnlyList<ProjectAction>>(Steps.Add);
    }

    public IReadOnlyList<ProblemRowViewModel> Problems { get; }

    public ReactiveCommand<IReadOnlyList<ProjectAction>, Unit> Act { get; }

    public List<IReadOnlyList<ProjectAction>> Steps { get; } = [];
}
