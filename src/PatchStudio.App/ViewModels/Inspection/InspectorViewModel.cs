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

/// <summary>Shows one record's fields with their effective values and what set each, and each layer's value on request, filtered.</summary>
internal sealed class InspectorViewModel : ReactiveObject, IDisposable
{
    private readonly CompositeDisposable _subscriptions = [];
    private readonly ShownRequests<(RecordKind Kind, RecordSummary Record)?> _requests = new();
    // fields shown otherwise than by default
    private readonly HashSet<string> _toggled = [with(StringComparer.Ordinal)];
    private InspectedRecord? _inspected;

    /// <param name="read">Reads a record across its override chain.</param>
    public InspectorViewModel(Func<RecordKind, RecordSummary, Task<InspectedRecord>> read)
    {
        _subscriptions.Add(_requests.Requests
            .Do(r => (Status, Error) = (r is { Record: var record } ? Formats.Format(Formats.Reading, record.Name ?? record.EditorId ?? record.FormKey.ToString()) : null, null))
            .Latest(async (r, _) => r is var (kind, record) ? await read(kind, record).ConfigureAwait(false) : null)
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

    /// <summary>Why no field is shown, when none is for a record.</summary>
    public string? Empty
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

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
        Title = TitleOf(record);
        _requests.Request((kind, record));
    }

    /// <summary>Shows the record as the modlist read again has it, also out of view; nothing when null.</summary>
    public void Move((RecordKind Kind, RecordSummary Record)? shown)
    {
        Title = shown is var (_, record) ? TitleOf(record) : null;
        _requests.Again(shown);
    }

    private static string TitleOf(RecordSummary record) =>
        record.Name is { Length: > 0 } name ? $"{name}  {record.FormKey}" : $"{record.EditorId}  {record.FormKey}";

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
            filters.Add(new AnyFilter([new NameFilter(Search), new ShownNameFilter(Search), new ValueFilter(Search)]));
        }
        return new AllFilter(filters);
    }

    private void Rebuild()
    {
        var rows = new List<InspectorRowViewModel>();
        if (_inspected is { } inspected)
        {
            Flatten(FieldFilters.Apply(inspected.Fields, Filter()), inspected.Fields, inspected.Layers, "", 0, rows);
        }
        Rows = rows;
        Empty = _inspected is { } shown && rows.Count == 0 ? Why(shown) : null;
    }

    private string Why(InspectedRecord record) =>
        Search.Length > 0 ? Formats.Format(Formats.InspectorNoMatch, Search)
        : !ChangedOnly ? Strings.InspectorNoFields
        : record.Layers.Count == 1 ? Formats.Format(Formats.InspectorOnlyOneLayer, record.Layers[0])
        : Formats.Format(Formats.InspectorNothingChanged, record.Layers[0]);

    // a sub-object's or list's fields shown until hidden, a single value's layers hidden until shown
    // the filter picks the rows; each row's value and layers come from the whole field
    private void Flatten(
        IReadOnlyList<InspectedField> shown, IReadOnlyList<InspectedField> whole, IReadOnlyList<string> layers, string parent, int depth, List<InspectorRowViewModel> rows)
    {
        foreach (var picked in shown)
        {
            var field = whole.First(f => f.Name == picked.Name);
            var path = parent + "/" + field.Name;
            var container = field.Children.Count > 0;
            var expanded = container != _toggled.Contains(path);
            rows.Add(InspectorRowViewModel.Of(field, depth, layers, expanded, () => Toggle(path)));
            if (expanded && container)
            {
                Flatten(picked.Children, field.Children, layers, path, depth + 1, rows);
            }
            else if (expanded)
            {
                rows.AddRange(Enumerable.Range(0, layers.Count).Select(i => InspectorRowViewModel.Layer(field, i, depth + 1, layers)));
            }
        }
    }

    private void Toggle(string path)
    {
        if (!_toggled.Remove(path))
        {
            _toggled.Add(path);
        }
        Rebuild();
    }
}
