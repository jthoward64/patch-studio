// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Synthesis.Settings;
using PatchStudio.ViewModels.Projects;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Synthesis;

/// <summary>An entry of a list in a patcher's settings.</summary>
/// <param name="item">The entry.</param>
/// <param name="rows">Makes the row of what it holds.</param>
/// <param name="keyed">Whether it has a name of its own.</param>
/// <param name="isNew">Whether the user just added it, so it starts open.</param>
internal sealed class SynthesisItemViewModel(ListItem item, SynthesisRows rows, bool keyed, bool isNew) : ReactiveObject
{
    public ListItem Item => item;

    public bool Keyed => keyed;

    public string Key
    {
        get => item.Key;
        set
        {
            item.Key = value ?? "";
            this.RaisePropertyChanged();
        }
    }

    /// <summary>What it holds.</summary>
    public SettingRowViewModel Row { get; } = rows.Item(item.Setting, keyed, isNew);
}
