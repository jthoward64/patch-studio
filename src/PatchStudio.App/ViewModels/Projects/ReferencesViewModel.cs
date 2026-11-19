// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Records;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Traits;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>The placed references of the base objects the current Traits tab shows, with actions on the ones picked.</summary>
internal sealed class ReferencesViewModel : ReactiveObject, IDisposable
{
    private readonly Func<IReadOnlyList<IndexedReference>, ManualChange, Task<int>> _change;
    private readonly Func<IReadOnlyList<IndexedReference>, Task<IReadOnlyList<LinkChoice>>> _bases;
    private readonly Subject<TraitsTarget> _requests = new();
    private TraitsTarget? _target;

    /// <param name="read">The references of a tab's records; none for records that are not base objects.</param>
    /// <param name="change">Makes a change to references as one undo step; returns how many Edits no writer could express.</param>
    /// <param name="bases">The base objects references can be swapped to.</param>
    /// <param name="keep">Opens references in a Traits tab of their own.</param>
    public ReferencesViewModel(
        Func<TraitsTarget, Task<IReadOnlyList<ReferenceRowViewModel>>> read, Func<IReadOnlyList<IndexedReference>, ManualChange, Task<int>> change,
        Func<IReadOnlyList<IndexedReference>, Task<IReadOnlyList<LinkChoice>>> bases, Action<IReadOnlyList<IndexedReference>> keep)
    {
        (_change, _bases) = (change, bases);
        var picked = this.WhenAnyValue(r => r.SelectedRows, r => r.MenuRow, (_, _) => ActedOn.Count > 0);
        Disable = ReactiveCommand.CreateFromTask(() => SetDisabledAsync(true), picked);
        Enable = ReactiveCommand.CreateFromTask(() => SetDisabledAsync(false), picked);
        Swap = ReactiveCommand.CreateFromTask(SwapAsync, picked);
        Open = ReactiveCommand.Create(() => keep([.. ActedOn.Select(r => r.Reference)]), picked);
        Observable.Merge(Disable.ThrownExceptions, Enable.ThrownExceptions, Swap.ThrownExceptions, Open.ThrownExceptions).Subscribe(e => Message = ProblemText.Of(e));
        _requests.Latest((target, _) => read(target)).ObserveOn(RxSchedulers.MainThreadScheduler).Subscribe(a =>
            (Rows, SelectedRows, MenuRow, Status) = (a.Result ?? [], [], null, ProblemText.Optional(a.Error) ?? (a.Result!.Count == 0 ? Strings.ReferencesNone : null)));
    }

    /// <summary>Whether the panel is in view; references are read only then.</summary>
    public bool IsShown
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            if (value && _target is { } target)
            {
                Read(target);
            }
        }
    }

    public IReadOnlyList<ReferenceRowViewModel> Rows
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    /// <summary>Pushed from the grid, which cannot bind its selected items.</summary>
    public IReadOnlyList<ReferenceRowViewModel> SelectedRows
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    /// <summary>The row a menu was opened on, which right-clicking does not select; null for the selection.</summary>
    public ReferenceRowViewModel? MenuRow
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>The selection when the menu row is in it or there is none, else the menu row alone.</summary>
    public IReadOnlyList<ReferenceRowViewModel> ActedOn => MenuRow is not { } row || SelectedRows.Contains(row) ? SelectedRows : [row];

    /// <summary>What the panel is doing or why it is empty; null while it lists references.</summary>
    public string? Status
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Why the last change was not, or not wholly, made.</summary>
    public string? Message
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public ReactiveCommand<Unit, Unit> Disable { get; }

    public ReactiveCommand<Unit, Unit> Enable { get; }

    public ReactiveCommand<Unit, Unit> Swap { get; }

    public ReactiveCommand<Unit, Unit> Open { get; }

    /// <summary>Asks for the base object to swap the picked references to: true once one is picked.</summary>
    public Interaction<PickRecordViewModel, bool> AskBase { get; } = new();

    /// <summary>Follows the records the current Traits tab shows.</summary>
    public void Show(TraitsTarget target)
    {
        _target = target;
        if (IsShown)
        {
            Read(target);
        }
    }

    public void Dispose() => _requests.Dispose();

    private void Read(TraitsTarget target)
    {
        Status = Strings.ReferencesReading;
        _requests.OnNext(target);
    }

    private async Task SetDisabledAsync(bool disabled) =>
        Report(await _change([.. ActedOn.Select(r => r.Reference)], (r, p, m, w) => ManualEdits.SetRecordFlag(r, p, RecordFlagKind.InitiallyDisabled, disabled, m, w)).ConfigureAwait(true));

    private async Task SwapAsync()
    {
        var references = ActedOn.Select(r => r.Reference).ToList();
        var pick = new PickRecordViewModel(Strings.ReferencesSwapTitle, await _bases(references).ConfigureAwait(true));
        if (!await AskBase.Handle(pick).ConfigureAwait(true) || pick.Picked?.Form is not { } form)
        {
            return;
        }
        Report(await _change(references, (r, p, _, w) => ManualEdits.SetLink(r, p, RecordLink.BaseObject, form, w)).ConfigureAwait(true));
    }

    private void Report(int skipped) => Message = skipped > 0 ? Formats.Format(Formats.EditSkipped, skipped) : null;
}
