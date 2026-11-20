// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.ObjectModel;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Patching;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>
/// The Run Recipes dialog, on defaults each time: which Recipes to run, what to do with each Trait group they set on records already having some,
/// whose meshes to measure, and whether to follow on from what they pick.
/// </summary>
internal sealed class RunRecipesViewModel : ReactiveObject
{
    private readonly PatcherSessions _sessions;
    // a group's choice is kept while its Recipes are unticked and ticked again
    private readonly Dictionary<string, TraitGroupChoiceViewModel> _groups = [];

    /// <param name="sessions">The installed patchers, every one of whose Recipes is offered.</param>
    /// <param name="records">How many records it runs on.</param>
    public RunRecipesViewModel(PatcherSessions sessions, int records)
    {
        _sessions = sessions;
        Records = Formats.Format(Formats.RunRecipesRecords, records);
        Recipes = [.. sessions.Recipes.Select(r => new RecipeChoiceViewModel(r, Regroup))];
        Regroup();
    }

    public string Records { get; }

    public IReadOnlyList<RecipeChoiceViewModel> Recipes { get; }

    /// <summary>The Trait groups the ticked Recipes set; updated in place.</summary>
    public ObservableCollection<TraitGroupChoiceViewModel> Groups { get; } = [];

    public static IReadOnlyList<SexOption> Sexes { get; } =
    [
        new(null, Strings.RunRecipesBothSexes),
        new(MaleFemaleGender.Female, Strings.RunRecipesWomen),
        new(MaleFemaleGender.Male, Strings.RunRecipesMen),
    ];

    public SexOption Sex
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value ?? field);
    } = Sexes[0];

    public bool FollowOns
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = true;

    /// <summary>Whether any Recipe is ticked.</summary>
    public bool CanRun => Recipes.Any(r => r.IsChecked);

    /// <summary>The run as chosen.</summary>
    /// <param name="sessions">The installed patchers as the run starts.</param>
    public SuggestionAsk Ask(PatcherSessions sessions)
    {
        List<SessionRecipe> recipes = [.. Recipes.Where(r => r.IsChecked).Select(r => sessions.FindRecipe(r.Recipe.QualifiedName)).OfType<SessionRecipe>()];
        return RecipeGroups.Run(sessions, recipes, Groups.ToDictionary(g => g.Group, g => g.Selected.Choice, StringComparer.Ordinal), Sex.Sex, FollowOns);
    }

    private void Regroup()
    {
        List<TraitGroupChoiceViewModel> groups = [];
        foreach (var (group, name) in RecipeGroups.Of(_sessions, Recipes.Where(r => r.IsChecked).Select(r => r.Recipe)))
        {
            if (!_groups.TryGetValue(group, out var choice))
            {
                _groups[group] = choice = new TraitGroupChoiceViewModel(group, name);
            }
            groups.Add(choice);
        }
        CollectionSync.To(Groups, groups);
        this.RaisePropertyChanged(nameof(CanRun));
    }
}

/// <param name="Sex">Whose meshes; null for both.</param>
/// <param name="Label">What it shows.</param>
internal sealed record SexOption(MaleFemaleGender? Sex, string Label);
