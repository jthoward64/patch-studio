// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics.CodeAnalysis;
using PatchStudio.Resources;
using PatchStudio.Synthesis.Settings;
using PatchStudio.ViewModels.Projects;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Synthesis;

/// <summary>An object in a patcher's settings: its own settings under a title that folds them away.</summary>
/// <param name="group">The object.</param>
/// <param name="label">What the user sees; empty for an entry of a list, which what it holds names.</param>
/// <param name="description">What it changes; null for none.</param>
/// <param name="isOpen">Whether its settings show at first.</param>
internal sealed class SynthesisGroupViewModel(GroupNode group, string label, string? description, bool isOpen) : SettingRowViewModel(label, description)
{
    public string Title => Label.Length > 0 ? Label : group.Name ?? Strings.SynthesisSettingsUnnamed;

    public bool IsOpen
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(Rows));
        }
    } = isOpen;

    /// <summary>Its settings, made once it is open, since one can hold another of its own type without end.</summary>
    [field: AllowNull]
    public IReadOnlyList<SettingRowViewModel> Rows => IsOpen ? field ??= Made() : field ?? [];

    private IReadOnlyList<SettingRowViewModel> Made()
    {
        var rows = SynthesisRows.Of(group.Members);
        foreach (var row in rows)
        {
            row.PropertyChanged += (_, _) => this.RaisePropertyChanged(nameof(Title));
        }
        return rows;
    }
}
