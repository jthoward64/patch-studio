// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>A flag the record list can be narrowed to.</summary>
internal sealed class FlagChoice(FlagKind flag) : ReactiveObject
{
    public FlagKind Flag => flag;

    public string Label { get; } = flag == FlagKind.None ? Strings.FlagUnflagged : FlagNames.Of(flag);

    public bool IsChecked
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }
}
