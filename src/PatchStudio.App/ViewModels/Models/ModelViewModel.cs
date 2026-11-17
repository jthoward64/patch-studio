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

/// <summary>The meshes the focused record is drawn from, each shape's textures, and thumbnails of them.</summary>
internal sealed class ModelViewModel : ReactiveObject, IDisposable
{
    private const int ThumbnailSize = 192;

    private readonly CompositeDisposable _subscriptions = [];
    private readonly Subject<(RecordKind Kind, RecordSummary Record)> _requests = new();
    private (RecordKind Kind, RecordSummary Record)? _latest;

    /// <param name="read">The meshes of a record and their shapes.</param>
    /// <param name="texture">A texture at thumbnail size; null when the data folder lacks it.</param>
    public ModelViewModel(Func<RecordKind, RecordSummary, Task<IReadOnlyList<ModelInfo>>> read, Func<string, int, Task<DdsImage?>> texture)
    {
        var loads = _requests.Select(r => Observable.FromAsync(() => read(r.Kind, r.Record))
            .Select(models => (Models: models, Error: (string?)null))
            .Catch((Exception e) => Observable.Return<(IReadOnlyList<ModelInfo> Models, string? Error)>(([], e.Message))));
        _subscriptions.Add(Observable.Switch(loads).ObserveOn(RxSchedulers.MainThreadScheduler).Subscribe(r =>
        {
            Meshes = [.. r.Models.Select(m => new MeshViewModel(m, path => texture(path, ThumbnailSize)))];
            Message = r.Error ?? (r.Models.Count == 0 ? Strings.ModelNone : null);
        }));
    }

    public IReadOnlyList<MeshViewModel> Meshes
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

/// <summary>One mesh: where it is, and its shapes.</summary>
internal sealed class MeshViewModel(ModelInfo model, Func<string, Task<DdsImage?>> texture)
{
    public string Label => model.File.Label;

    public string Path => model.File.Path;

    public string? Error => model.Error;

    public IReadOnlyList<ShapeViewModel> Shapes { get; } = [.. model.Shapes.Select(s => new ShapeViewModel(s, texture))];
}

/// <summary>One shape: its name, material, and its first two textures, the diffuse and normal maps.</summary>
internal sealed class ShapeViewModel(NifShape shape, Func<string, Task<DdsImage?>> texture)
{
    public string Name => shape.Name;

    public string? Material => shape.Material;

    public IReadOnlyList<TextureViewModel> Textures { get; } = [.. shape.Textures.Take(2).Where(t => t.Length > 0).Select(t => new TextureViewModel(t, texture))];
}

/// <summary>A texture path and, once decoded, its thumbnail.</summary>
internal sealed class TextureViewModel : ReactiveObject
{
    public TextureViewModel(string path, Func<string, Task<DdsImage?>> texture)
    {
        Path = path;
        _ = Observable.FromAsync(() => texture(path))
            .Select(i => (Image: i, Error: i is null ? Strings.ModelTextureMissing : null))
            .Catch((Exception e) => Observable.Return<(DdsImage? Image, string? Error)>((null, e.Message)))
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(r => (Image, Error) = r);
    }

    public string Path { get; }

    public DdsImage? Image
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public string? Error
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }
}
