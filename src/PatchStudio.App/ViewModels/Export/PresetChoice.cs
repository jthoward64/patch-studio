// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Export;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Export;

/// <summary>A preset the user may include in an export.</summary>
internal sealed class PresetChoice(ExportPreset preset, bool chosen) : ReactiveObject
{
    public ExportPreset Preset => preset;

    public string Name => preset.Name;

    public bool IsChecked
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = chosen;
}
