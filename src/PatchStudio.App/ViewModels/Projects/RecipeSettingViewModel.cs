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

    /// <param name="setting">The setting.</param>
    /// <param name="remembered">What it was last run with, as <see cref="PatchStudio.Settings.RunSettings.Of(string)"/> gives it; null for its default.</param>
    public static RecipeSettingViewModel For(RecipeSetting setting, object? remembered = null) => setting switch
    {
        ToggleSetting toggle => new ToggleSettingViewModel(toggle, remembered as string),
        ChoiceSetting choice => new ChoiceSettingViewModel(choice, remembered as string),
        NumberSetting number => new NumberSettingViewModel(number, remembered as string),
        TextSetting text => new TextSettingViewModel(text, remembered as string),
        TableSetting table => new TableSettingViewModel(table, remembered as IReadOnlyList<TableRow>),
        _ => throw new ArgumentOutOfRangeException(nameof(setting), setting.GetType().Name, null),
    };
}
