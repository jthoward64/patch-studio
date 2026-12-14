// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Patching;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>Recipes of a run type to run or not, ticked together.</summary>
/// <param name="pick">The Recipes.</param>
/// <param name="ticked">Told when it is ticked or unticked.</param>
internal sealed class RecipePickViewModel(RecipePick pick, Action ticked) : ReactiveObject
{
    public RecipePick Pick => pick;

    public string Name => pick.Label;

    public string? Detail => pick.Detail;

    public string? Description => pick.Recipes is [var only] && only.Recipe.Info.DisplayName == pick.Label ? only.Recipe.Info.Description : null;

    public bool IsChecked
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            ticked();
        }
    } = pick.Ticked;
}
