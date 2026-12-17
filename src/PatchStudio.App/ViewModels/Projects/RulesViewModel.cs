// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using System.Runtime.CompilerServices;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>The rules touching a tab's records, installed and the project's own, and how each comes out on them; or every installed rule.</summary>
internal sealed class RulesViewModel : ReactiveObject, IDisposable
{
    private readonly CompositeDisposable _subscriptions = [];
    private readonly Func<Task<ProjectSession>> _session;
    // a session's installed files do not change, so every installed rule is read once for each, unless the read fails
    private readonly ConditionalWeakTable<ProjectSession, Task<IReadOnlyList<RuleRowViewModel>>> _installed = [];
    private IReadOnlyList<RuleRowViewModel> _unfiltered = [];

    /// <param name="session">The project as it is open now, once it is.</param>
    /// <param name="targets">The tab's records, each time they or the project change.</param>
    /// <param name="shown">Whether the view is in sight; rules are read only then.</param>
    /// <param name="act">Records project actions as one undo step.</param>
    /// <param name="problems">Shows failures.</param>
    public RulesViewModel(
        Func<Task<ProjectSession>> session, IObservable<TraitsTarget> targets, IObservable<bool> shown, ReactiveCommand<IReadOnlyList<ProjectAction>, Unit> act, Action<string[]> problems)
    {
        _session = session;
        _subscriptions.Add(targets.Subscribe(t => Kind = t.Kind));
        var own = this.WhenAnyValue(r => r.Selected).Select(s => s?.Own);
        NewRule = ReactiveCommand.CreateFromTask(() => WriteAsync(null), this.WhenAnyValue(r => r.Kind).Select(k => k is not null));
        EditRule = ReactiveCommand.CreateFromTask(() => WriteAsync(Selected!.Own), own.CombineLatest(this.WhenAnyValue(r => r.Kind))
            .Select(t => t.First is not null && t.Second is not null && session() is { IsCompletedSuccessfully: true, Result.Modlist: var modlist } && RuleForm.Of(t.First, modlist) is not null));
        DeleteRule = ReactiveCommand.CreateFromTask(async () => await act.Execute([new RemoveRule(Selected!.Own!)]), own.Select(o => o is not null));
        _subscriptions.Add(Observable.Merge(NewRule.ThrownExceptions, EditRule.ThrownExceptions, DeleteRule.ThrownExceptions).Subscribe(e => problems([ProblemText.Of(e)])));

        async Task WriteAsync(Contract.Rules.Rule? editing)
        {
            using var editor = await RuleEditorViewModel.OpenAsync(await session().ConfigureAwait(true), Kind!.Name, editing).ConfigureAwait(true);
            if (await AskRule.AskAsync(editor).ConfigureAwait(true) && editor.Action is { } action)
            {
                await act.Execute([action]);
            }
        }
        var wanted = targets.CombineLatest(shown, this.WhenAnyValue(r => r.ShowsAll)).Where(t => t.Second).Select(t => (Target: t.First, All: t.Third));
        _subscriptions.Add(wanted.ObserveOn(RxSchedulers.MainThreadScheduler).Subscribe(_ => Status = Strings.RulesWorking));
        _subscriptions.Add(wanted.Latest((w, cancel) => w.All ? Installed() : RowsAsync(session(), w.Target, cancel))
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(a =>
            {
                _unfiltered = a.Result ?? [];
                Status = ProblemText.Optional(a.Error) ?? (_unfiltered.Count > 0 ? null : a.Request.All ? Strings.RulesNoneInstalled : a.Request.Target.Rows.Count == 0 ? Strings.RulesNoRecords : Strings.RulesNone);
                ShowFiltered();
            }));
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

    /// <summary>The tab's record type, which a new rule is over; null with no records.</summary>
    public Core.Records.RecordKind? Kind
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public RuleRowViewModel? Selected
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public ReactiveCommand<Unit, Unit> NewRule { get; }

    /// <summary>Edits the selected rule of the project's own, when the editor can show it.</summary>
    public ReactiveCommand<Unit, Unit> EditRule { get; }

    /// <summary>Takes the selected rule of the project's own back.</summary>
    public ReactiveCommand<Unit, Unit> DeleteRule { get; }

    /// <summary>Asks the view to show the rule editor; true when the rule was saved.</summary>
    public Interaction<RuleEditorViewModel, bool> AskRule { get; } = new();

    public void Dispose() => _subscriptions.Dispose();

    private void ShowFiltered() => Rows = Filter.Length == 0 ? _unfiltered : [.. _unfiltered.Where(r => RuleRows.Holds(r, Filter))];

    private async Task<IReadOnlyList<RuleRowViewModel>> Installed()
    {
        var session = await _session().ConfigureAwait(false);
        if (!_installed.TryGetValue(session, out var read) || read.IsFaulted)
        {
            _installed.AddOrUpdate(session, read = Task.Run(() => InstalledIn(session)));
        }
        return await read.ConfigureAwait(false);
    }

    private static IReadOnlyList<RuleRowViewModel> InstalledIn(ProjectSession session)
    {
        var rules = session.InstalledRules();
        return RuleRows.Installed(rules, Names(session, rules), new RuleLines(session.Modlist).Of, session.Patchers.TraitName);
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
            return RuleRows.Of(rules, Names(session, rules.SelectMany(r => r)), new RuleLines(session.Modlist).Of, session.Patchers.TraitName);
        }, cancel).ConfigureAwait(false);
    }

    // the forms the rules name, as the record panel names them
    private static Func<FormKey, string> Names(ProjectSession session, IEnumerable<RecordRule> rules) =>
        FormNames.Of(session, ChangeText.Forms(rules.SelectMany(r => r.Changes).Select(c => c.Change)));
}
