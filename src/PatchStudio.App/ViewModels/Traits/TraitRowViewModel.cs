// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Traits;

/// <summary>A Trait for the selected records: on all, some or none of them.</summary>
internal sealed class TraitRowViewModel
{
    /// <param name="state">The Trait and where it is applied.</param>
    /// <param name="act">Records a project action.</param>
    public TraitRowViewModel(TraitState state, Action<ProjectAction> act)
    {
        State = state;
        var name = state.Trait.QualifiedName;
        Toggle = ReactiveCommand.Create(() => act(state.AppliedToAll ? new RemoveTrait(name, state.Records) : new ApplyTrait(name, state.Records)));
    }

    public TraitState State { get; }

    public string DisplayName => State.Trait.Trait.Info.DisplayName;

    public string? Description => State.Trait.Trait.Info.Description;

    /// <summary>True when all the selected records it applies to have what it gives, null when some do.</summary>
    public bool? IsChecked => State.PresentOnAll ? true : State.PresentOnNone ? false : null;

    public ReactiveCommand<Unit, Unit> Toggle { get; }

    public bool Matches(string search) =>
        DisplayName.Contains(search, StringComparison.CurrentCultureIgnoreCase)
        || (Description?.Contains(search, StringComparison.CurrentCultureIgnoreCase) ?? false)
        || (State.Trait.Trait.Info.Category?.Contains(search, StringComparison.CurrentCultureIgnoreCase) ?? false);
}
