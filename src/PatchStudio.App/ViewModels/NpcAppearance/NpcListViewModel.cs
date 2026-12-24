// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.ObjectModel;
using System.Reactive;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using DynamicData;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Workspaces;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.NpcAppearance;

/// <summary>The modlist's NPCs, searched and filtered, with the face the active layer chose for each and what building it would warn about.</summary>
internal sealed class NpcListViewModel : ReactiveObject, IWorkspaceList, IRowList<NpcRow>, IDisposable
{
    // rows that pass again come back in their place
    private static readonly IComparer<NpcRow> ByName = Comparer<NpcRow>.Create((a, b) => StringComparer.CurrentCultureIgnoreCase.Compare(a.Name, b.Name) is var name and not 0 ? name : string.CompareOrdinal(a.EditorId, b.EditorId));

    private readonly CompositeDisposable _subscriptions = [];
    private readonly SourceList<NpcRow> _rows = new();
    private readonly ReadOnlyObservableCollection<NpcRow> _visibleRows;
    private bool _read;

    public NpcListViewModel()
    {
        _subscriptions.Add(Filters);
        _subscriptions.Add(this.WhenAnyValue(l => l.Search).Skip(1).Throttle(TimeSpan.FromMilliseconds(250)).ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(s => Filters.Search = s));
        _subscriptions.Add(_rows.Connect().Filter(Filters.Passing).Sort(ByName).Bind(out _visibleRows).Subscribe(_ => Summary = Formats.Format(Formats.NpcsSummary, _visibleRows.Count)));
    }

    public NpcFilters Filters { get; } = new();

    private IReadOnlyList<FormKey>? _revealing;

    public ReadOnlyObservableCollection<NpcRow> Rows => _visibleRows;

    public IReadOnlyList<NpcRow> SelectedRows
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    public NpcRow? Selected
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Narrows the NPCs by name or Editor ID.</summary>
    public string Search
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = "";

    /// <summary>How many NPCs are listed.</summary>
    public string Summary
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = "";

    /// <summary>What it is doing; null when it is done.</summary>
    public string? Status
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Why what building the layer would warn about cannot be worked out; null when it can.</summary>
    public string? WarningsError
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Why the NPCs cannot be listed.</summary>
    public string? Error
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Whether NPCs a face mod gives no face of its own are left out, and fixes to head parts and tints with them.</summary>
    public bool ShowsFacesOnly => Filters.Chips.Any(c => c.Kind == NpcFilterKinds.Faces && !c.IsNegated);

    public int StaysOn { get; set; }

    public ReactiveCommand<Unit, int> SelectNext { get; } = ReactiveCommand.Create(() => 1);

    public ReactiveCommand<Unit, int> SelectPrevious { get; } = ReactiveCommand.Create(() => -1);

    public ReactiveCommand<Unit, int>? DoneAndNext => null;

    public ReactiveCommand<Unit, int>? DoneAndPrevious => null;

    /// <summary>Lists the NPCs, keeping the selection; the first time, with NPCs a face mod gives no face of their own left out.</summary>
    public void Read(ModlistNpcs npcs)
    {
        var (selected, focused) = (Keys(SelectedRows), Selected?.Npc.Npc);
        List<NpcRow> rows = [.. npcs.Npcs.Select(n => new NpcRow(n)).Order(ByName)];
        Filters.Show(rows, NpcFilterKinds.Offers(rows));
        if (!_read)
        {
            _read = true;
            Filters.Add(NpcFilterKinds.HasFaces);
        }
        _rows.Edit(all =>
        {
            all.Clear();
            all.AddRange(rows);
        });
        Selected = rows.Find(r => r.Npc.Npc == focused);
        SelectedRows = [.. rows.Where(r => selected.Contains(r.Npc.Npc))];
    }

    /// <summary>Marks the faces the layer chose.</summary>
    /// <param name="faces">The layer's choices.</param>
    /// <param name="nameOf">Names the NPCs whose faces others take.</param>
    public void Show(NpcFaceChoices faces, Func<FormKey, string> nameOf)
    {
        foreach (var row in _rows.Items)
        {
            var choice = faces.Chosen.GetValueOrDefault(row.Npc.Npc);
            if (row == Selected && !Equals(row.Choice, choice))
            {
                StaysOn = 0;
            }
            row.Choice = choice;
            row.Donor = row.Choice?.Donor is { } donor ? nameOf(donor) : null;
        }
        Filters.Refresh();
    }

    /// <summary>Marks the NPCs whose winning FaceGen mesh lacks a head part their winning record gives them.</summary>
    public void ShowFaceGen(IReadOnlySet<FormKey> mismatched)
    {
        foreach (var row in _rows.Items)
        {
            row.FaceGenMismatch = mismatched.Contains(row.Npc.Npc);
        }
        Filters.Refresh();
        Reveal();
    }

    /// <summary>Lists only the NPCs flagged for their FaceGen, selecting the first of those given once it is listed.</summary>
    public void ShowFaceGen(IReadOnlyList<FormKey> npcs)
    {
        if (!Filters.Chips.Any(c => c.Values.Contains(NpcFilterKinds.FaceGen)))
        {
            Filters.Add(NpcFilterKinds.FaceGen);
        }
        _revealing = npcs;
        Reveal();
    }

    private void Reveal()
    {
        if (_revealing is not null && Rows.FirstOrDefault(r => r.FaceGenMismatch && _revealing.Contains(r.Npc.Npc)) is { } row)
        {
            (Selected, _revealing) = (row, null);
        }
    }

    /// <summary>Marks what building the layer would warn about.</summary>
    public void Show(NpcWarnings warnings)
    {
        foreach (var row in _rows.Items)
        {
            row.Warnings = warnings.Of(row.Npc.Npc);
        }
        Filters.Refresh();
    }

    public void Dispose()
    {
        _subscriptions.Dispose();
        _rows.Dispose();
        SelectNext.Dispose();
        SelectPrevious.Dispose();
    }

    private static HashSet<FormKey> Keys(IEnumerable<NpcRow> rows) => [.. rows.Select(r => r.Npc.Npc)];
}
