// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Traits;

/// <summary>A Recipe that would apply Traits to some of the selected records.</summary>
/// <param name="state">The Recipe and what it would apply.</param>
/// <param name="displayName">A Trait's display name from its qualified name.</param>
/// <param name="act">Records a project action.</param>
internal sealed class RecipeRowViewModel(RecipeState state, Func<string, string> displayName, Action<ProjectAction> act)
{
    public string Title { get; } = Formats.Format(Formats.RecipeSummary, state.Recipe.Recipe.Info.DisplayName, state.Traits.Count, state.Records.Count);

    /// <summary>The Traits it would apply.</summary>
    public string Details { get; } = string.Join(", ", state.Traits.Select(displayName));

    public ReactiveCommand<Unit, Unit> Apply { get; } = ReactiveCommand.Create(() => act(new ApplyRecipe(state.Recipe.QualifiedName, state.Records)));
}
