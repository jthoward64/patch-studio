// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Traits;

/// <summary>A Trait a Recipe suggests for some of the selected records, with why.</summary>
/// <param name="state">The suggestion.</param>
/// <param name="clash">The display name of the suggested Trait it clashes with; null when none.</param>
/// <param name="act">Records project actions as one undo step.</param>
internal sealed class SuggestionRowViewModel(SuggestionState state, string? clash, Action<IReadOnlyList<ProjectAction>> act)
{
    public string DisplayName => state.Trait.Trait.Info.DisplayName;

    public string Reason => state.Reason;

    /// <summary>Whose meshes it was measured on; null when it does not depend on them.</summary>
    public string? Sex => state.Sex switch
    {
        Mutagen.Bethesda.Plugins.Records.MaleFemaleGender.Female => Strings.SuggestionFemale,
        Mutagen.Bethesda.Plugins.Records.MaleFemaleGender.Male => Strings.SuggestionMale,
        _ => null,
    };

    /// <summary>Says it is suggested only once the suggestions it follows from are accepted; null for a guess from the record as it stands.</summary>
    public string? FollowsOn => state.Guess ? null : Strings.SuggestionFollowsOn;

    /// <summary>Whether another suggestion is of its exclusive group, so accepting all leaves both for the user to choose.</summary>
    public bool Clashes => clash is not null;

    public string? ClashWarning => clash is null ? null : Formats.Format(Formats.SuggestionClash, clash);

    public string Records { get; } = Formats.Format(Formats.SuggestionRecords, state.Records.Count);

    /// <summary>Applies the Trait, recording which Recipe suggested it.</summary>
    public ProjectAction Accepting => Accepted(state);

    public ReactiveCommand<Unit, Unit> Accept { get; } = ReactiveCommand.Create(() => act([Accepted(state)]));

    public ReactiveCommand<Unit, Unit> Dismiss { get; } = ReactiveCommand.Create(() =>
        act([new DismissSuggestion(state.Recipe.QualifiedName, state.Trait.QualifiedName, state.Records)]));

    private static ApplyTrait Accepted(SuggestionState state) => new(state.Trait.QualifiedName, state.Records, state.Recipe.QualifiedName);
}
