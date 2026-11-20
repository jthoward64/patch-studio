// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Subjects;

namespace PatchStudio.ViewModels;

/// <summary>A panel's requests, passed on only while it is in view; the latest held back is passed on once it is.</summary>
/// <remarks>Requests and the panel's view may change on different threads; requests are passed on one at a time, in order.</remarks>
internal sealed class ShownRequests<T> : IDisposable
{
    private readonly Subject<T> _requests = new();
    // guards the flag and the held request, and passes requests on one at a time
    private readonly Lock _gate = new();
    private bool _shown;
    private (bool Holding, T Request) _held;

    public IObservable<T> Requests => _requests;

    public bool IsShown
    {
        get
        {
            lock (_gate)
            {
                return _shown;
            }
        }
        set
        {
            lock (_gate)
            {
                _shown = value;
                if (value && _held.Holding)
                {
                    var held = _held.Request;
                    _held = default;
                    _requests.OnNext(held);
                }
            }
        }
    }

    public void Request(T request)
    {
        lock (_gate)
        {
            if (_shown)
            {
                _requests.OnNext(request);
            }
            else
            {
                _held = (true, request);
            }
        }
    }

    public void Dispose() => _requests.Dispose();
}
