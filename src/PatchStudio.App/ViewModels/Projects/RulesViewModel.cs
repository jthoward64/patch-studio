// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Disposables;
using System.Reactive.Linq;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Patching;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Traits;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>The rules touching a tab's records, installed and the project's own, and how each comes out on them; or every installed rule.</summary>
internal sealed class RulesViewModel : ReactiveObject, IDisposable
{
    private readonly CompositeDisposable _subscriptions = [];
    private readonly Task<ProjectSession> _session;
    // installed files do not change while the project is open, so every installed rule is read once
    private Task<IReadOnlyList<RuleRowViewModel>>? _installed;
    private IReadOnlyList<RuleRowViewModel> _unfiltered = [];

    /// <param name="session">The project, once open.</param>
    /// <param name="targets">The tab's records, each time they or the project change.</param>
    /// <param name="shown">Whether the view is in sight; rules are read only then.</param>
    /// <param name="problems">Shows failures.</param>
    public RulesViewModel(Task<ProjectSession> session, IObservable<TraitsTarget> targets, IObservable<bool> shown, Action<string[]> problems)
    {
        _session = session;
        var wanted = targets.CombineLatest(shown, this.WhenAnyValue(r => r.ShowsAll)).Where(t => t.Second).Select(t => (Target: t.First, All: t.Third));
        _subscriptions.Add(wanted.ObserveOn(RxSchedulers.MainThreadScheduler).Subscribe(_ => Status = Strings.RulesWorking));
        _subscriptions.Add(Observable.Switch(wanted.Select(w => Observable.FromAsync(cancel => w.All ? Installed() : RowsAsync(session, w.Target, cancel)).Select(rows => (w, rows))))
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(r =>
            {
                _unfiltered = r.rows;
                Status = r.rows.Count > 0 ? null : r.w.All ? Strings.RulesNoneInstalled : r.w.Target.Rows.Count == 0 ? Strings.RulesNoRecords : Strings.RulesNone;
                ShowFiltered();
            }, e => problems([e.Message])));
        _subscriptions.Add(this.WhenAnyValue(r => r.Filter).Skip(1).Subscribe(_ => ShowFiltered()));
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

    /// <summary>Whether every installed rule is listed rather than those touching the tab's records.</summary>
    public bool ShowsAll
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Text the rows must hold in their framework, mod, change, line or file.</summary>
    public string Filter
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = "";

    public void Dispose() => _subscriptions.Dispose();

    private void ShowFiltered() => Rows = Filter.Length == 0 ? _unfiltered : [.. _unfiltered.Where(r => RuleRows.Holds(r, Filter))];

    private Task<IReadOnlyList<RuleRowViewModel>> Installed() => _installed ??= InstalledAsync(_session);

    private static async Task<IReadOnlyList<RuleRowViewModel>> InstalledAsync(Task<ProjectSession> sessionTask)
    {
        var session = await sessionTask.ConfigureAwait(false);
        return await Task.Run(() =>
        {
            var rules = session.InstalledRules();
            return RuleRows.Installed(rules, Names(session, rules), new RuleLines(session.Modlist).Of);
        }).ConfigureAwait(false);
    }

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
            return RuleRows.Of(rules, Names(session, rules.SelectMany(r => r)), new RuleLines(session.Modlist).Of);
        }, cancel).ConfigureAwait(false);
    }

    // the forms the rules name, as the record panel names them
    private static Func<FormKey, string> Names(ProjectSession session, IEnumerable<RecordRule> rules)
    {
        var names = session.Records.ResolveAmong(ChangeText.Forms(rules.SelectMany(r => r.Changes).Select(c => c.Change)), session.Records.Kinds)
            .ToDictionary(r => r.Key, r => session.Catalog(r.Value.Kind).Find(r.Key) is { } summary ? LinkChoice.Of(summary) : r.Key.ToString());
        return form => names.GetValueOrDefault(form) ?? form.ToString();
    }
}
