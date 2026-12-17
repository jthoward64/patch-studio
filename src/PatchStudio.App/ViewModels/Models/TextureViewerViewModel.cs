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
internal sealed class TextureViewerViewModel : ReactiveObject, IRecordPanel
{
    private readonly CompositeDisposable _subscriptions = [];
    private readonly ShownRequests<(RecordKind Kind, RecordSummary Record)?> _requests = new();
    private readonly Subject<string?> _loads = new();
    private string? _listError;
    private string? _wanted;
    // set while the panel picks a texture itself, which leaves the user's kind alone
    private bool _picking;

    /// <param name="models">The meshes of a record and their shapes.</param>
    /// <param name="texture">A texture at full size; null when the data folder lacks it.</param>
    public TextureViewerViewModel(Func<RecordKind, RecordSummary, Task<IReadOnlyList<ModelInfo>>> models, Func<string, Task<DdsImage?>> texture)
    {
        _subscriptions.Add(_requests.Requests.Latest(async (r, _) => r is var (kind, record) ? await models(kind, record).ConfigureAwait(false) : null).ObserveOn(RxSchedulers.MainThreadScheduler).Subscribe(a =>
        {
            _listError = ProblemText.Optional(a.Error) ?? (a.Request is null ? Strings.InspectorEmpty : null);
            Paths = a.Result is { } found ? TexturesOf(found) : [];
            _picking = true;
            Selected = Find(_wanted) ?? (Kind is { } kind ? Paths.FirstOrDefault(p => TextureKinds.Of(p) == kind) : null) ?? (Paths.Count > 0 ? Paths[0] : null);
            _picking = false;
            if (Paths.Count == 0)
            {
                _loads.OnNext(null);
            }
        }));
        _subscriptions.Add(this.WhenAnyValue(t => t.Selected).Skip(1).Subscribe(_loads.OnNext));
        _subscriptions.Add(_loads.Latest((path, _) => path is null ? Task.FromResult<DdsImage?>(null) : texture(path)).ObserveOn(RxSchedulers.MainThreadScheduler).Subscribe(a =>
            (Image, Message) = (a.Result, ProblemText.Optional(a.Error) ?? (a.Result is not null ? null : a.Request is null ? _listError ?? Strings.TextureNone : Strings.ModelTextureMissing))));
    }

    /// <summary>The textures of the focused record's meshes, each once.</summary>
    public IReadOnlyList<string> Paths
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    /// <summary>The texture shown; one the user picks sets the <see cref="Kind"/>.</summary>
    public string? Selected
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            if (!_picking && value is not null)
            {
                Kind = TextureKinds.Of(value);
            }
        }
    }

    /// <summary>The kind of texture the user last picked, as <see cref="TextureKinds"/> reads it, shown first for each record; null until one is picked.</summary>
    public string? Kind { get; set; }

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

    /// <summary>Whether it keeps showing its record while others are focused.</summary>
    public bool IsPinned
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public void Show(RecordKind kind, RecordSummary record)
    {
        _wanted = null;
        _requests.Request((kind, record));
    }

    /// <summary>Shows the record as the modlist read again has it, also out of view; nothing when null.</summary>
    public void Move((RecordKind Kind, RecordSummary Record)? shown)
    {
        _wanted = Selected;
        _requests.Again(shown);
    }

    /// <summary>Shows one of the focused record's textures, now or once its textures are read.</summary>
    public void Open(string path)
    {
        _wanted = path;
        Kind = TextureKinds.Of(path);
        if (Find(path) is { } found)
        {
            Selected = found;
        }
    }

    public void Dispose()
    {
        _subscriptions.Dispose();
        _requests.Dispose();
        _loads.Dispose();
    }

    private string? Find(string? path) => path is null ? null : Paths.FirstOrDefault(p => string.Equals(p, path, StringComparison.OrdinalIgnoreCase));

    private static IReadOnlyList<string> TexturesOf(IReadOnlyList<ModelInfo> models) =>
        [.. models.SelectMany(m => m.Shapes).SelectMany(s => s.Textures).Where(t => t.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase)];
}
