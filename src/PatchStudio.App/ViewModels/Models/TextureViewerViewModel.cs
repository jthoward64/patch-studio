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

/// <summary>One of the focused record's textures at full size.</summary>
internal sealed class TextureViewerViewModel : ReactiveObject, IDisposable
{
    private readonly CompositeDisposable _subscriptions = [];
    private readonly ShownRequests<(RecordKind Kind, RecordSummary Record)> _requests = new();
    private readonly Subject<string?> _loads = new();
    private string? _listError;

    /// <param name="models">The meshes of a record and their shapes.</param>
    /// <param name="texture">A texture at full size; null when the data folder lacks it.</param>
    public TextureViewerViewModel(Func<RecordKind, RecordSummary, Task<IReadOnlyList<ModelInfo>>> models, Func<string, Task<DdsImage?>> texture)
    {
        var lists = _requests.Requests.Select(r => Observable.FromAsync(() => models(r.Kind, r.Record))
            .Select(m => (Paths: TexturesOf(m), Error: (string?)null))
            .Catch((Exception e) => Observable.Return<(IReadOnlyList<string> Paths, string? Error)>(([], e.Message))));
        _subscriptions.Add(Observable.Switch(lists).ObserveOn(RxSchedulers.MainThreadScheduler).Subscribe(l =>
        {
            _listError = l.Error;
            Paths = l.Paths;
            Selected = l.Paths.Count > 0 ? l.Paths[0] : null;
            if (l.Paths.Count == 0)
            {
                _loads.OnNext(null);
            }
        }));
        _subscriptions.Add(this.WhenAnyValue(t => t.Selected).Skip(1).Subscribe(_loads.OnNext));
        var images = _loads.Select(path => path is null
            ? Observable.Return<(DdsImage? Image, string? Error)>((null, _listError ?? Strings.TextureNone))
            : Observable.FromAsync(() => texture(path))
                .Select(i => (Image: i, Error: i is null ? Strings.ModelTextureMissing : null))
                .Catch((Exception e) => Observable.Return<(DdsImage? Image, string? Error)>((null, e.Message))));
        _subscriptions.Add(Observable.Switch(images).ObserveOn(RxSchedulers.MainThreadScheduler).Subscribe(i => (Image, Message) = i));
    }

    /// <summary>The textures of the focused record's meshes, each once.</summary>
    public IReadOnlyList<string> Paths
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    /// <summary>The texture shown.</summary>
    public string? Selected
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public DdsImage? Image
    {
        get;
        private set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(Size));
        }
    }

    /// <summary>The shown texture's dimensions.</summary>
    public string? Size => Image is { } image ? Formats.Format(Formats.TextureSize, image.Width, image.Height) : null;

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
        _loads.Dispose();
    }

    private static IReadOnlyList<string> TexturesOf(IReadOnlyList<ModelInfo> models) =>
        [.. models.SelectMany(m => m.Shapes).SelectMany(s => s.Textures).Where(t => t.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase)];
}
