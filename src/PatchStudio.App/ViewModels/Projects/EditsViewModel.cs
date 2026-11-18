// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Traits;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>A tab's records' Edits: the project's own, those made by hand to change or take back here, and those frameworks make in game.</summary>
internal sealed class EditsViewModel : ReactiveObject, IDisposable
{
    private readonly CompositeDisposable _subscriptions = [];
    private readonly Task<ProjectSession> _session;
    private readonly ReactiveCommand<IReadOnlyList<ProjectAction>, Unit> _act;

    /// <param name="session">The project, once open.</param>
    /// <param name="targets">The tab's records, each time they or the project change.</param>
    /// <param name="shown">Whether the view is in sight; Edits are read only then.</param>
    /// <param name="act">Records project actions as one undo step.</param>
    /// <param name="problems">Shows failures.</param>
    public EditsViewModel(
        Task<ProjectSession> session, IObservable<TraitsTarget> targets, IObservable<bool> shown, ReactiveCommand<IReadOnlyList<ProjectAction>, Unit> act,
        Action<string[]> problems)
    {
        (_session, _act) = (session, act);
        var wanted = targets.CombineLatest(shown).Where(t => t.Second).Select(t => t.First);
        _subscriptions.Add(wanted.ObserveOn(RxSchedulers.MainThreadScheduler).Subscribe(_ => Status = Strings.EditsWorking));
        _subscriptions.Add(Observable.Switch(wanted.Select(target => Observable.FromAsync(cancel => RowsAsync(session, target, cancel)).Select(rows => (target, rows))))
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(r =>
            {
                (Rows, SelectedRows, Message) = (r.rows, [], null);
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

    /// <summary>Why the last change was not made, or how much of it was skipped; null when it was made whole.</summary>
    public string? Message
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Takes back the selected Edits made by hand, as one undo step.</summary>
    public ReactiveCommand<Unit, Unit> Remove { get; }

    /// <summary>Gives a row's typed value the text, on its record only.</summary>
    public Task TypeAsync(EditRowViewModel row, string text)
    {
        try
        {
            return ChangeAsync(row, InlineEdits.Typing(row.Made.Edit.Change, text));
        }
        catch (FormatException e)
        {
            Message = e.Message;
            return Task.CompletedTask;
        }
    }

    /// <summary>Sets a row's flag the other way, on its record only.</summary>
    public Task FlipAsync(EditRowViewModel row) => ChangeAsync(row, InlineEdits.Flipping((Contract.Edits.SetRecordFlag)row.Made.Edit.Change));

    // the record panel's own change, made to the row's record alone as one undo step
    private async Task ChangeAsync(EditRowViewModel row, ManualChange change)
    {
        var session = await _session.ConfigureAwait(true);
        var step = await Task.Run(() => change(session.Contexts(row.Kind, [row.Summary]), session.Replay, session.Writers)).ConfigureAwait(true);
        if (step.Actions.Count > 0)
        {
            await _act.Execute(step.Actions);
        }
        Message = step.Skipped > 0 ? Formats.Format(Formats.EditSkipped, step.Skipped) : null;
    }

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
            List<(RecordSummary, string, IReadOnlyList<AppliedEdit>)> edits = [];
            foreach (var (row, record) in target.Rows.Zip(session.Contexts(kind, target.Rows.Select(r => r.Record))))
            {
                cancel.ThrowIfCancellationRequested();
                edits.Add((row.Record, row.Name, [.. made[record.FormKey], .. session.Baseline(record)]));
            }
            var forms = edits.SelectMany(e => e.Item3).Select(e => e.Edit.Change).ToList();
            var names = session.Records.ResolveAmong(ChangeText.Forms(forms), session.Records.Kinds)
                .ToDictionary(r => r.Key, r => session.Catalog(r.Value.Kind).Find(r.Key) is { } summary ? LinkChoice.Of(summary) : r.Key.ToString());
            return EditRows.Of(kind, edits, form => names.GetValueOrDefault(form) ?? form.ToString(),
                trait => session.Patchers.FindTrait(trait)?.Trait.Info.DisplayName ?? trait);
        }, cancel).ConfigureAwait(false);
    }
}
