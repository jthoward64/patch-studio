// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Disposables;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Records;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Previews;

/// <summary>How installed mods will show the focused record in game.</summary>
internal sealed class PreviewsViewModel : ReactiveObject, IDisposable
{
    private readonly CompositeDisposable _subscriptions = [];
    private readonly Subject<(RecordKind Kind, RecordSummary Record)> _requests = new();
    private (RecordKind Kind, RecordSummary Record)? _latest;

    /// <param name="read">The previews of a record.</param>
    public PreviewsViewModel(Func<RecordKind, RecordSummary, Task<IReadOnlyList<ShownPreview>>> read)
    {
        var loads = _requests.Select(r => Observable.FromAsync(() => read(r.Kind, r.Record))
            .Select(p => (Previews: p, Error: (string?)null))
            .Catch((Exception e) => Observable.Return<(IReadOnlyList<ShownPreview> Previews, string? Error)>(([], e.Message))));
        _subscriptions.Add(Observable.Switch(loads).ObserveOn(RxSchedulers.MainThreadScheduler).Subscribe(r =>
            (Previews, Message) = (r.Previews, r.Error ?? (r.Previews.Count == 0 ? Strings.PreviewsNone : null))));
    }

    public IReadOnlyList<ShownPreview> Previews
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    /// <summary>Why nothing is shown.</summary>
    public string? Message
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = Strings.InspectorEmpty;

    /// <summary>Whether the panel is in view; records focused while it is not are read once it is.</summary>
    public bool IsShown
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            if (value && _latest is { } pending)
            {
                _latest = null;
                _requests.OnNext(pending);
            }
        }
    }

    public void Show(RecordKind kind, RecordSummary record)
    {
        if (IsShown)
        {
            _requests.OnNext((kind, record));
        }
        else
        {
            _latest = (kind, record);
        }
    }

    public void Dispose()
    {
        _subscriptions.Dispose();
        _requests.Dispose();
    }
}
