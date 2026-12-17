// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Traits;

/// <summary>A Trait suggested for some of the selected records, shown by the Trait, with why.</summary>
/// <param name="states">What suggests it: one Recipe's, sex's or pass's each.</param>
/// <param name="clash">The display name of another suggested Trait of its exclusive group; null when none.</param>
/// <param name="act">Records project actions as one undo step.</param>
internal sealed class SuggestionViewModel(IReadOnlyList<SuggestionState> states, string? clash, Action<IReadOnlyList<ProjectAction>> act)
{
    private SuggestionState First => states[0];

    /// <summary>What suggests it.</summary>
    public IReadOnlyList<SuggestionState> States => states;

    /// <summary>The Trait's name, with the value it would be set to.</summary>
    public string DisplayName => states.Select(s => s.Value).Distinct().ToList() is [var value]
        ? TraitValues.Named(First.Trait.Trait.Info.DisplayName, value)
        : Punctuation.Labeled(First.Trait.Trait.Info.DisplayName, Strings.TraitsMixed);

    /// <summary>Says which Trait is suggested, for a line under a select or list.</summary>
    public string Line => Formats.Format(Formats.SuggestedTrait, DisplayName);

    /// <summary>Why, whose meshes, whether it follows from other suggestions, what it clashes with, and how many records.</summary>
    public string Tip => string.Join('\n', ((IEnumerable<string?>)
    [
        .. states.Select(s => s.Rule is { } rule ? Formats.Format(Formats.SuggestionRule, s.Reason, rule) : s.Reason).Distinct(),
        Sex,
        states.All(s => !s.Guess) ? Strings.SuggestionFollowsOn : null,
        ClashWarning,
        Formats.Format(Formats.SuggestionRecords, states.SelectMany(s => s.Records).Distinct().Count()),
    ]).OfType<string>().Where(t => t.Length > 0));

    public string? ClashWarning => clash is null ? null : Formats.Format(Formats.SuggestionClash, clash);

    public ReactiveCommand<Unit, Unit> Accept { get; } = ReactiveCommand.Create(() => act(
        [.. states.GroupBy(s => (Recipe: s.Recipe.QualifiedName, s.Because, s.Value)).Select(g => new ApplyTrait(g.First().Trait.QualifiedName, [.. g.SelectMany(s => s.Records).Distinct()], g.Key.Recipe, g.Key.Because, g.Key.Value))]));

    public ReactiveCommand<Unit, Unit> Dismiss { get; } = ReactiveCommand.Create(() => act(
        [.. states.GroupBy(s => s.Recipe.QualifiedName).Select(g => new DismissSuggestion(g.Key, g.First().Trait.QualifiedName, [.. g.SelectMany(s => s.Records).Distinct()]))]));

    private string? Sex => states.Select(s => s.Sex).Distinct().ToList() switch
    {
        [Mutagen.Bethesda.Plugins.Records.MaleFemaleGender.Female] => Strings.SuggestionFemale,
        [Mutagen.Bethesda.Plugins.Records.MaleFemaleGender.Male] => Strings.SuggestionMale,
        _ => null,
    };
}
