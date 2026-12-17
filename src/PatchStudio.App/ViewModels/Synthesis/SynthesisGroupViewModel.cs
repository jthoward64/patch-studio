// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics.CodeAnalysis;
using PatchStudio.Synthesis.Settings;
using PatchStudio.ViewModels.Projects;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Synthesis;

/// <summary>An object in a patcher's settings: its own settings under a title that folds them away.</summary>
internal sealed class SynthesisGroupViewModel(GroupNode group, string label, string? description) : SettingRowViewModel(label, description)
{
    /// <summary>Whether its settings show; one the patcher left null starts folded.</summary>
    public bool IsOpen
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(Rows));
        }
    } = group.Held;

    /// <summary>Its settings, made once it is open, since one can hold another of its own type without end.</summary>
    [field: AllowNull]
    public IReadOnlyList<SettingRowViewModel> Rows => IsOpen ? field ??= SynthesisRows.Of(group.Members) : field ?? [];
}
