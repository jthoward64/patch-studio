// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Disposables;
using System.Reactive.Linq;
using PatchStudio.Core.Records;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Models;

/// <summary>The focused record's first mesh, with its textures, to draw in 3D.</summary>
internal sealed class Mesh3DViewModel : ReactiveObject, IDisposable
{
    private readonly CompositeDisposable _subscriptions = [];
    private readonly ShownRequests<(RecordKind Kind, RecordSummary Record)> _requests = new();

    /// <param name="read">The first mesh of a record, its label, and its shapes with textures.</param>
    public Mesh3DViewModel(Func<RecordKind, RecordSummary, Task<(string? Label, IReadOnlyList<RenderPart> Parts)>> read)
    {
        var loads = _requests.Requests.Select(r => Observable.FromAsync(() => read(r.Kind, r.Record))
            .Select(m => (m.Label, m.Parts, Error: (string?)null))
            .Catch((Exception e) => Observable.Return<(string? Label, IReadOnlyList<RenderPart> Parts, string? Error)>((null, [], e.Message))));
        _subscriptions.Add(Observable.Switch(loads).ObserveOn(RxSchedulers.MainThreadScheduler).Subscribe(m =>
        {
            (Label, Parts) = (m.Label, m.Parts);
            Message = m.Error ?? (m.Parts.Count == 0 ? Strings.ModelNone : null);
        }));
    }

    /// <summary>Which mesh is drawn.</summary>
    public string? Label
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public IReadOnlyList<RenderPart> Parts
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    /// <summary>Why nothing is drawn.</summary>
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
