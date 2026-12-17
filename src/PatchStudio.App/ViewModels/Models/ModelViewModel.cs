// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using PatchStudio.Core.Assets;
using PatchStudio.Core.Records;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Models;

/// <summary>The meshes the focused record is drawn from, each shape's textures, and thumbnails of them.</summary>
internal sealed class ModelViewModel : ReactiveObject, IRecordPanel
{
    private const int ThumbnailSize = 192;

    private readonly CompositeDisposable _subscriptions = [];
    private readonly ShownRequests<(RecordKind Kind, RecordSummary Record)?> _requests = new();

    /// <param name="read">The meshes of a record and their shapes.</param>
    /// <param name="texture">A texture at thumbnail size; null when the data folder lacks it.</param>
    /// <param name="open">Shows a texture at full size.</param>
    public ModelViewModel(Func<RecordKind, RecordSummary, Task<IReadOnlyList<ModelInfo>>> read, Func<string, int, Task<DdsImage?>> texture, Action<string> open)
    {
        OpenTexture = ReactiveCommand.Create(open);
        _subscriptions.Add(_requests.Requests.Do(_ => Working = true).Latest(async (r, _) => r is var (kind, record) ? await read(kind, record).ConfigureAwait(false) : null).ObserveOn(RxSchedulers.MainThreadScheduler).Subscribe(a =>
        {
            Working = false;
            var models = a.Result ?? [];
            Meshes = [.. models.Select(m => new MeshViewModel(m, path => texture(path, ThumbnailSize)))];
            Message = ProblemText.Optional(a.Error) ?? (models.Count > 0 ? null : a.Request is null ? Strings.InspectorEmpty : Strings.ModelNone);
        }));
    }

    /// <summary>Shows a thumbnail's texture at full size.</summary>
    public ReactiveCommand<string, Unit> OpenTexture { get; }

    public IReadOnlyList<MeshViewModel> Meshes
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    /// <summary>Whether the focused record is being read.</summary>
    public bool Working
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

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

    /// <summary>Whether it keeps showing its record while others are focused.</summary>
    public bool IsPinned
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public void Show(RecordKind kind, RecordSummary record) => _requests.Request((kind, record));

    /// <summary>Shows the record as the modlist read again has it, also out of view; nothing when null.</summary>
    public void Move((RecordKind Kind, RecordSummary Record)? shown) => _requests.Again(shown);

    public void Dispose()
    {
        _subscriptions.Dispose();
        _requests.Dispose();
    }
}
