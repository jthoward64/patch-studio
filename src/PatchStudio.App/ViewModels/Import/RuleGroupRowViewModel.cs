// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Import;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Import;

/// <summary>A group of imported rules' changes, ticked to take it in.</summary>
/// <param name="group">The group.</param>
/// <param name="rules">How many rules make changes in it.</param>
internal sealed class RuleGroupRowViewModel(ImportGroup group, int rules) : ReactiveObject
{
    public ImportGroup Group => group;

    public string Label => group.Kind switch
    {
        ImportGroupKind.Traits => group.Name ?? "",
        ImportGroupKind.Keywords => Strings.ImportGroupKeywords,
        _ => Strings.ImportGroupOther,
    };

    public int Rules => rules;

    public bool Picked
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = true;
}
