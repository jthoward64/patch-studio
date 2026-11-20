// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Patching;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>A Recipe to run or not.</summary>
/// <param name="recipe">The Recipe.</param>
/// <param name="ticked">Told when it is ticked or unticked.</param>
internal sealed class RecipeChoiceViewModel(SessionRecipe recipe, Action ticked) : ReactiveObject
{
    public SessionRecipe Recipe => recipe;

    public string Name => recipe.Recipe.Info.DisplayName;

    public string? Description => recipe.Recipe.Info.Description;

    public string Patcher => recipe.Patcher.Name;

    public bool IsChecked
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            ticked();
        }
    } = true;
}
