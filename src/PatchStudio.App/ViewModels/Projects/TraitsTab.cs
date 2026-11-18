// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;
using PatchStudio.ViewModels.Previews;
using PatchStudio.ViewModels.Traits;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>Records of a kind to show the Traits of.</summary>
internal sealed record TraitsTarget(RecordKind? Kind, IReadOnlyList<RecordRowViewModel> Rows);

/// <summary>A tab of Traits: the selection as it changes, or records kept in a tab of their own.</summary>
/// <remarks>Fields set by hand apply to the records the tab last showed.</remarks>
internal sealed class TraitsTab : IDisposable
{
    private readonly Task<ProjectSession> _session;
    private readonly ReactiveCommand<IReadOnlyList<ProjectAction>, Unit> _act;
    private readonly CompositeDisposable _subscriptions = [];
    private readonly BehaviorSubject<TraitsTarget> _shownTargets = new(new TraitsTarget(null, []));
    private readonly RecordFieldsViewModel _record;
    private TraitsTarget _shown = new(null, []);
    // how many targets have been asked for, and which of them the Traits and the suggestions shown are for
    private int _asked;
    private int _traitsFor;
    private int _suggestionsFor;

    /// <param name="title">What the tab is called.</param>
    /// <param name="session">The project, once open.</param>
    /// <param name="targets">The records to show, each time they or the project change.</param>
    /// <param name="act">Records project actions as one undo step.</param>
    /// <param name="icons">Reads icons.</param>
    /// <param name="problems">Shows failures.</param>
    public TraitsTab(string title, Task<ProjectSession> session, IObservable<TraitsTarget> targets, ReactiveCommand<IReadOnlyList<ProjectAction>, Unit> act,
        IconFiles icons, Action<string[]> problems)
    {
        (Title, _session, _act) = (title, session, act);
        _record = new RecordFieldsViewModel(ManualAsync, ClearEditsAsync, PropertyUseAsync, RecordsAsync);
        Traits = new TraitsViewModel(step => act.Execute(step).Subscribe(), icons, _record);
        Document = new TraitsDocumentViewModel(
            Traits, shown => new EditsViewModel(session, _shownTargets, shown, act, problems), shown => new RulesViewModel(session, _shownTargets, shown, problems));
        var shared = targets.Select((target, index) => (Target: target, Number: index + 1)).Publish();
        _subscriptions.Add(shared.ObserveOn(RxSchedulers.MainThreadScheduler).Subscribe(t =>
        {
            _asked = t.Number;
            ShowWorking();
        }));
        // suggestions can take seconds on records not seen before, so the Traits show without waiting for them
        _subscriptions.Add(Observable.Switch(shared.Select(t => Observable.FromAsync(cancel => SelectionAsync(t.Target, cancel)).Select(s => (t.Target, t.Number, Selection: s))))
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(s =>
            {
                (_shown, _traitsFor) = (s.Target, s.Number);
                _shownTargets.OnNext(s.Target);
                Traits.Show(s.Selection, s.Target.Rows.Count);
                ShowWorking();
            }, e => problems([e.Message])));
        _subscriptions.Add(Observable.Switch(shared.Select(t => Observable.FromAsync(cancel => SuggestionsAsync(t.Target, cancel)).Select(s => (t.Number, s.Records, s.Suggestions))))
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(s =>
            {
                _suggestionsFor = s.Number;
                Traits.ShowSuggestions(s.Records, s.Suggestions);
                ShowWorking();
            }, e => problems([e.Message])));
        // connected once every subscriber is on, so a target sent on subscribing reaches them all
        _subscriptions.Add(shared.Connect());
    }

    public string Title { get; }

    public TraitsViewModel Traits { get; }

    /// <summary>The tab's records shown as Traits or as the rules touching them.</summary>
    public TraitsDocumentViewModel Document { get; }

    /// <summary>The records the tab shows, each time they change.</summary>
    public IObservable<TraitsTarget> ShownTargets => _shownTargets;

    public void Dispose()
    {
        _subscriptions.Dispose();
        Document.Edits.Dispose();
        Document.Rules.Dispose();
        _shownTargets.Dispose();
        Traits.Dispose();
        _record.Dispose();
    }

    private void ShowWorking() => Traits.Working = _traitsFor != _asked || _suggestionsFor != _asked;

