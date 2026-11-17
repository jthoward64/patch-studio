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

    public void Show(RecordKind kind, RecordSummary record) => _requests.OnNext((kind, record));

    public void Dispose()
    {
        _subscriptions.Dispose();
        _requests.Dispose();
    }
}
