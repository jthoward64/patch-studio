// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Reactive.Linq;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Traits;

/// <summary>Where the selected records are given, each target one project rule per record, and a pick of where else to give them.</summary>
internal sealed class DistributeViewModel : ReactiveObject, IDisposable
{
    private readonly Func<Func<IReadOnlyList<Rule>, IReadOnlyList<ProjectAction>>, Task> _change;
    private readonly IDisposable _choosing;
    // the type and place whose choices to show, asked again whenever either changes
    private readonly System.Reactive.Subjects.Subject<(string Type, DistributionPlace? Place)> _wanted = new();
    // the items whose places to suggest, asked again whenever they change; none when they go in no list or container
    private readonly System.Reactive.Subjects.Subject<(string Type, IReadOnlyList<FormKey> Records)> _placing = new();
    private readonly IDisposable _suggesting;
    private IReadOnlyList<DistributeSuggestion> _suggestions = [];
    private readonly Func<FormKey, FormKey, Task> _join;
    // the record type the places shown are for
    private string? _shownType;
    private DistributeState _state = DistributeState.None;
    private IReadOnlyList<(DistributePick Pick, string Label)> _choices = [];

    /// <param name="choices">What a place offers to give records of a type to.</param>
    /// <param name="suggested">The places suggested for items of a type.</param>
    /// <param name="change">Makes the actions worked out from the project's own rules as one undo step.</param>
    /// <param name="join">Joins an outfit to a worn one as an alternative, as one undo step.</param>
    public DistributeViewModel(
        Func<string, DistributionPlace, Task<IReadOnlyList<(DistributePick Pick, string Label)>>> choices,
        Func<string, IReadOnlyList<FormKey>, Task<IReadOnlyList<DistributeSuggestion>>> suggested,
        Func<Func<IReadOnlyList<Rule>, IReadOnlyList<ProjectAction>>, Task> change,
        Func<FormKey, FormKey, Task> join)
    {
        _change = change;
        _join = join;
        Given = new RecordChips<DistributePick>(Strings.DistributeGiven, Strings.DistributeTakeBackNamed, Strings.DistributeGiveRestNamed, SetAsync);
        _choosing = _wanted
            .Latest((p, _) => p.Place is { } place ? choices(p.Type, place) : Task.FromResult<IReadOnlyList<(DistributePick, string)>>([]))
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(a =>
            {
                _choices = a.Result ?? [];
                if (a.Error is { } error)
                {
                    Message = ProblemText.Of(error);
                }
                ShowChips();
            });
        _suggesting = _placing
            .Latest((p, _) => p.Records.Count > 0 ? suggested(p.Type, p.Records) : Task.FromResult<IReadOnlyList<DistributeSuggestion>>([]))
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(a =>
            {
                _suggestions = a.Result ?? [];
                if (a.Error is { } error)
                {
                    Message = ProblemText.Of(error);
                }
                ShowSuggested();
            });
        Suggest = ReactiveCommand.CreateFromTask<DistributeSuggestion>(SuggestAsync);
        Given.Change.ThrownExceptions.Subscribe(e => Message = ProblemText.Of(e));
        Suggest.ThrownExceptions.Subscribe(e => Message = ProblemText.Of(e));
    }

    /// <summary>The lists, vendors and containers holding items like the selected ones, or the NPCs and worn outfits suiting a selected outfit,
    /// that the project does not give them to yet.</summary>
    public IReadOnlyList<DistributeSuggestion> Suggested
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    /// <summary>Gives the records to a suggested place at its level, with the count typed.</summary>
    public ReactiveCommand<DistributeSuggestion, System.Reactive.Unit> Suggest { get; }

    /// <summary>Whether records of the selection's type can be given anywhere.</summary>
    public bool Applies
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Where records of the selection's type can go.</summary>
    public IReadOnlyList<DistributePlaceChoice> Places
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    /// <summary>Where a target picked is; its targets are the choices of <see cref="Given"/>.</summary>
    public DistributePlaceChoice? Place
    {
        get;
        set
        {
            var before = field?.Place;
            this.RaiseAndSetIfChanged(ref field, value);
            Message = null;
            // another place's targets are not offered while its own are read
            if (before != value?.Place)
            {
                _choices = [];
                ShowChips();
            }
            _wanted.OnNext((_state.RecordType, value?.Place));
            TakesLevel = value?.Place is DistributionPlace.LeveledList or DistributionPlace.Worn;
            TakesCount = value is not null && value.Place != DistributionPlace.FormList && !(value.Place == DistributionPlace.Npcs && _state.Joins);
        }
    }

