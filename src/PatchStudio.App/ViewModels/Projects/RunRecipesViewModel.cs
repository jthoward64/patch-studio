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
    /// <param name="targets">The types of layer the run can go into; the Plugin alone when null.</param>
    /// <param name="target">The type picked at first; the first of them when null or not among them.</param>
    /// <param name="only">The ID of the one run type offered; every type when null.</param>
    public RunRecipesViewModel(
        PatcherSessions sessions, IReadOnlyDictionary<string, int> records, Func<string, IReadOnlyDictionary<string, object>>? remembered = null,
        IReadOnlyList<LayerTarget>? targets = null, string? target = null, string? only = null)
    {
        Targets = targets ?? [new(Core.Export.EspWriter.Id, Strings.WriterPlugin)];
        Target = Targets.FirstOrDefault(t => t.Target == target) ?? Targets[0];
        Records = Formats.Format(Formats.RunRecipesRecords, records.Values.Sum());
        Types = [.. RecipeRunType.Of(sessions).Where(t => only is null || t.Id == only).Select(t => new RecipeTypeViewModel(sessions, t, records, remembered?.Invoke(t.Id) ?? new Dictionary<string, object>()))];
        Selected = Types.FirstOrDefault(t => t.IsEnabled) ?? Types[0];
    }

    public string Records { get; }

    /// <summary>The types of layer the run can go into.</summary>
    public IReadOnlyList<LayerTarget> Targets { get; }

    /// <summary>The type of the new layer the run goes into.</summary>
    public LayerTarget Target
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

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
