// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>A setting taking one of several choices.</summary>
internal sealed class ChoiceSettingViewModel(ChoiceSetting setting) : RecipeSettingViewModel(setting)
{
    public IReadOnlyList<SettingChoice> Choices => setting.Choices;

    public SettingChoice Selected
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value ?? field);
    } = setting.Choices.FirstOrDefault(c => c.Id == setting.Default) ?? setting.Choices[0];

    public override object Value => Selected.Id;
}
