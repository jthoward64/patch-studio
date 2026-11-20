// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Subjects;

namespace PatchStudio.ViewModels;

/// <summary>A panel's requests, passed on only while it is in view; the latest held back is passed on once it is.</summary>
internal sealed class ShownRequests<T> : IDisposable
{
    private readonly Subject<T> _requests = new();
    private (bool Holding, T Request) _held;

    public IObservable<T> Requests => _requests;

    public bool IsShown
    {
        get;
        set
        {
            field = value;
            if (value && _held.Holding)
            {
                var held = _held.Request;
                _held = default;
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
            _held = (true, request);
        }
    }

    public void Dispose() => _requests.Dispose();
}
