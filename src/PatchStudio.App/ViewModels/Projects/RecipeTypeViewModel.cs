// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.ObjectModel;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Patching;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>
/// A run type in the Run Recipes dialog, on its defaults: which of its Recipes to run, its settings, what to do with each Trait group they
/// set on records already having some, whose meshes to measure, and whether to follow on from what they pick.
/// </summary>
internal sealed class RecipeTypeViewModel : ReactiveObject
{
    private readonly PatcherSessions _sessions;
    private readonly RecipeRunType _type;
    // a group's choice is kept while its Recipes are unticked and ticked again
    private readonly Dictionary<string, TraitGroupChoiceViewModel> _groups = [];

    /// <param name="sessions">The installed patchers.</param>
    /// <param name="type">The run type.</param>
    /// <param name="records">How many records of each type it would run on, by type name.</param>
    /// <param name="remembered">What its settings were last run with, by id.</param>
    public RecipeTypeViewModel(PatcherSessions sessions, RecipeRunType type, IReadOnlyDictionary<string, int> records, IReadOnlyDictionary<string, object> remembered)
    {
        (_sessions, _type) = (sessions, type);
        Name = type.Declared?.DisplayName ?? Strings.ApplySuggestionsName;
        Description = type.Declared is { } declared ? declared.Description : Strings.ApplySuggestionsDescription;
        Records = records.Where(r => type.AppliesTo(r.Key)).Sum(r => r.Value);
        Applies = Formats.Format(Formats.RunRecipesApplies, Records, records.Values.Sum());
        PicksTitle = type.Running ? Strings.RunRecipesRecipes : Strings.RunRecipesPatchers;
        Picks = [.. type.Picks.Select(p => new RecipePickViewModel(p, Regroup))];
        Settings = [.. type.Settings.Select(s => RecipeSettingViewModel.For(s, remembered.GetValueOrDefault(s.Id)))];
        Regroup();
    }

    public string Id => _type.Id;

    /// <summary>The versions of the patchers whose Recipes it runs, which a run keeps to tell when they change.</summary>
    public string Version =>
        string.Join(' ', _type.Recipes.Select(r => r.Patcher).DistinctBy(p => p.Id).OrderBy(p => p.Id, StringComparer.Ordinal).Select(p => $"{p.Id}@{p.Version}"));

    public string Name { get; }

    public string? Description { get; }

    /// <summary>How many of the records it would run on it suggests for.</summary>
    public int Records { get; }

    public string Applies { get; }

    public bool IsEnabled => Records > 0;

    public string PicksTitle { get; }

    public IReadOnlyList<RecipePickViewModel> Picks { get; }

    /// <summary>Whether there is more than one thing to tick.</summary>
    public bool ShowsPicks => Picks.Count > 1;

    public IReadOnlyList<RecipeSettingViewModel> Settings { get; }

    /// <summary>The Trait groups the ticked Recipes set; updated in place.</summary>
    public ObservableCollection<TraitGroupChoiceViewModel> Groups { get; } = [];

    public bool ShowsSex => _type.Measures;

    public bool ShowsFollowOns => _type.Suggests;

    public bool ShowsOptions => ShowsSex || ShowsFollowOns;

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

    /// <summary>Whether it suggests for the records and anything is ticked.</summary>
    public bool CanRun => IsEnabled && Picks.Any(p => p.IsChecked);

    /// <summary>The values picked for its settings, by id.</summary>
    public IReadOnlyDictionary<string, object> Values => Settings.ToDictionary(s => s.Id, s => s.Value, StringComparer.Ordinal);

    /// <summary>The run as chosen.</summary>
    /// <param name="sessions">The installed patchers as the run starts.</param>
    public SuggestionAsk Ask(PatcherSessions sessions)
    {
        List<SessionRecipe> recipes =
            [.. Picks.Where(p => p.IsChecked).SelectMany(p => p.Pick.Recipes).Select(r => sessions.FindRecipe(r.QualifiedName)).OfType<SessionRecipe>()];
        return _type.Ask(
            sessions, recipes, Groups.ToDictionary(g => g.Group, g => g.Selected.Choice, StringComparer.Ordinal), Sex.Sex, ShowsFollowOns && FollowOns,
            Values);
    }

    private void Regroup()
    {
        List<TraitGroupChoiceViewModel> groups = [];
        foreach (var (group, name) in RecipeGroups.Of(_sessions, Picks.Where(p => p.IsChecked).SelectMany(p => p.Pick.Recipes)))
        {
            if (!_groups.TryGetValue(group, out var choice))
            {
                // Apply Suggestions adds to every group, as accepting what is shown always has
                _groups[group] = choice = new TraitGroupChoiceViewModel(group, name, _type.Running ? GroupChoice.Skip : GroupChoice.Merge);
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
