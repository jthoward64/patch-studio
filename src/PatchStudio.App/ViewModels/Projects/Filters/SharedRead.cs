// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Projects.Filters;

/// <summary>A read made again only once what it turns on changes; one read serves every ask about the same scope, and a failed one is tried again.</summary>
/// <param name="read">Reads it.</param>
/// <param name="turnsOn">The part of a scope the answer turns on.</param>
internal sealed class SharedRead<T>(Func<FilterScope, Task<T>> read, Func<FilterScope, object> turnsOn)
{
    private readonly Lock _lock = new();
    private (object TurnsOn, Task<T> Read)? _last;

    public bool Ready(FilterScope scope)
    {
        lock (_lock)
        {
            return _last is { } last && Equals(last.TurnsOn, turnsOn(scope)) && last.Read.IsCompletedSuccessfully;
        }
    }

    public Task<T> Read(FilterScope scope)
    {
        var key = turnsOn(scope);
        lock (_lock)
        {
            if (_last is not { } last || !Equals(last.TurnsOn, key) || last.Read.IsFaulted || last.Read.IsCanceled)
            {
                _last = last = (key, read(scope));
            }
            return last.Read;
        }
    }
}
