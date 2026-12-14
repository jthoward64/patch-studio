// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Patching;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>What a Recipe run does with a Trait group on records that already have some of its Traits.</summary>
/// <param name="group">The group, as <see cref="SessionTrait.Group"/> gives it.</param>
/// <param name="name">Its full name.</param>
/// <param name="choice">What it does until the user changes it.</param>
internal sealed class TraitGroupChoiceViewModel(string group, string name, GroupChoice choice) : ReactiveObject
{
    public static IReadOnlyList<GroupChoiceOption> Options { get; } =
    [
        new(GroupChoice.Skip, Strings.RunRecipesSkip),
        new(GroupChoice.Merge, Strings.RunRecipesMerge),
        new(GroupChoice.Replace, Strings.RunRecipesReplace),
    ];

    public string Group => group;

    public string Name => name;

    public GroupChoiceOption Selected
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value ?? field);
    } = Options.Single(o => o.Choice == choice);
}

/// <param name="Choice">What it does.</param>
/// <param name="Label">What it shows.</param>
internal sealed record GroupChoiceOption(GroupChoice Choice, string Label);
