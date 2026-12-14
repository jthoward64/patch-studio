// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>A setting a run of a Recipe type asks, on its default.</summary>
internal abstract class RecipeSettingViewModel(RecipeSetting setting) : ReactiveObject
{
    public string Id => setting.Id;

    public string Label => setting.Label;

    public string? Description => setting.Description;

    /// <summary>The value picked, as <see cref="RecipeAsk.Settings"/> carries it.</summary>
    public abstract object Value { get; }

    public static RecipeSettingViewModel For(RecipeSetting setting) => setting switch
    {
        ToggleSetting toggle => new ToggleSettingViewModel(toggle),
        ChoiceSetting choice => new ChoiceSettingViewModel(choice),
        NumberSetting number => new NumberSettingViewModel(number),
        _ => throw new ArgumentOutOfRangeException(nameof(setting), setting.GetType().Name, null),
    };
}
