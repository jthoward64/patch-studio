// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.ObjectModel;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using DynamicData;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Records;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>The records of one type, searchable; a project can show several side by side.</summary>
internal sealed class RecordListViewModel : ReactiveObject, IDisposable
{
    private readonly CompositeDisposable _subscriptions = [];
    private readonly SourceList<RecordRowViewModel> _rows = new();
    // refilters after changes are marked; refreshing the rows instead would replace them, losing the grid's selection
    private readonly BehaviorSubject<int> _marks = new(0);
    private readonly ReadOnlyObservableCollection<RecordRowViewModel> _visibleRows;
    private Func<FormKey, string?> _changes = _ => null;
    private readonly Func<Task<IReadOnlyList<OutfitGroup>>> _readOutfits;
    private Lazy<Task<IReadOnlyList<OutfitGroup>>> _outfits;
    private IDisposable? _outfitChoices;

    /// <param name="kinds">The types to choose from.</param>
    /// <param name="initial">The type shown first.</param>
    /// <param name="read">Reads, or returns the cached, records of a type.</param>
    /// <param name="sameMeshes">The records of a type built from the same meshes as some of them.</param>
    /// <param name="outfits">The outfits and what they list, read once.</param>
    public RecordListViewModel(
        IReadOnlyList<RecordKind> kinds, RecordKind? initial, Func<RecordKind, Task<RecordCatalog>> read,
        Func<RecordKind, IReadOnlyList<RecordSummary>, Task<IReadOnlySet<FormKey>>> sameMeshes,
        Func<Task<IReadOnlyList<OutfitGroup>>> outfits)
    {
        Kinds = kinds;
        _readOutfits = outfits;
        _outfits = new Lazy<Task<IReadOnlyList<OutfitGroup>>>(outfits);
        var meshes = this.WhenAnyValue(l => l.SameMeshesOnly)
            .Select(on => on && Kind is { } kind && SelectedRows.Count > 0
                ? Observable.FromAsync(() => sameMeshes(kind, [.. SelectedRows.Select(r => r.Record)])).Select(s => (IReadOnlySet<FormKey>?)s)
                : Observable.Return<IReadOnlySet<FormKey>?>(null));
        var filters = this.WhenAnyValue(l => l.Search).Throttle(TimeSpan.FromMilliseconds(250))
            .CombineLatest(this.WhenAnyValue(l => l.ChangedOnly), this.WhenAnyValue(l => l.Plugin), this.WhenAnyValue(l => l.Outfit), Observable.Switch(meshes), _marks, (search, changedOnly, plugin, outfit, meshes, _) => Matching(search, changedOnly, plugin, outfit, meshes));
        _subscriptions.Add(_rows.Connect()
            .Filter(filters)
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Bind(out _visibleRows)
            .Subscribe(_ => Summary = Formats.Format(Formats.RecordsSummary, _visibleRows.Count)));
        var loads = this.WhenAnyValue(l => l.Kind)
            .Where(k => k is not null)
            .Do(k => (Status, Error, Unreadable) = (Formats.Format(Formats.Reading, k!.Name), null, null))
            .Select(k => Observable.FromAsync(() => read(k!))
                .Select(c => (Catalog: (RecordCatalog?)c, Error: (string?)null))
                .Catch((Exception e) => Observable.Return<(RecordCatalog?, string?)>((null, e.Message))));
        _subscriptions.Add(Observable.Switch(loads)
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(Show));
        Kind = initial;
    }

    public IReadOnlyList<RecordKind> Kinds { get; }

    public RecordKind? Kind
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>What is being read, while it is.</summary>
    public string? Status
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public string? Error
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public string? Unreadable
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public RecordRowViewModel? Selected
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Every selected row; <see cref="Selected"/> is the one focused.</summary>
    public IReadOnlyList<RecordRowViewModel> SelectedRows
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    /// <summary>Only records built from the same meshes as the selection when this was turned on.</summary>
    public bool SameMeshesOnly
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Only records the project changes.</summary>
    public bool ChangedOnly
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>The plugins whose records are listed, each with its count, and every plugin.</summary>
    public IReadOnlyList<PluginChoice> Plugins
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    /// <summary>Every outfit that holds some of the listed records, after a choice of every record.</summary>
    public IReadOnlyList<OutfitChoice> Outfits
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    /// <summary>The outfit narrowed to; every record when null or its choice has none.</summary>
    public OutfitChoice? Outfit
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>The plugin narrowed to; every plugin when null or its choice has none.</summary>
    public PluginChoice? Plugin
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public string Search
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = "";

