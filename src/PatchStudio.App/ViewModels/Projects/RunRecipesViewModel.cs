// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Patching;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>The Run Recipes dialog: one run type, Apply Suggestions to start, and that type's settings as it was last run with.</summary>
internal sealed class RunRecipesViewModel : ReactiveObject
{
    /// <param name="sessions">The installed patchers, every one of whose Recipes is offered.</param>
    /// <param name="records">How many records of each type it runs on, by type name.</param>
    /// <param name="remembered">What a type's settings were last run with, by id; their defaults when null.</param>
    public RunRecipesViewModel(PatcherSessions sessions, IReadOnlyDictionary<string, int> records, Func<string, IReadOnlyDictionary<string, object>>? remembered = null)
    {
        Records = Formats.Format(Formats.RunRecipesRecords, records.Values.Sum());
        Types = [.. RecipeRunType.Of(sessions).Select(t => new RecipeTypeViewModel(sessions, t, records, remembered?.Invoke(t.Id) ?? new Dictionary<string, object>()))];
        Selected = Types.FirstOrDefault(t => t.IsEnabled) ?? Types[0];
    }

    public string Records { get; }

    /// <summary>Apply Suggestions, then each type the installed Recipes declare.</summary>
    public IReadOnlyList<RecipeTypeViewModel> Types { get; }

    public RecipeTypeViewModel Selected
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value is { IsEnabled: true } ? value : field);
    }

    /// <summary>The run as chosen.</summary>
    /// <param name="sessions">The installed patchers as the run starts.</param>
    public SuggestionAsk Ask(PatcherSessions sessions) => Selected.Ask(sessions);
}
