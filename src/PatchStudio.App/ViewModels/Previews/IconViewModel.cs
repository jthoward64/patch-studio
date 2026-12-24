// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Linq;
using PatchStudio.Contract;
using PatchStudio.Core.Assets.Swf;
using PatchStudio.Resources;
using PatchStudio.Svg;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Previews;

/// <summary>An icon, drawn once its file is read.</summary>
internal sealed class IconViewModel : ReactiveObject
{
    /// <param name="icon">The icon shown.</param>
    /// <param name="files">Reads its files.</param>
    public IconViewModel(PreviewIcon icon, IconFiles files)
    {
        if (icon.Path.EndsWith(".svg", StringComparison.OrdinalIgnoreCase))
        {
            _ = Observable.FromAsync(() => files.Svg(icon.Path))
                .Select(svg => (Svg: svg, Error: svg is null ? Strings.ModelTextureMissing : null))
                .Catch((Exception e) => Observable.Return<(SvgPicture? Svg, string? Error)>((null, ProblemText.Of(e))))
                .ObserveOn(RxSchedulers.MainThreadScheduler)
                .Subscribe(r => (Svg, Error) = r);
            return;
        }
        _ = Observable.FromAsync(() => IconDrawing.DrawAsync(icon, files))
            .Catch((Exception e) => Observable.Return<(IReadOnlyList<SwfPath>? Paths, string? Error)>((null, ProblemText.Of(e))))
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(r => (Paths, Error) = r);
    }

    /// <summary>A SWF icon's paths, once drawn.</summary>
    public IReadOnlyList<SwfPath>? Paths
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>An SVG icon, once drawn.</summary>
    public SvgPicture? Svg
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
