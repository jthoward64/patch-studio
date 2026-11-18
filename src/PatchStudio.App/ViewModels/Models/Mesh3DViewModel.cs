// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Disposables;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Assets;
using PatchStudio.Core.Records;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Models;

/// <summary>The focused record's chosen mesh, with its textures, and the body it is worn over, to draw in 3D.</summary>
internal sealed class Mesh3DViewModel : ReactiveObject, IDisposable
{
    private readonly CompositeDisposable _subscriptions = [];
    private readonly ShownRequests<(RecordKind Kind, RecordSummary Record)> _requests = new();
    private readonly Subject<ModelFile?> _draws = new();
    private string? _listError;
    private IReadOnlyList<ModelFile> _body = [];
    private (RecordKind Kind, RecordSummary Record)? _shown;

    /// <param name="files">The meshes a record is drawn from.</param>
    /// <param name="draw">A mesh's shapes with their textures.</param>
    /// <param name="body">The body a record is worn over.</param>
    /// <param name="rays">The coverage rays patchers cast for a record on a wearer of that sex; null where there is no coverage.</param>
    /// <param name="previewSex">Whose mesh to draw first when a record has one for each.</param>
    public Mesh3DViewModel(
        Func<RecordKind, RecordSummary, Task<IReadOnlyList<ModelFile>>> files,
        Func<ModelFile, Task<IReadOnlyList<RenderPart>>> draw,
        Func<RecordKind, RecordSummary, Task<IReadOnlyList<ModelFile>>> body,
        Func<RecordKind, RecordSummary, MaleFemaleGender, Task<IReadOnlyList<RenderPart>>>? rays,
        Func<MaleFemaleGender> previewSex)
    {
        HasRays = rays is not null;
        var lists = _requests.Requests.Do(r => _shown = r).Select(r => Observable.FromAsync(async () => (Files: await files(r.Kind, r.Record).ConfigureAwait(false), Body: await body(r.Kind, r.Record).ConfigureAwait(false)))
            .Select(f => (f.Files, f.Body, Error: (string?)null))
            .Catch((Exception e) => Observable.Return<(IReadOnlyList<ModelFile> Files, IReadOnlyList<ModelFile> Body, string? Error)>(([], [], e.Message))));
        _subscriptions.Add(Observable.Switch(lists).ObserveOn(RxSchedulers.MainThreadScheduler).Subscribe(f =>
        {
            _listError = f.Error;
            _body = f.Body;
            Files = f.Files;
            Selected = f.Files.FirstOrDefault(m => m.Sex == previewSex()) ?? (f.Files.Count > 0 ? f.Files[0] : null);
            if (f.Files.Count == 0)
            {
                _draws.OnNext(null);
            }
        }));
        _subscriptions.Add(this.WhenAnyValue(m => m.Selected).Skip(1).Subscribe(_draws.OnNext));
        _subscriptions.Add(this.WhenAnyValue(m => m.ShowBody, m => m.ShowRays).Skip(1).Subscribe(_ => _draws.OnNext(Selected)));
        // no mesh is a drawing too, so it replaces a draw still running for the record before
        var drawings = _draws.Select(f => f is null
            ? Observable.Return<(IReadOnlyList<RenderPart> Parts, string? Error)>(([], _listError))
            : Observable.FromAsync(async () =>
                {
                    var wearer = ShowBody && f.Sex is { } sex ? _body.Where(b => b.Sex == sex).ToList() : [];
                    var cast = ShowRays && rays is not null && f.Sex is { } raySex && _shown is { } shown ? rays(shown.Kind, shown.Record, raySex) : Task.FromResult<IReadOnlyList<RenderPart>>([]);
                    var parts = await Task.WhenAll([draw(f), cast, .. wearer.Select(draw)]).ConfigureAwait(false);
                    return (IReadOnlyList<RenderPart>)[.. parts.SelectMany(p => p)];
                })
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
        private set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(HasChoice));
            this.RaisePropertyChanged(nameof(Only));
        }
    } = [];

    /// <summary>Whether there is more than one mesh to choose from.</summary>
    public bool HasChoice => Files.Count > 1;

    /// <summary>The focused record's mesh when it has exactly one.</summary>
    public ModelFile? Only => Files.Count == 1 ? Files[0] : null;

    /// <summary>The mesh drawn.</summary>
    public ModelFile? Selected
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(IsWorn));
            this.RaisePropertyChanged(nameof(CanShowRays));
        }
    }

    /// <summary>Whether the mesh drawn is worn, an armor addon's model for one sex, so a body and coverage go with it.</summary>
    public bool IsWorn => Selected?.Sex is not null;

    /// <summary>Whether the body the chosen mesh is worn over is drawn with it.</summary>
    public bool ShowBody
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = true;

    /// <summary>Whether there are coverage rays to draw for the mesh drawn.</summary>
    public bool CanShowRays => HasRays && IsWorn;

    /// <summary>Whether the rays patchers cast to measure coverage are drawn with the mesh.</summary>
    public bool ShowRays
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

    private bool HasRays { get; }

    public void Show(RecordKind kind, RecordSummary record) => _requests.Request((kind, record));

    public void Dispose()
    {
        _subscriptions.Dispose();
        _requests.Dispose();
        _draws.Dispose();
    }
}
