// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Disposables;
using System.Reactive.Linq;
using PatchStudio.Core.Inspection;
using PatchStudio.Core.Inspection.Filters;
using PatchStudio.Core.Records;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Inspection;

/// <summary>Shows one record's fields across its override chain, filtered.</summary>
internal sealed class InspectorViewModel : ReactiveObject, IDisposable
{
    private readonly CompositeDisposable _subscriptions = [];
    private readonly ShownRequests<(RecordKind Kind, RecordSummary Record)> _requests = new();
    private readonly HashSet<string> _collapsed = [with(StringComparer.Ordinal)];
    private InspectedRecord? _inspected;

    /// <param name="read">Reads a record across its override chain.</param>
    public InspectorViewModel(Func<RecordKind, RecordSummary, Task<InspectedRecord>> read)
    {
        _subscriptions.Add(_requests.Requests
            .Do(r => (Status, Error) = (Formats.Format(Formats.Reading, r.Record.Name ?? r.Record.EditorId ?? r.Record.FormKey.ToString()), null))
            .Latest((r, _) => read(r.Kind, r.Record))
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(a => Loaded(a.Result, ProblemText.Optional(a.Error))));
        _subscriptions.Add(this.WhenAnyValue(i => i.ChangedOnly, i => i.HideHousekeeping, (_, _) => true)
            .Merge(this.WhenAnyValue(i => i.Search).Throttle(TimeSpan.FromMilliseconds(250)).Select(_ => true))
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(_ => Rebuild()));
    }

    public string? Title
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>The record's override chain, one column each.</summary>
    public IReadOnlyList<string> Plugins
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    public IReadOnlyList<InspectorRowViewModel> Rows
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    public bool ChangedOnly
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = true;

    public bool HideHousekeeping
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = true;

    public string Search
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = "";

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

    /// <summary>Whether the panel is in view; records focused while it is not are read once it is.</summary>
    public bool IsShown
    {
        get => _requests.IsShown;
        set => _requests.IsShown = value;
    }

    public void Show(RecordKind kind, RecordSummary record)
    {
        Title = record.Name is { Length: > 0 } name ? $"{name}  {record.FormKey}" : $"{record.EditorId}  {record.FormKey}";
        _requests.Request((kind, record));
    }

    public void Dispose()
    {
        _subscriptions.Dispose();
        _requests.Dispose();
    }

    private void Loaded(InspectedRecord? record, string? error)
    {
        Status = null;
        Error = error;
        _inspected = record;
        // the view builds a column per plugin on each change
        if (!Plugins.SequenceEqual(record?.Layers ?? []))
        {
            Plugins = [.. record?.Layers ?? []];
        }
        Rebuild();
    }

    private AllFilter Filter()
    {
        var filters = new List<IFieldFilter>();
        if (HideHousekeeping)
        {
            filters.Add(new NotFilter(new HousekeepingFilter()));
        }
        if (ChangedOnly)
        {
            filters.Add(new ChangedFilter());
        }
        if (Search.Length > 0)
        {
            filters.Add(new AnyFilter([new NameFilter(Search), new ValueFilter(Search)]));
        }
        return new AllFilter(filters);
    }

    private void Rebuild()
    {
        var rows = new List<InspectorRowViewModel>();
        if (_inspected is { } inspected)
        {
            Flatten(FieldFilters.Apply(inspected.Fields, Filter()), "", 0, rows);
        }
        Rows = rows;
    }

    private void Flatten(IReadOnlyList<InspectedField> fields, string parent, int depth, List<InspectorRowViewModel> rows)
    {
        foreach (var field in fields)
        {
            var path = parent + "/" + field.Name;
            var expanded = !_collapsed.Contains(path);
            rows.Add(new InspectorRowViewModel(field, depth, expanded, Plugins, () => Toggle(path)));
            if (expanded)
            {
                Flatten(field.Children, path, depth + 1, rows);
            }
        }
    }

    private void Toggle(string path)
    {
        if (!_collapsed.Remove(path))
        {
            _collapsed.Add(path);
        }
        Rebuild();
    }
}
