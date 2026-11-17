// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Subjects;

namespace PatchStudio.ViewModels;

/// <summary>A panel's requests, passed on only while it is in view; the latest held back is passed on once it is.</summary>
internal sealed class ShownRequests<T> : IDisposable
    where T : struct
{
    private readonly Subject<T> _requests = new();
    private T? _held;

    public IObservable<T> Requests => _requests;

    public bool IsShown
    {
        get;
        set
        {
            field = value;
            if (value && _held is { } held)
            {
                _held = null;
                _requests.OnNext(held);
            }
        }
    }

    public void Request(T request)
    {
        if (IsShown)
        {
            _requests.OnNext(request);
        }
        else
        {
            _held = request;
        }
    }

    public void Dispose() => _requests.Dispose();
}
