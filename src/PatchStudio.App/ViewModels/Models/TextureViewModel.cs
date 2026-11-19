// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Linq;
using PatchStudio.Core.Assets;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Models;

/// <summary>A texture path and, once decoded, its thumbnail.</summary>
internal sealed class TextureViewModel : ReactiveObject
{
    public TextureViewModel(string path, Func<string, Task<DdsImage?>> texture)
    {
        Path = path;
        _ = Observable.FromAsync(() => texture(path))
            .Select(i => (Image: i, Error: i is null ? Strings.ModelTextureMissing : null))
            .Catch((Exception e) => Observable.Return<(DdsImage? Image, string? Error)>((null, ProblemText.Of(e))))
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