    private async Task<TraitSelection> SelectionAsync(TraitsTarget target, CancellationToken cancel)
    {
        if (target is not { Kind: { } kind, Rows.Count: > 0 })
        {
            return TraitSelection.None;
        }
        var session = await _session.ConfigureAwait(false);
        return await Task.Run(() =>
        {
            var records = session.Contexts(kind, target.Rows.Select(r => r.Record));
            var replay = session.Replay;
            var manual = ManualEdits.State(records, replay, session.Modlist.Release, session.Writers);
            return new TraitSelection(
                TraitStates.For(session.Patchers, replay, records, session.Modlist, session.Baseline, cancel), session.Patchers.Layouts, records, manual,
                manual.Links.Keys.ToDictionary(l => l, l => LinkTargets(session, l, records)),
                manual.AttachSlotRecords == 0 ? [] : [.. session.Catalog(session.Records.Kinds.Single(k => k.Name == "Keyword")).Records.Where(k => k.Type == "AttachPoint")],
                PropertyForms(session, manual),
                manual.ObjectModRecords == 0 ? [] : session.Records.Kinds);
        }, cancel).ConfigureAwait(false);
    }

    private static Dictionary<FormKey, string> PropertyForms(ProjectSession session, ManualState manual) =>
        session.Records.ResolveAmong(manual.ObjectModProperties.Keys.Select(p => p.Form).OfType<FormKey>().Distinct(), session.Records.Kinds)
            .ToDictionary(r => r.Key, r => session.Catalog(r.Value.Kind).Find(r.Key) is { } summary ? LinkChoice.Of(summary) : r.Key.ToString());

    // the tab lists one record type, so its mods are all of that type
    private async Task<ObjectModPropertyUse> PropertyUseAsync(string name)
    {
        var session = await _session.ConfigureAwait(false);
        return _shown.Kind is { } kind ? await Task.Run(() => session.Records.ObjectModPropertyUse(kind.Name, name)).ConfigureAwait(false) : ObjectModPropertyUse.None;
    }

    private async Task<IReadOnlyList<RecordSummary>> RecordsAsync(RecordKind kind)
    {
        var session = await _session.ConfigureAwait(false);
        return await Task.Run(() => session.Catalog(kind).Records).ConfigureAwait(false);
    }

    // a link holding one type offers that type's records; a base object offers the types the records' current bases are
    private static IReadOnlyList<RecordSummary> LinkTargets(ProjectSession session, RecordLink link, IReadOnlyList<Contract.IRecordContext> records) =>
        RecordLinks.Takes(link) is { } type
            ? session.Catalog(session.Records.Kinds.Single(k => k.Name == type)).Records
            : [.. session.Records.Resolve([.. records.Select(r => r.Link(link)).OfType<FormKey>().Distinct()], []).Values.Select(r => r.Kind).Distinct().SelectMany(k => session.Catalog(k).Records)];

    private async Task<(IReadOnlyList<FormKey> Records, IReadOnlyList<SuggestionState> Suggestions)> SuggestionsAsync(TraitsTarget target, CancellationToken cancel)
    {
        if (target is not { Kind: { } kind, Rows.Count: > 0 })
        {
            return ([], []);
        }
        var session = await _session.ConfigureAwait(false);
        return await Task.Run(() =>
        {
            var replay = session.Replay;
            var records = session.Contexts(kind, target.Rows.Select(r => r.Record));
            return ((IReadOnlyList<FormKey>)[.. records.Select(r => r.FormKey)],
                SuggestionStates.For(session.Patchers, replay, TraitStates.Effective(replay, records, session.Modlist, session.Baseline, cancel), cancel));
        }, cancel).ConfigureAwait(false);
    }

    private async Task<ManualEditStep> ManualAsync(ManualChange change)
    {
        if (_shown is not { Kind: { } kind } shown)
        {
            return new ManualEditStep([], 0);
        }
        var session = await _session.ConfigureAwait(true);
        var step = await Task.Run(() => change(session.Contexts(kind, shown.Rows.Select(r => r.Record)), session.Replay, session.Writers)).ConfigureAwait(true);
        if (step.Actions.Count > 0)
        {
            await _act.Execute(step.Actions);
        }
        return step;
    }

    private async Task ClearEditsAsync()
    {
        var session = await _session.ConfigureAwait(true);
        await _act.Execute(ManualEdits.Clear(session.Replay, _shown.Rows.Select(r => r.Record.FormKey).ToHashSet()));
    }
}
