// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Disposables;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using PatchStudio.Core.Assets;
using PatchStudio.Core.Records;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Models;

/// <summary>The focused record's first mesh, with its textures, to draw in 3D.</summary>
internal sealed class Mesh3DViewModel : ReactiveObject, IDisposable
{
    private readonly CompositeDisposable _subscriptions = [];
    private readonly ShownRequests<(RecordKind Kind, RecordSummary Record)> _requests = new();
    private readonly Subject<ModelFile?> _draws = new();
    private string? _listError;

    /// <param name="files">The meshes a record is drawn from.</param>
    /// <param name="draw">A mesh's shapes with their textures.</param>
    public Mesh3DViewModel(Func<RecordKind, RecordSummary, Task<IReadOnlyList<ModelFile>>> files, Func<ModelFile, Task<IReadOnlyList<RenderPart>>> draw)
    {
        var lists = _requests.Requests.Select(r => Observable.FromAsync(() => files(r.Kind, r.Record))
            .Select(f => (Files: f, Error: (string?)null))
            .Catch((Exception e) => Observable.Return<(IReadOnlyList<ModelFile> Files, string? Error)>(([], e.Message))));
        _subscriptions.Add(Observable.Switch(lists).ObserveOn(RxSchedulers.MainThreadScheduler).Subscribe(f =>
        {
            _listError = f.Error;
            Files = f.Files;
            Selected = f.Files.Count > 0 ? f.Files[0] : null;
            if (f.Files.Count == 0)
            {
                _draws.OnNext(null);
            }
        }));
        _subscriptions.Add(this.WhenAnyValue(m => m.Selected).Skip(1).Subscribe(_draws.OnNext));
        // no mesh is a drawing too, so it replaces a draw still running for the record before
        var drawings = _draws.Select(f => f is null
            ? Observable.Return<(IReadOnlyList<RenderPart> Parts, string? Error)>(([], _listError))
            : Observable.FromAsync(() => draw(f))
                .Select(parts => (Parts: parts, Error: (string?)null))
                .Catch((Exception e) => Observable.Return<(IReadOnlyList<RenderPart> Parts, string? Error)>(([], e.Message))));
        _subscriptions.Add(Observable.Switch(drawings).ObserveOn(RxSchedulers.MainThreadScheduler).Subscribe(d =>
        {
            Parts = d.Parts;
            Message = d.Error ?? (d.Parts.Count == 0 ? Strings.ModelNone : null);
        }));
    }

    /// <summary>The meshes the focused record is drawn from.</summary>
    public IReadOnlyList<ModelFile> Files
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    /// <summary>The mesh drawn.</summary>
    public ModelFile? Selected
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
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
        _draws.Dispose();
    }
}
