// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Traits;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>A list of Edits, such as a tab's records' or a layer's: the project's own, those made by hand to change or take back here, and those
/// frameworks make in game.</summary>
internal sealed class EditsViewModel : ReactiveObject, IDisposable
{
    private readonly CompositeDisposable _subscriptions = [];
    private readonly Func<Task<ProjectSession>> _session;
    private readonly ReactiveCommand<IReadOnlyList<ProjectAction>, Unit> _act;
    private readonly ReactiveCommand<(EditRowViewModel Row, string Text), Unit> _type;
    private readonly ReactiveCommand<EditRowViewModel, Unit> _flip;
    private readonly ReactiveCommand<EditRowViewModel, Unit> _editRow;
    private readonly System.Reactive.Subjects.Subject<string> _traitAsked = new();
    // what the rows are the Edits of
    private IReadOnlyList<object> _subjects = [];
    private IReadOnlyList<EditRowViewModel> _edits = [];
    // the Edits of the groups opened
    private readonly HashSet<EditKey> _open = [];

    /// <param name="session">The project as it is open now, once it is.</param>
    /// <param name="sources">The Edits to show, each time they or the project change.</param>
    /// <param name="shown">Whether the view is in sight; Edits are read only then.</param>
    /// <param name="act">Records project actions as one undo step.</param>
    /// <param name="problems">Shows failures.</param>
    public EditsViewModel(
        Func<Task<ProjectSession>> session, IObservable<EditsSource> sources, IObservable<bool> shown, ReactiveCommand<IReadOnlyList<ProjectAction>, Unit> act,
        Action<string[]> problems)
    {
        (_session, _act) = (session, act);
        // a source is read once, when first in sight, so coming back into sight with nothing changed reads nothing
        var wanted = sources.Select((source, given) => (Target: source, Given: given)).CombineLatest(shown).Where(t => t.Second).Select(t => t.First)
            .DistinctUntilChanged(t => t.Given).Select(t => t.Target);
        _subscriptions.Add(wanted.ObserveOn(RxSchedulers.MainThreadScheduler).Subscribe(_ => Status = Strings.EditsWorking));
        _subscriptions.Add(wanted.Latest((source, cancel) => RowsAsync(session(), source, cancel))
            .Subscribe(a =>
            {
                // the project changing reads the same records again, right after the change the message is about
                var same = a.Request.Subjects.SequenceEqual(_subjects);
                _edits = a.Result ?? [];
                List(same ? SelectedRows : []);
                if (!same)
                {
                    (_subjects, Message) = (a.Request.Subjects, null);
                }
                Status = ProblemText.Optional(a.Error) ?? (Rows.Count > 0 ? null : !a.Request.HasRecords ? Strings.EditsNoRecords : Strings.EditsNone);
            }));
        var manual = this.WhenAnyValue(e => e.SelectedRows).Select(rows => rows.Any(r => r.IsManual));
        Remove = ReactiveCommand.CreateFromTask(
            async () =>
            {
                Message = null;
                var rows = Each(SelectedRows).Where(r => r.IsManual).Select(r => r.Made).ToList();
                var open = await session().ConfigureAwait(true);
                await act.Execute(ManualEdits.TakeBack(open.Hand, rows));
            },
            manual);
        RemoveFromLayer = ReactiveCommand.CreateFromTask(
            async () =>
            {
                Message = null;
                List<ProjectAction> masks =
                [
                    .. Each(SelectedRows).Select(r => (r.Made.Origin.Own()?.Layer, Entry: new MaskEntry(r.Made.Edit.Target, r.Made.Edit.Change)))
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
        _type = ReactiveCommand.CreateFromTask<(EditRowViewModel Row, string Text)>(typed => TypeAsync(typed.Row.Edits, typed.Text));
        _flip = ReactiveCommand.CreateFromTask<EditRowViewModel>(row => ChangeAsync(row.Edits, InlineEdits.Flipping((SetRecordFlag)row.Made.Edit.Change)));
        _editRow = ReactiveCommand.CreateFromTask<EditRowViewModel>(row => EditAsync([row]));
        _subscriptions.Add(Observable.Merge(Remove.ThrownExceptions, RemoveFromLayer.ThrownExceptions, Edit.ThrownExceptions, _type.ThrownExceptions, _flip.ThrownExceptions, _editRow.ThrownExceptions)
            .Subscribe(e => problems([ProblemText.Of(e)])));
        Toggle = ReactiveCommand.Create<EditRowViewModel>(row =>
        {
            var keys = row.Members.Select(m => m.Key);
            if (row.IsOpen)
            {
                _open.ExceptWith(keys);
            }
            else
            {
                _open.UnionWith(keys);
            }
            List(SelectedRows);
        });
        ShowTrait = ReactiveCommand.Create(
            () => ShowTraitOf(SelectedRows.First(r => r.Trait is not null)),
            this.WhenAnyValue(e => e.SelectedRows).Select(rows => OffersTraits && rows.Any(r => r.Trait is not null)));
    }

    /// <summary>Whether the list can show the Trait that made an Edit, as a Traits tab's can.</summary>
    public bool OffersTraits { get; init; } = true;

    /// <summary>Lists a group's records under it, or no longer.</summary>
    public ReactiveCommand<EditRowViewModel, Unit> Toggle { get; }

    /// <summary>Asks for the Trait that made the first selected Edit that a Trait made to be shown.</summary>
    public ReactiveCommand<Unit, Unit> ShowTrait { get; }

    /// <summary>The Traits, by qualified name, asked to be shown.</summary>
    public IObservable<string> TraitAsked => _traitAsked;

    /// <summary>Asks for the Trait that made the row to be shown; nothing for a row no Trait made, or where the list does not offer Traits.</summary>
    public void ShowTraitOf(EditRowViewModel row)
    {
        if (OffersTraits && row.Trait is { } trait)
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

    /// <summary>Gives a row's typed value the text, on its records only; nothing when it is the value the row has.</summary>
    public Task TypeAsync(EditRowViewModel row, string text) => text.Trim() == row.Value ? Task.CompletedTask : Shown(_type.Execute((row, text)));

    /// <summary>Sets a row's flag the other way, on its records only.</summary>
    public Task FlipAsync(EditRowViewModel row) => Shown(_flip.Execute(row));

    /// <summary>Asks a new value for one row's Edit, for a value not edited in place.</summary>
    public Task EditRowAsync(EditRowViewModel row) => Shown(_editRow.Execute(row));

    // the rows come first, which has the grid drop its selection
    private void List(IReadOnlyList<EditRowViewModel> selected)
    {
        Rows = EditGroups.Of(_edits, _open);
        SelectedRows = EditGroups.Selected(Rows, selected);
    }

    // each Edit once, though a group and a record under it are both selected
    private static List<EditRowViewModel> Each(IEnumerable<EditRowViewModel> rows) => [.. rows.SelectMany(r => r.Edits).DistinctBy(r => r.Made, ReferenceEqualityComparer.Instance)];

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
        var manual = Each(rows).Where(r => r.IsManual).ToList();
        var values = manual.Select(r => r.Value).Distinct().ToList();
        var session = await _session().ConfigureAwait(true);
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
        var choices = await Task.Run(() => (IReadOnlyList<LinkChoice>)[.. LinkTargets.Of(session, set.Link, Contexts(session, rows))
            .Select(r => new LinkChoice(r.FormKey, LinkChoice.Of(r)))]).ConfigureAwait(true);
        var forms = rows.Select(r => ((SetLink)r.Made.Edit.Change).Value).Distinct().ToList();
        return new EditValueViewModel(rows[0].Change, EditValueKind.Link, choices) { Picked = forms is [var only] ? choices.FirstOrDefault(c => c.Form == only) : null };
    }

    private Task TypeAsync(IReadOnlyList<EditRowViewModel> rows, string text)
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
    private async Task ChangeAsync(IReadOnlyList<EditRowViewModel> rows, ManualChange change)
    {
        var session = await _session().ConfigureAwait(true);
        var step = await Task.Run(() =>
        {
            var now = session.Now;
            return change(Contexts(session, rows), now.Hand, session.Modlist, now.Writers);
        }).ConfigureAwait(true);
        if (step.Actions.Count > 0)
        {
            await _act.Execute(step.Actions);
        }
        Message = step.Skipped.Count > 0 ? Formats.Format(Formats.EditSkipped, step.Skipped.Count) : null;
    }

    // a list can hold records of several types
    private static List<IRecordContext> Contexts(ProjectSession session, IEnumerable<EditRowViewModel> rows) =>
        [.. rows.GroupBy(r => r.Kind).SelectMany(g => session.Contexts(g.Key, g.Select(r => r.Summary)))];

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
        Toggle.Dispose();
    }

    private static async Task<IReadOnlyList<EditRowViewModel>> RowsAsync(Task<ProjectSession> sessionTask, EditsSource source, CancellationToken cancel)
    {
        var session = await sessionTask.ConfigureAwait(false);
        return await Task.Run(() => source.Read(session, cancel), cancel).ConfigureAwait(false);
    }
}
