// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Linq;
using PatchStudio.Core;

namespace PatchStudio.ViewModels;

internal static class LatestRequests
{
    /// <summary>Runs each request's work, cancelling one still running when a newer comes; a failed one answers with its error and later ones still run.</summary>
    public static IObservable<Answer<TRequest, TResult>> Latest<TRequest, TResult>(this IObservable<TRequest> requests, Func<TRequest, CancellationToken, Task<TResult>> work) =>
        Observable.Switch(requests.Select(request => Observable.FromAsync(cancel => work(request, cancel))
            .Select(result => new Answer<TRequest, TResult>(request, result, null))
            .Catch((Exception e) => Observable.Return(new Answer<TRequest, TResult>(request, default, Failures.Of(e))))));
}
