// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Disposables;
using System.Reactive.Linq;
using PatchStudio.Core.Assets.Swf;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Records;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Previews;

/// <summary>How installed mods will show the focused record in game.</summary>
internal sealed class PreviewsViewModel : ReactiveObject, IDisposable
{
    private readonly CompositeDisposable _subscriptions = [];
    private readonly ShownRequests<(RecordKind Kind, RecordSummary Record)> _requests = new();

    /// <param name="read">The previews of a record.</param>
    /// <param name="movie">A SWF from the data folder, for icons; null when it lacks it.</param>
    public PreviewsViewModel(Func<RecordKind, RecordSummary, Task<IReadOnlyList<ShownPreview>>> read, Func<string, Task<SwfMovie?>> movie)
    {
        var loads = _requests.Requests.Select(r => Observable.FromAsync(() => read(r.Kind, r.Record))
            .Select(p => (Previews: p, Error: (string?)null))
            .Catch((Exception e) => Observable.Return<(IReadOnlyList<ShownPreview> Previews, string? Error)>(([], e.Message))));
        _subscriptions.Add(Observable.Switch(loads).ObserveOn(RxSchedulers.MainThreadScheduler).Subscribe(r =>
            (Previews, Message) = ([.. r.Previews.Select(p => new PreviewViewModel(p, movie))], r.Error ?? (r.Previews.Count == 0 ? Strings.PreviewsNone : null))));
    }

    public IReadOnlyList<PreviewViewModel> Previews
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
        get => _requests.IsShown;
        set => _requests.IsShown = value;
    }

    public void Show(RecordKind kind, RecordSummary record) => _requests.Request((kind, record));

    public void Dispose()
    {
        _subscriptions.Dispose();
        _requests.Dispose();
    }
}
