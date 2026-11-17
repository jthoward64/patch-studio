// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using PatchStudio.Core.Projects;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Traits;

/// <summary>One Recipe's suggestions for the selection.</summary>
/// <param name="title">The Recipe's name.</param>
/// <param name="rows">Its suggestions.</param>
/// <param name="act">Records project actions as one undo step.</param>
internal sealed class SuggestionGroupViewModel(string title, IReadOnlyList<SuggestionRowViewModel> rows, Action<IReadOnlyList<ProjectAction>> act)
{
    public string Title => title;

    public IReadOnlyList<SuggestionRowViewModel> Rows => rows;

    public ReactiveCommand<Unit, Unit> AcceptAll { get; } = ReactiveCommand.Create(() => act([.. rows.Select(r => r.Accepting)]));
}
