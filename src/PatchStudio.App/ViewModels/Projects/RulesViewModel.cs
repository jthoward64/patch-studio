// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Disposables;
using System.Reactive.Linq;
using PatchStudio.Core.Patching;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Traits;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>The rules touching a tab's records, installed and the project's own, and how each comes out on them.</summary>
internal sealed class RulesViewModel : ReactiveObject, IDisposable
{
    private readonly CompositeDisposable _subscriptions = [];

    /// <param name="session">The project, once open.</param>
    /// <param name="targets">The tab's records, each time they or the project change.</param>
    /// <param name="shown">Whether the view is in sight; rules are read only then.</param>
    /// <param name="problems">Shows failures.</param>
    public RulesViewModel(Task<ProjectSession> session, IObservable<TraitsTarget> targets, IObservable<bool> shown, Action<string[]> problems)
    {
        var wanted = targets.CombineLatest(shown).Where(t => t.Second).Select(t => t.First);
        _subscriptions.Add(wanted.ObserveOn(RxSchedulers.MainThreadScheduler).Subscribe(_ => Status = Strings.RulesWorking));
        _subscriptions.Add(Observable.Switch(wanted.Select(target => Observable.FromAsync(cancel => RowsAsync(session, target, cancel)).Select(rows => (target, rows))))
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(r =>
            {
                Rows = r.rows;
                Status = r.target.Rows.Count == 0 ? Strings.RulesNoRecords : r.rows.Count == 0 ? Strings.RulesNone : null;
            }, e => problems([e.Message])));
    }

    public IReadOnlyList<RuleRowViewModel> Rows
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    /// <summary>What to say in place of rows, such as that they are being read; null with rows to show.</summary>
    public string? Status
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = Strings.RulesNoRecords;

    public void Dispose() => _subscriptions.Dispose();

    private static async Task<IReadOnlyList<RuleRowViewModel>> RowsAsync(Task<ProjectSession> sessionTask, TraitsTarget target, CancellationToken cancel)
    {
        if (target is not { Kind: { } kind, Rows.Count: > 0 })
        {
            return [];
        }
        var session = await sessionTask.ConfigureAwait(false);
        return await Task.Run(() =>
        {
            List<IReadOnlyList<RecordRule>> rules = [];
            foreach (var record in session.Contexts(kind, target.Rows.Select(r => r.Record)))
            {
                cancel.ThrowIfCancellationRequested();
                rules.Add(session.Rules(record));
            }
            var names = session.Records.ResolveAmong(RuleRows.Forms(rules.SelectMany(r => r)), session.Records.Kinds)
                .ToDictionary(r => r.Key, r => session.Catalog(r.Value.Kind).Find(r.Key) is { } summary ? LinkChoice.Of(summary) : r.Key.ToString());
            var lines = new RuleLines(session.Modlist);
            return RuleRows.Of(rules, form => names.GetValueOrDefault(form) ?? form.ToString(), lines.Of);
        }, cancel).ConfigureAwait(false);
    }
}
