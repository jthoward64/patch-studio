// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Disposables;
using System.Reactive.Linq;
using PatchStudio.Core.Inspection;
using PatchStudio.Core.Inspection.Filters;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Workspaces;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Inspection;

/// <summary>One record read to list its fields, and what filters them.</summary>
internal abstract class RecordFieldsViewModel : ReactiveObject, IDisposable
{
    private readonly CompositeDisposable _subscriptions = [];
    private readonly ShownRequests<ISubject?> _requests = new();
    private InspectedRecord? _inspected;

    /// <param name="read">Reads the record; null when the subject is none.</param>
    protected RecordFieldsViewModel(Func<ISubject, Task<InspectedRecord?>> read)
    {
        _subscriptions.Add(_requests.Requests
            .Do(r => (Status, Error) = (r is null ? null : Formats.Format(Formats.Reading, r.Name), null))
            .Latest(async (r, _) => r is null ? null : await read(r).ConfigureAwait(false))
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

    public void Show(ISubject? subject)
    {
        Title = subject?.Title;
        _requests.Request(subject);
    }

    /// <summary>Shows the subject as the modlist read again has it, also out of view; nothing when null.</summary>
    public void Move(ISubject? shown)
    {
        Title = shown?.Title;
        _requests.Again(shown);
    }

    /// <summary>Told of the record before its rows are listed; null for none.</summary>
    protected virtual void Showing(InspectedRecord? record)
    {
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
        Showing(record);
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

    /// <summary>Lists the record's fields.</summary>
    /// <param name="record">The record; null for none.</param>
    /// <param name="shown">Its fields the filter keeps.</param>
    /// <returns>Whether any row is listed.</returns>
    protected abstract bool List(InspectedRecord? record, IReadOnlyList<InspectedField> shown);

    protected void Rebuild()
    {
        var any = List(_inspected, _inspected is null ? [] : FieldFilters.Apply(_inspected.Fields, Filter()));
        Empty = _inspected is { } shown ? (any ? null : Why(shown)) : Title is not null && Status is null && Error is null ? Strings.InspectorNoRecord : null;
    }

    private string Why(InspectedRecord record) =>
        Search.Length > 0 ? Formats.Format(Formats.InspectorNoMatch, Search)
        : !ChangedOnly ? Strings.InspectorNoFields
        : record.Layers.Count == 1 ? Formats.Format(Formats.InspectorOnlyOneLayer, record.Layers[0])
        : Formats.Format(Formats.InspectorNothingChanged, record.Layers[0]);
}
