// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Patching;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>The Run Recipes dialog, on defaults each time: one run type, Apply Suggestions to start, and that type's settings.</summary>
internal sealed class RunRecipesViewModel : ReactiveObject
{
    /// <param name="sessions">The installed patchers, every one of whose Recipes is offered.</param>
    /// <param name="recordType">The type of the records it runs on.</param>
    /// <param name="records">How many records it runs on.</param>
    public RunRecipesViewModel(PatcherSessions sessions, string recordType, int records)
    {
        Records = Formats.Format(Formats.RunRecipesRecords, records);
        Types = [.. RecipeRunType.Of(sessions).Select(t => new RecipeTypeViewModel(sessions, t, recordType, records))];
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
