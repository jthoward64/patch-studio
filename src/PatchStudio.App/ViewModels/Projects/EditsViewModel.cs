// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Traits;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>A tab's records' Edits: the project's own, those made by hand to change or take back here, and those frameworks make in game.</summary>
internal sealed class EditsViewModel : ReactiveObject, IDisposable
{
    private readonly CompositeDisposable _subscriptions = [];

    /// <param name="session">The project, once open.</param>
    /// <param name="targets">The tab's records, each time they or the project change.</param>
    /// <param name="shown">Whether the view is in sight; Edits are read only then.</param>
    /// <param name="act">Records project actions as one undo step.</param>
    /// <param name="problems">Shows failures.</param>
    public EditsViewModel(
        Task<ProjectSession> session, IObservable<TraitsTarget> targets, IObservable<bool> shown, ReactiveCommand<IReadOnlyList<ProjectAction>, Unit> act,
        Action<string[]> problems)
    {
        var wanted = targets.CombineLatest(shown).Where(t => t.Second).Select(t => t.First);
        _subscriptions.Add(wanted.ObserveOn(RxSchedulers.MainThreadScheduler).Subscribe(_ => Status = Strings.EditsWorking));
        _subscriptions.Add(Observable.Switch(wanted.Select(target => Observable.FromAsync(cancel => RowsAsync(session, target, cancel)).Select(rows => (target, rows))))
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(r =>
            {
                (Rows, SelectedRows) = (r.rows, []);
                Status = r.rows.Count > 0 ? null : r.target.Rows.Count == 0 ? Strings.EditsNoRecords : Strings.EditsNone;
            }, e => problems([e.Message])));
        var manual = this.WhenAnyValue(e => e.SelectedRows).Select(rows => rows.Any(r => r.IsManual));
        Remove = ReactiveCommand.CreateFromObservable(() => act.Execute(ManualEdits.TakeBack(SelectedRows.Where(r => r.IsManual).Select(r => r.Made))), manual);
        _subscriptions.Add(Remove.ThrownExceptions.Subscribe(e => problems([e.Message])));
    }

    public IReadOnlyList<EditRowViewModel> Rows
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    public IReadOnlyList<EditRowViewModel> SelectedRows
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    /// <summary>What to say in place of rows, such as that they are being read; null with rows to show.</summary>
    public string? Status
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = Strings.EditsNoRecords;

    /// <summary>Takes back the selected Edits made by hand, as one undo step.</summary>
    public ReactiveCommand<Unit, Unit> Remove { get; }

    public void Dispose()
    {
        _subscriptions.Dispose();
        Remove.Dispose();
    }

    private static async Task<IReadOnlyList<EditRowViewModel>> RowsAsync(Task<ProjectSession> sessionTask, TraitsTarget target, CancellationToken cancel)
    {
        if (target is not { Kind: { } kind, Rows.Count: > 0 })
        {
            return [];
        }
        var session = await sessionTask.ConfigureAwait(false);
        return await Task.Run(() =>
        {
            var replay = session.Replay;
            var made = replay.Edits.ToLookup(e => e.Edit.Target);
            List<(string, IReadOnlyList<AppliedEdit>)> edits = [];
            foreach (var (row, record) in target.Rows.Zip(session.Contexts(kind, target.Rows.Select(r => r.Record))))
            {
                cancel.ThrowIfCancellationRequested();
                edits.Add((row.Name, [.. made[record.FormKey], .. session.Baseline(record)]));
            }
            var forms = edits.SelectMany(e => e.Item2).Select(e => e.Edit.Change).ToList();
            var names = session.Records.ResolveAmong(ChangeText.Forms(forms), session.Records.Kinds)
                .ToDictionary(r => r.Key, r => session.Catalog(r.Value.Kind).Find(r.Key) is { } summary ? LinkChoice.Of(summary) : r.Key.ToString());
            return EditRows.Of(edits, form => names.GetValueOrDefault(form) ?? form.ToString(),
                trait => session.Patchers.FindTrait(trait)?.Trait.Info.DisplayName ?? trait);
        }, cancel).ConfigureAwait(false);
    }
}
