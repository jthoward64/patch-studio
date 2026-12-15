// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>A setting taking a line of text.</summary>
/// <param name="setting">The setting.</param>
/// <param name="remembered">The text it was last run with; null for its default.</param>
internal sealed class TextSettingViewModel(TextSetting setting, string? remembered = null) : RecipeSettingViewModel(setting)
{
    public string Text
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value ?? "");
    } = remembered ?? setting.Default;

    public override object Value => Text;
}