    public string Summary
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = "";

    public ReadOnlyObservableCollection<RecordRowViewModel> Rows => _visibleRows;

    /// <returns>The selection when the row is in it, else the row alone.</returns>
    /// <param name="row">The row a menu was opened on.</param>
    public IReadOnlyList<RecordRowViewModel> ActedOn(RecordRowViewModel? row) =>
        row is null || SelectedRows.Contains(row) ? SelectedRows : [row];

    /// <returns>A field of each row, a line each in list order; rows without it are left out.</returns>
    public string Lines(IReadOnlyList<RecordRowViewModel> rows, Func<RecordRowViewModel, string?> field)
    {
        var wanted = rows.ToHashSet();
        return string.Join(Environment.NewLine, Rows.Where(wanted.Contains).Select(field).Where(v => !string.IsNullOrEmpty(v)));
    }

    /// <returns>The listed rows not selected.</returns>
    public IReadOnlyList<RecordRowViewModel> Unselected()
    {
        var selected = SelectedRows.ToHashSet();
        return [.. Rows.Where(r => !selected.Contains(r))];
    }

    /// <param name="changes">What the project changes on a record; null for nothing.</param>
    public void MarkChanges(Func<FormKey, string?> changes)
    {
        _changes = changes;
        foreach (var row in _rows.Items)
        {
            row.Changes = changes(row.Record.FormKey);
        }
        _marks.OnNext(_marks.Value + 1);
    }

    public void Dispose()
    {
        _subscriptions.Dispose();
        _outfitChoices?.Dispose();
        _rows.Dispose();
        _marks.Dispose();
    }

    private static Func<RecordRowViewModel, bool> Matching(string search, bool changedOnly, PluginChoice? plugin, OutfitChoice? outfit, IReadOnlySet<FormKey>? meshes) => row =>
        (search.Length == 0 || row.Matches(search))
        && (meshes is null || meshes.Contains(row.Record.FormKey))
        && (!changedOnly || row.Changes is not null)
        && (plugin?.Plugin is not { } only || row.Record.Origin == only)
        && (outfit?.Outfit is not { } group || group.Items.Contains(row.Record.FormKey));

    private void Show((RecordCatalog? Catalog, string? Error) result)
    {
        Status = null;
        Error = result.Error;
        SelectedRows = [];
        Unreadable = result.Catalog is { Unreadable.Count: > 0 } catalog ? Formats.Format(Formats.UnreadablePlugins, catalog.Unreadable.Count) : null;
        var all = new PluginChoice(null, Strings.RecordsAllPlugins);
        Plugins =
        [
            all,
            .. (result.Catalog?.Records ?? []).GroupBy(r => r.Origin).OrderBy(g => g.Key.FileName.String, StringComparer.OrdinalIgnoreCase)
                .Select(g => new PluginChoice(g.Key, Formats.Format(Formats.RecordsPluginChoice, g.Key.FileName.String, g.Count()))),
        ];
        Plugin = all;
        var anyOutfit = new OutfitChoice(null, Strings.RecordsAllOutfits);
        Outfits = [anyOutfit];
        Outfit = anyOutfit;
        var listed = (result.Catalog?.Records ?? []).Select(r => r.FormKey).ToHashSet();
        _outfitChoices?.Dispose();
        _outfitChoices = Observable.FromAsync(() => _outfits.Value)
            .Select(groups => groups.Select(g => (Group: g, Count: g.Items.Count(listed.Contains))).Where(g => g.Count > 0).ToList())
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(
                groups => Outfits = [anyOutfit, .. groups.Select(g => new OutfitChoice(g.Group, Formats.Format(Formats.RecordsPluginChoice, g.Group.Label, g.Count)))],
                e =>
                {
                    // the next record type tries again
                    _outfits = new Lazy<Task<IReadOnlyList<OutfitGroup>>>(_readOutfits);
                    Outfits = [anyOutfit, new OutfitChoice(null, Formats.Format(Formats.RecordsOutfitsFailed, e.Message))];
                });
        SameMeshesOnly = false;
        _rows.Edit(rows =>
        {
            rows.Clear();
            rows.AddRange(result.Catalog?.Records.Select(r => new RecordRowViewModel(r) { Changes = _changes(r.FormKey) }) ?? []);
        });
    }
}
