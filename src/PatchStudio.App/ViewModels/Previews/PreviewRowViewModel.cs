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
    /// <param name="movie">A SWF from the data folder; null when it lacks it.</param>
    public PreviewRowViewModel(PreviewRow row, Func<string, Task<SwfMovie?>> movie)
    {
        Row = row;
        if (row.Icon is not { } icon)
        {
            return;
        }
        _ = Observable.FromAsync(() => movie(icon.Path))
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
        var paths = movie.Frame(icon.Label, icon.Color is { } rgb ? SwfColorTransform.Rgb(rgb) : null);
        return paths is null ? (null, Formats.Format(Formats.IconNoFrame, icon.Path, icon.Label)) : (paths, null);
    }

    /// <summary>The icon's paths, once drawn.</summary>
    public IReadOnlyList<SwfPath>? Icon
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
