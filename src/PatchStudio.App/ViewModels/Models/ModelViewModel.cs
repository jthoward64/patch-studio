// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using PatchStudio.Core.Assets;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Workspaces;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Models;

/// <summary>The meshes the focused record is drawn from, each shape's textures, and thumbnails of them.</summary>
internal sealed class ModelViewModel : ReactiveObject, ISubjectPanel
{
    private const int ThumbnailSize = 192;

    private readonly CompositeDisposable _subscriptions = [];
    private readonly ShownRequests<ISubject?> _requests = new();

    /// <param name="texture">A texture at thumbnail size; null when the data folder lacks it.</param>
    /// <param name="open">Shows a texture at full size.</param>
    public ModelViewModel(Func<string, int, Task<DdsImage?>> texture, Action<string> open)
    {
        OpenTexture = ReactiveCommand.Create(open);
        _subscriptions.Add(_requests.Requests.Do(_ => Working = true).Latest(async (r, _) => r is null ? null : await r.ModelsAsync().ConfigureAwait(false)).ObserveOn(RxSchedulers.MainThreadScheduler).Subscribe(a =>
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

    public void Show(ISubject? subject) => _requests.Request(subject);

    /// <summary>Shows the subject as the modlist read again has it, also out of view; nothing when null.</summary>
    public void Move(ISubject? shown) => _requests.Again(shown);

    public void Dispose()
    {
        _subscriptions.Dispose();
        _requests.Dispose();
    }
}
