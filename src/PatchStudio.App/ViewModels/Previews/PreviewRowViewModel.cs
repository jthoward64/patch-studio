// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Linq;
using PatchStudio.Contract;
using PatchStudio.Core.Assets.Swf;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Previews;

/// <summary>A preview row and, once drawn, its icon.</summary>
internal sealed class PreviewRowViewModel : ReactiveObject
{
    /// <param name="row">The row shown.</param>
    /// <param name="files">Reads the row's icon.</param>
    public PreviewRowViewModel(PreviewRow row, IconFiles files)
    {
        Row = row;
        if (row.Icon is not { } icon)
        {
            return;
        }
        if (icon.Path.EndsWith(".svg", StringComparison.OrdinalIgnoreCase))
        {
            _ = Observable.FromAsync(() => files.Svg(icon.Path))
                .Select(svg => (Svg: svg, Error: svg is null ? Strings.ModelTextureMissing : null))
                .Catch((Exception e) => Observable.Return<(string? Svg, string? Error)>((null, e.Message)))
                .ObserveOn(RxSchedulers.MainThreadScheduler)
                .Subscribe(r => (Svg, IconError) = r);
            return;
        }
        _ = Observable.FromAsync(() => files.Movie(icon.Path))
            .Select(m => Draw(m, icon))
            .Catch((Exception e) => Observable.Return<(IReadOnlyList<SwfPath>? Paths, string? Error)>((null, e.Message)))
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(r => (Icon, IconError) = r);
    }

    public PreviewRow Row { get; }

    private static (IReadOnlyList<SwfPath>? Paths, string? Error) Draw(SwfMovie? movie, PreviewIcon icon)
    {
        if (movie is null)
        {
            return (null, Strings.ModelTextureMissing);
        }
        var paths = movie.Frame(icon.Label ?? "", icon.Color is { } rgb ? SwfColorTransform.Rgb(rgb) : null);
        return paths is null ? (null, Formats.Format(Formats.IconNoFrame, icon.Path, icon.Label)) : (paths, null);
    }

    /// <summary>A SWF icon's paths, once drawn.</summary>
    public IReadOnlyList<SwfPath>? Icon
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>An SVG icon's text, once read.</summary>
    public string? Svg
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public string? IconError
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }
}
