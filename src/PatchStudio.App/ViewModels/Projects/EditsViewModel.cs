// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using PatchStudio.Contract.Edits;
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
    private readonly ReactiveCommand<(EditRowViewModel Row, string Text), Unit> _type;
    private readonly ReactiveCommand<EditRowViewModel, Unit> _flip;
    private readonly ReactiveCommand<EditRowViewModel, Unit> _editRow;
    private readonly System.Reactive.Subjects.Subject<string> _traitAsked = new();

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
        // a target is read once, when first in sight, so coming back into sight with nothing changed reads nothing
        var wanted = targets.Select((target, given) => (Target: target, Given: given)).CombineLatest(shown).Where(t => t.Second).Select(t => t.First)
            .DistinctUntilChanged(t => t.Given).Select(t => t.Target);
        _subscriptions.Add(wanted.ObserveOn(RxSchedulers.MainThreadScheduler).Subscribe(_ => Status = Strings.EditsWorking));
        _subscriptions.Add(wanted.Latest((target, cancel) => RowsAsync(session, target, cancel))
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(a =>
            {
                (Rows, SelectedRows, Message) = (a.Result ?? [], [], null);
                Status = ProblemText.Optional(a.Error) ?? (Rows.Count > 0 ? null : a.Request.Rows.Count == 0 ? Strings.EditsNoRecords : Strings.EditsNone);
            }));
        var manual = this.WhenAnyValue(e => e.SelectedRows).Select(rows => rows.Any(r => r.IsManual));
        Remove = ReactiveCommand.CreateFromObservable(() => act.Execute(ManualEdits.TakeBack(SelectedRows.Where(r => r.IsManual).Select(r => r.Made))), manual);
        RemoveFromLayer = ReactiveCommand.CreateFromTask(
            async () =>
            {
                List<ProjectAction> masks =
                [
                    .. SelectedRows.Select(r => (r.Made.Origin.Own()?.Layer, Entry: new MaskEntry(r.Made.Edit.Target, r.Made.Edit.Change)))
                        .Where(m => m.Layer is not null)
                        .GroupBy(m => m.Layer!, StringComparer.Ordinal)
                        .Select(g => new MaskEdits(g.Key, [.. g.Select(m => m.Entry)])),
                ];
                if (masks.Count > 0)
                {
                    await act.Execute(masks);
                }
            },
            this.WhenAnyValue(e => e.SelectedRows).Select(rows => rows.Any(r => r.Made.Origin.Own()?.Layer is not null)));
        Edit = ReactiveCommand.CreateFromTask(() => EditAsync(SelectedRows), this.WhenAnyValue(e => e.SelectedRows).Select(rows => Shared(rows) is not null));
        _type = ReactiveCommand.CreateFromTask<(EditRowViewModel Row, string Text)>(typed => TypeAsync([typed.Row], typed.Text));
        _flip = ReactiveCommand.CreateFromTask<EditRowViewModel>(row => ChangeAsync([row], InlineEdits.Flipping((SetRecordFlag)row.Made.Edit.Change)));
        _editRow = ReactiveCommand.CreateFromTask<EditRowViewModel>(row => EditAsync([row]));
        _subscriptions.Add(Observable.Merge(Remove.ThrownExceptions, RemoveFromLayer.ThrownExceptions, Edit.ThrownExceptions, _type.ThrownExceptions, _flip.ThrownExceptions, _editRow.ThrownExceptions)
            .Subscribe(e => problems([ProblemText.Of(e)])));
        ShowTrait = ReactiveCommand.Create(
            () => ShowTraitOf(SelectedRows.First(r => r.Trait is not null)),
            this.WhenAnyValue(e => e.SelectedRows).Select(rows => rows.Any(r => r.Trait is not null)));
    }

    /// <summary>Asks for the Trait that made the first selected Edit that a Trait made to be shown.</summary>
    public ReactiveCommand<Unit, Unit> ShowTrait { get; }

    /// <summary>The Traits, by qualified name, asked to be shown.</summary>
    public IObservable<string> TraitAsked => _traitAsked;

    /// <summary>Asks for the Trait that made the row to be shown; nothing for a row no Trait made.</summary>
    public void ShowTraitOf(EditRowViewModel row)
    {
        if (row.Trait is { } trait)
        {
            _traitAsked.OnNext(trait);
        }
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

    /// <summary>Asks a new value for the selected Edits made by hand, all of one kind, and gives it to their records as one undo step.</summary>
    public ReactiveCommand<Unit, Unit> Edit { get; }

    /// <summary>Leaves the selected Edits out of the layers that make them, as one undo step.</summary>
    public ReactiveCommand<Unit, Unit> RemoveFromLayer { get; }

    /// <summary>Asks the new value; true once given.</summary>
    public Interaction<EditValueViewModel, bool> AskValue { get; } = new();

    /// <summary>Gives a row's typed value the text, on its record only; nothing when it is the value the row has.</summary>
    public Task TypeAsync(EditRowViewModel row, string text) => text.Trim() == row.Value ? Task.CompletedTask : Shown(_type.Execute((row, text)));

    /// <summary>Sets a row's flag the other way, on its record only.</summary>
    public Task FlipAsync(EditRowViewModel row) => Shown(_flip.Execute(row));

    /// <summary>Asks a new value for one row's Edit, for a value not edited in place.</summary>
    public Task EditRowAsync(EditRowViewModel row) => Shown(_editRow.Execute(row));

    // ends when the change does; a failure is shown as a problem, as the commands' are, so the view awaits none
    private static Task<Unit> Shown(IObservable<Unit> change) => change.Catch(Observable.Empty<Unit>()).DefaultIfEmpty().ToTask();

    // the one change the rows' hand-made Edits make, when they all change the same part and it takes a value
    private static Change? Shared(IReadOnlyList<EditRowViewModel> rows)
    {
        var changes = rows.Where(r => r.IsManual).Select(r => r.Made.Edit.Change).ToList();
        return changes is [var first, ..] && first is SetName or AddNameTag or SetDescription or SetField or SetRecordFlag or SetLink
            && changes.All(c => Equals(ChangeParts.Of(c), ChangeParts.Of(first))) ? first : null;
    }

    private async Task EditAsync(IReadOnlyList<EditRowViewModel> rows)
    {
        if (Shared(rows) is not { } change)
        {
            return;
        }
        var manual = rows.Where(r => r.IsManual).ToList();
        var values = manual.Select(r => r.Value).Distinct().ToList();
        var session = await _session.ConfigureAwait(true);
        var ask = change switch
        {
            SetRecordFlag => new EditValueViewModel(manual[0].Change, EditValueKind.Flag, []) { IsOn = manual.All(r => ((SetRecordFlag)r.Made.Edit.Change).On) },
            SetLink set => await LinkAsync(session, manual, set).ConfigureAwait(true),
            _ => new EditValueViewModel(manual[0].Change, EditValueKind.Typed, []) { Text = values is [var only] ? only : "" },
        };
        if (!await AskValue.AskAsync(ask).ConfigureAwait(true))
        {
            return;
        }
        switch (change)
        {
            case SetRecordFlag flag:
                await ChangeAsync(manual, (r, p, m, w) => ManualEdits.SetRecordFlag(r, p, flag.Flag, ask.IsOn, m, w)).ConfigureAwait(true);
                break;
            case SetLink set:
                await ChangeAsync(manual, (r, p, _, w) => ManualEdits.SetLink(r, p, set.Link, ask.Picked?.Form, w)).ConfigureAwait(true);
                break;
            default:
                await TypeAsync(manual, ask.Text).ConfigureAwait(true);
                break;
        }
    }

    private static async Task<EditValueViewModel> LinkAsync(ProjectSession session, List<EditRowViewModel> rows, SetLink set)
    {
        var choices = await Task.Run(() => (IReadOnlyList<LinkChoice>)[.. LinkTargets.Of(session, set.Link, session.Contexts(rows[0].Kind, rows.Select(r => r.Summary)))
            .Select(r => new LinkChoice(r.FormKey, LinkChoice.Of(r)))]).ConfigureAwait(true);
        var forms = rows.Select(r => ((SetLink)r.Made.Edit.Change).Value).Distinct().ToList();
        return new EditValueViewModel(rows[0].Change, EditValueKind.Link, choices) { Picked = forms is [var only] ? choices.FirstOrDefault(c => c.Form == only) : null };
    }

    private Task TypeAsync(List<EditRowViewModel> rows, string text)
    {
        try
        {
            return ChangeAsync(rows, InlineEdits.Typing(rows[0].Made.Edit.Change, text));
        }
        catch (FormatException e)
        {
            Message = ProblemText.Of(e);
            return Task.CompletedTask;
        }
    }

    // the record panel's own change, made to the rows' records alone as one undo step
    private async Task ChangeAsync(List<EditRowViewModel> rows, ManualChange change)
    {
        var session = await _session.ConfigureAwait(true);
        var step = await Task.Run(() => change(session.Contexts(rows[0].Kind, rows.Select(r => r.Summary)), session.Replay, session.Modlist, session.Writers)).ConfigureAwait(true);
        if (step.Actions.Count > 0)
        {
            await _act.Execute(step.Actions);
        }
        Message = step.Skipped.Count > 0 ? Formats.Format(Formats.EditSkipped, step.Skipped.Count) : null;
    }

    public void Dispose()
    {
        _traitAsked.Dispose();
        _subscriptions.Dispose();
        Remove.Dispose();
        Edit.Dispose();
        RemoveFromLayer.Dispose();
        _type.Dispose();
        _flip.Dispose();
        _editRow.Dispose();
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
            var made = replay.EditsOn;
            List<(RecordSummary, string, IReadOnlyList<AppliedEdit>)> edits = [];
            foreach (var (row, record) in target.Rows.Zip(session.Contexts(kind, target.Rows.Select(r => r.Record))))
            {
                cancel.ThrowIfCancellationRequested();
                edits.Add((row.Record, row.Name, [.. made[record.FormKey], .. session.Baseline(record)]));
            }
            var forms = edits.SelectMany(e => e.Item3).Select(e => e.Edit.Change).ToList();
            return EditRows.Of(kind, edits, FormNames.Of(session, ChangeText.Forms(forms)), session.Patchers.TraitName, session.Modlist.ModOf);
        }, cancel).ConfigureAwait(false);
    }
}
