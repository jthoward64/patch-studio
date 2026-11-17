// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.ObjectModel;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using DynamicData;
using PatchStudio.Core.Records;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>The records of one type, searchable; a project can show several side by side.</summary>
internal sealed class RecordListViewModel : ReactiveObject, IDisposable
{
    private readonly CompositeDisposable _subscriptions = [];
    private readonly SourceList<RecordRowViewModel> _rows = new();
    private readonly ReadOnlyObservableCollection<RecordRowViewModel> _visibleRows;

    /// <param name="kinds">The types to choose from.</param>
    /// <param name="initial">The type shown first.</param>
    /// <param name="read">Reads, or returns the cached, records of a type.</param>
    public RecordListViewModel(IReadOnlyList<RecordKind> kinds, RecordKind? initial, Func<RecordKind, Task<RecordCatalog>> read)
    {
        Kinds = kinds;
        _subscriptions.Add(_rows.Connect()
            .Filter(this.WhenAnyValue(l => l.Search).Throttle(TimeSpan.FromMilliseconds(250)).Select(Matching))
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

    public void Dispose()
    {
        _subscriptions.Dispose();
        _rows.Dispose();
    }

    private static Func<RecordRowViewModel, bool> Matching(string search) => row => search.Length == 0 || row.Matches(search);

    private void Show((RecordCatalog? Catalog, string? Error) result)
    {
        Status = null;
        Error = result.Error;
        Unreadable = result.Catalog is { Unreadable.Count: > 0 } catalog ? Formats.Format(Formats.UnreadablePlugins, catalog.Unreadable.Count) : null;
        _rows.Edit(rows =>
        {
            rows.Clear();
            rows.AddRange(result.Catalog?.Records.Select(r => new RecordRowViewModel(r)) ?? []);
        });
    }
}
