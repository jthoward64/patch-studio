// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>A Trait group a run followed on into, ticked to apply what it suggests there.</summary>
/// <param name="group">The group (<see cref="Core.Patching.SessionTrait.Group"/>).</param>
/// <param name="name">Its full name.</param>
/// <param name="records">How many records it suggests for.</param>
/// <param name="isChecked">Whether it starts ticked.</param>
internal sealed class FollowOnGroupViewModel(string group, string name, int records, bool isChecked) : ReactiveObject
{
    public string Group { get; } = group;

    public string Label { get; } = Formats.Format(Formats.FollowOnsGroup, name, records);

    public bool IsChecked
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = isChecked;
}
