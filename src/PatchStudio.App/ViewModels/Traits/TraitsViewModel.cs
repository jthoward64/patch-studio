// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Linq;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Traits;

/// <summary>The Traits that apply to the selected records, grouped by patcher and category.</summary>
internal sealed class TraitsViewModel : ReactiveObject, IDisposable
{
    private readonly Action<IReadOnlyList<ProjectAction>> _act;
    private readonly IDisposable _search;
    private IReadOnlyList<TraitRowViewModel> _rows = [];

    /// <param name="act">Records project actions as one undo step.</param>
    public TraitsViewModel(Action<IReadOnlyList<ProjectAction>> act)
    {
        _act = act;
        _search = this.WhenAnyValue(t => t.Search).Throttle(TimeSpan.FromMilliseconds(200))
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(_ => Rebuild());
    }

    public string Search
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = "";

    /// <summary>How many records are selected; null when none are.</summary>
    public string? Summary
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public IReadOnlyList<TraitGroupViewModel> Groups
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    public IReadOnlyList<SuggestionGroupViewModel> Suggestions
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    public bool Empty
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = true;

    /// <param name="states">The Traits for the selection.</param>
    /// <param name="suggestions">What Recipes suggest for the selection.</param>
    /// <param name="selected">How many records are selected.</param>
    public void Show(IReadOnlyList<TraitState> states, IReadOnlyList<SuggestionState> suggestions, int selected)
    {
        Summary = selected == 0 ? null : Formats.Format(Formats.TraitsSelection, selected);
        Suggestions =
        [
            .. suggestions.GroupBy(s => s.Recipe.QualifiedName).Select(g => new SuggestionGroupViewModel(
                g.First().Recipe.Recipe.Info.DisplayName, [.. g.Select(s => new SuggestionRowViewModel(s, _act))], _act)),
        ];
        // the same Traits as shown keep their rows, sparing the panel from building every checkbox again
        if (states.Count == _rows.Count && states.Select(s => s.Trait.QualifiedName).SequenceEqual(_rows.Select(r => r.State.Trait.QualifiedName)))
        {
            for (var i = 0; i < states.Count; i++)
            {
                _rows[i].State = states[i];
            }
            return;
        }
        _rows = [.. states.Select(s => new TraitRowViewModel(s, a => _act([a])))];
        Rebuild();
    }

    public void Dispose() => _search.Dispose();

    private void Rebuild()
    {
        var search = Search.Trim();
        Groups =
        [
            .. _rows.Where(r => search.Length == 0 || r.Matches(search))
                .OrderBy(r => r.State.Trait.Patcher.Id == "vanilla" ? 0 : 1)
                .ThenBy(r => r.State.Trait.Patcher.Name, StringComparer.CurrentCulture)
                .GroupBy(r => Title(r.State.Trait))
                .Select(g => new TraitGroupViewModel(g.Key, [.. g])),
        ];
        Empty = Groups.Count == 0;
    }

    private static string Title(SessionTrait trait) =>
        trait.Trait.Info.Category is { } category ? $"{trait.Patcher.Name}: {category}" : trait.Patcher.Name;
}
