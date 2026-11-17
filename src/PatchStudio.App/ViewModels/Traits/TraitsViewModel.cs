// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.ObjectModel;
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
    // rows and groups are reused across selections, so the panel only builds controls for what changes
    private readonly Dictionary<string, TraitRowViewModel> _knownRows = [];
    private readonly Dictionary<string, TraitGroupViewModel> _knownGroups = [];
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

    /// <summary>The shown groups; updated in place.</summary>
    public ObservableCollection<TraitGroupViewModel> Groups { get; } = [];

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
        _rows = [.. states.Select(Row)];
        Rebuild();
    }

    public void Dispose() => _search.Dispose();

    private void Rebuild()
    {
        var search = Search.Trim();
        var groups = _rows.Where(r => search.Length == 0 || r.Matches(search))
            .OrderBy(r => r.State.Trait.Patcher.Id == "vanilla" ? 0 : 1)
            .ThenBy(r => r.State.Trait.Patcher.Name, StringComparer.CurrentCulture)
            .GroupBy(r => Title(r.State.Trait))
            .Select(g =>
            {
                if (!_knownGroups.TryGetValue(g.Key, out var group))
                {
                    _knownGroups[g.Key] = group = new TraitGroupViewModel(g.Key);
                }
                CollectionSync.To(group.Rows, [.. g]);
                return group;
            })
            .ToList();
        CollectionSync.To(Groups, groups);
        Empty = Groups.Count == 0;
    }

    private TraitRowViewModel Row(TraitState state)
    {
        if (_knownRows.TryGetValue(state.Trait.QualifiedName, out var row))
        {
            row.State = state;
            return row;
        }
        return _knownRows[state.Trait.QualifiedName] = new TraitRowViewModel(state, a => _act([a]));
    }

    private static string Title(SessionTrait trait) =>
        trait.Trait.Info.Category is { } category ? $"{trait.Patcher.Name}: {category}" : trait.Patcher.Name;
}