    /// <summary>Whether a target of the place offers records at a level.</summary>
    public bool TakesLevel
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Whether a target of the place takes a count of the records.</summary>
    public bool TakesCount
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public string Level
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = "1";

    public string Count
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = "1";

    /// <summary>The targets the records are given, and the place's targets to give them.</summary>
    public RecordChips<DistributePick> Given { get; }

    /// <summary>Why the last change was not made.</summary>
    public string? Message
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <param name="state">Where the selected records are given and can go.</param>
    public void Show(DistributeState state)
    {
        var moved = !state.Records.SequenceEqual(_state.Records);
        var retyped = state.RecordType != _state.RecordType || !state.Places.SequenceEqual(Places.Select(p => p.Place));
        _state = state;
        Applies = state.Places.Count > 0;
        if (moved)
        {
            Message = null;
        }
        if (moved || retyped)
        {
            _suggestions = [];
            var suggests = state.Places.Any(p => p is DistributionPlace.LeveledList or DistributionPlace.Container) || Distribution.NpcLink(state.RecordType) is not null;
            _placing.OnNext((state.RecordType, suggests ? state.Records : []));
        }
        if (retyped)
        {
            // a place picked that the records can still go to stays picked, with its choices
            var kept = state.RecordType == _shownType ? Place?.Place : null;
            if (kept is null)
            {
                _choices = [];
            }
            Places = [.. state.Places.Select(p => new DistributePlaceChoice(p, DistributeText.Place(p)))];
            Place = Places.FirstOrDefault(p => p.Place == kept) ?? (Places.Count > 0 ? Places[0] : null);
            _shownType = state.RecordType;
        }
        ShowChips();
        ShowSuggested();
    }

    public void Dispose()
    {
        _choosing.Dispose();
        _wanted.Dispose();
        _suggesting.Dispose();
        _placing.Dispose();
        Suggest.Dispose();
    }

    private void ShowSuggested() =>
        Suggested = [.. _suggestions.Where(s => s.Target is not { } target || !_state.Given.Any(g => g.Target.Into == target.Into && g.Target.Group == target.Group))];

    private async Task SuggestAsync(DistributeSuggestion suggestion)
    {
        var (records, type) = (_state.Records, _state.RecordType);
        Message = null;
        if (suggestion.Target is { } target)
        {
            var given = target.Into is null ? target : target with { Count = Number(Count, Strings.DistributeCount, int.MaxValue) };
            await _change(rules => Distributions.Give(given, records, type, rules)).ConfigureAwait(true);
            return;
        }
        await _join(suggestion.Joins!.Value, records.Single()).ConfigureAwait(true);
        _suggestions = [.. _suggestions.Where(s => s != suggestion)];
        ShowSuggested();
    }

    private void ShowChips() => Given.Show(
        Applies,
        _state.Given.Select(g => (new DistributePick(g.Target), _state.Label(g.Target), g.Records.Count() < _state.Records.Count)),
        _choices);

    // a target given already keeps its level and count; one picked takes those typed
    private Task SetAsync(ChipChange<DistributePick> change)
    {
        var (records, type) = (_state.Records, _state.RecordType);
        if (!change.Held)
        {
            var target = change.Slot.Given;
            return _change(rules => Distributions.Of(rules, records.ToHashSet()).FirstOrDefault(g => g.Target == target) is { } given ? Distributions.TakeBack(given) : []);
        }
        var picked = change.Slot.Target(TakesLevel ? (short)Number(Level, Strings.DistributeLevel, short.MaxValue) : (short)1,
            TakesCount ? Number(Count, Strings.DistributeCount, TakesLevel ? short.MaxValue : int.MaxValue) : 1);
        Message = null;
        return _change(rules => Distributions.Give(picked, records, type, rules));
    }

    private static int Number(string text, string name, int most) =>
        int.TryParse(text.Trim(), NumberStyles.Integer, CultureInfo.CurrentCulture, out var value) && value >= 1 && value <= most
            ? value
            : throw new FormatException(Formats.Format(Formats.DistributeBadNumber, name, most));
}
