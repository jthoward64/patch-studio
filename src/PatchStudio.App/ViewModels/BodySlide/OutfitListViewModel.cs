// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.ObjectModel;
using System.Reactive;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using DynamicData;
using PatchStudio.BodySlide;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Workspaces;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.BodySlide;

/// <summary>The modlist's outfits, searched and filtered, with those the active layer has marked.</summary>
internal sealed class OutfitListViewModel : ReactiveObject, IWorkspaceList, IRowList<OutfitRow>, IDisposable
{
    private readonly CompositeDisposable _subscriptions = [];
    private readonly SourceList<OutfitRow> _rows = new();
    private readonly ReadOnlyObservableCollection<OutfitRow> _visibleRows;
    private readonly bool _readOnly;
    private ModlistOutfits? _outfits;
    private LayerOutfits? _layer;

    /// <param name="actions">What can be done to the active layer.</param>
    /// <param name="readOnly">Whether it cannot be changed.</param>
    public OutfitListViewModel(OutfitActions actions, bool readOnly)
    {
        _readOnly = readOnly;
        _subscriptions.Add(Filters);
        _subscriptions.Add(this.WhenAnyValue(l => l.Search).Skip(1).Throttle(TimeSpan.FromMilliseconds(250)).ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(s => Filters.Search = s));
        _subscriptions.Add(_rows.Connect().Filter(Filters.Passing).Bind(out _visibleRows).Subscribe(_ => Summary = Formats.Format(Formats.OutfitsSummary, _visibleRows.Count)));
        PickInConflicts = ReactiveCommand.Create<OutfitRow?>(row =>
        {
            if (_outfits is { } outfits)
            {
                var picked = Ids(ActedOn(row));
                actions.Change(c => Ties.Pick(outfits.Outfits, c, picked));
            }
        });
        Customize = ReactiveCommand.Create<OutfitRow?>(row => actions.Customize(Held(row, true)));
        Add = ReactiveCommand.Create<OutfitRow?>(row => actions.Add(Held(row, false)));
        Remove = ReactiveCommand.Create<OutfitRow?>(row => actions.Remove(Held(row, true)));
    }

    public OutfitFilters Filters { get; } = new();

    public ReadOnlyObservableCollection<OutfitRow> Rows => _visibleRows;

    public IReadOnlyList<OutfitRow> SelectedRows
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    public OutfitRow? Selected
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Narrows the outfits by name or file.</summary>
    public string Search
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = "";

    /// <summary>How many outfits are listed.</summary>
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

    /// <summary>Why the outfits cannot be listed.</summary>
    public string? Error
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public int StaysOn { get; set; }

    public ReactiveCommand<Unit, int> SelectNext { get; } = ReactiveCommand.Create(() => 1);

    public ReactiveCommand<Unit, int> SelectPrevious { get; } = ReactiveCommand.Create(() => -1);

    public ReactiveCommand<Unit, int>? DoneAndNext => null;

    public ReactiveCommand<Unit, int>? DoneAndPrevious => null;

    /// <summary>Has the row's outfit, or the selection's, win over the others the layer has for the same file.</summary>
    public ReactiveCommand<OutfitRow?, Unit> PickInConflicts { get; }

    /// <summary>Puts the row's outfit, or the selection's, as the batch layer has them built, into a custom one.</summary>
    public ReactiveCommand<OutfitRow?, Unit> Customize { get; }

    /// <summary>Puts the row's outfit, or the selection's, into the custom layer.</summary>
    public ReactiveCommand<OutfitRow?, Unit> Add { get; }

    /// <summary>Takes the row's outfit, or the selection's, out of the custom layer.</summary>
    public ReactiveCommand<OutfitRow?, Unit> Remove { get; }

    /// <summary>Whether the active layer is a custom one.</summary>
    public bool IsCustom => _layer?.Choices.Custom is not null;

    /// <returns>Whether any of the outfits acted on is in the layer, or, when not <paramref name="held"/>, is not.</returns>
    public bool CanChange(OutfitRow? row, bool held) => !_readOnly && _layer is not null && Held(row, held).Count > 0;

    /// <returns>Whether <see cref="PickInConflicts"/> would change anything.</returns>
    public bool CanPick(OutfitRow? row) =>
        !_readOnly && _outfits is { } outfits && _layer is { } layer && !ReferenceEquals(Ties.Pick(outfits.Outfits, layer.Choices, Ids(ActedOn(row))), layer.Choices);

    /// <returns>The selection when the row is in it or null, else the row alone.</returns>
    public IReadOnlyList<OutfitRow> ActedOn(OutfitRow? row) => row is null || SelectedRows.Contains(row) ? SelectedRows : [row];

    /// <returns>The names of the rows acted on, a line each in list order.</returns>
    public string Names(OutfitRow? row)
    {
        var wanted = ActedOn(row).ToHashSet();
        return string.Join(Environment.NewLine, Rows.Where(wanted.Contains).Select(r => r.Name));
    }

    /// <summary>Lists the modlist's outfits, keeping the selection.</summary>
    public void Read(ModlistOutfits outfits)
    {
        var (selected, focused) = (Ids(SelectedRows), Selected?.Outfit.Id);
        (_outfits, _layer) = (outfits, null);
        List<OutfitRow> rows =
        [
            .. outfits.Outfits.Outfits.OrderBy(o => o.Id.Name, StringComparer.CurrentCultureIgnoreCase).Select(o => new OutfitRow(o, outfits.Memberships[o.Id])),
        ];
        Filters.Show(rows, OutfitFilterKinds.Offers(outfits));
        _rows.Edit(all =>
        {
            all.Clear();
            all.AddRange(rows);
        });
        Selected = rows.Find(r => r.Outfit.Id == focused);
        SelectedRows = [.. rows.Where(r => selected.Contains(r.Outfit.Id))];
    }

    /// <summary>Selects outfits, the first in focus, whether the list is narrowed to them or not.</summary>
    public void Find(IReadOnlyList<OutfitId> outfits)
    {
        var rows = _rows.Items.Where(r => outfits.Contains(r.Outfit.Id)).OrderBy(r => outfits.Index().First(o => o.Item == r.Outfit.Id).Index).ToList();
        Selected = rows.FirstOrDefault();
        SelectedRows = rows;
    }

    /// <summary>Marks the outfits the layer has.</summary>
    public void Show(LayerOutfits layer)
    {
        _layer = layer;
        var tied = layer.Ties.SelectMany(t => t.Outfits).Select(o => o.Id).ToHashSet();
        foreach (var row in _rows.Items)
        {
            if (row == Selected && row.InLayer != layer.Chosen.Contains(row.Outfit.Id))
            {
                StaysOn = 0;
            }
            (row.InLayer, row.IsTied) = (layer.Chosen.Contains(row.Outfit.Id), tied.Contains(row.Outfit.Id));
        }
        Filters.Refresh();
    }

    public void Dispose()
    {
        _subscriptions.Dispose();
        _rows.Dispose();
        SelectNext.Dispose();
        SelectPrevious.Dispose();
        PickInConflicts.Dispose();
        Customize.Dispose();
        Add.Dispose();
        Remove.Dispose();
    }

    private HashSet<OutfitId> Held(OutfitRow? row, bool held) => Ids(ActedOn(row).Where(r => (r.InLayer || r.IsTied) == held));

    private static HashSet<OutfitId> Ids(IEnumerable<OutfitRow> rows) => [.. rows.Select(r => r.Outfit.Id)];
}
