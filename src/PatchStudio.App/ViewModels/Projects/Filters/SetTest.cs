// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.ViewModels.Projects.Filters;

/// <summary>A value the session finds the records with, such as a keyword; found again only once what it turns on changes.</summary>
/// <param name="find">Finds the records with it.</param>
/// <param name="turnsOn">The part of a scope the answer turns on.</param>
internal sealed class SetTest(Func<FilterScope, CancellationToken, Task<IReadOnlySet<FormKey>>> find, Func<FilterScope, object> turnsOn) : IRowTest
{
    // replaced whole, so read from any thread
    private (object TurnsOn, Func<RecordRowViewModel, bool?> Test)? _found;

    public bool Ready(FilterScope scope) => _found is { } found && Equals(found.TurnsOn, turnsOn(scope));

    public async Task<Func<RecordRowViewModel, bool?>> Prepare(FilterScope scope, CancellationToken cancel)
    {
        var key = turnsOn(scope);
        if (_found is { } found && Equals(found.TurnsOn, key))
        {
            return found.Test;
        }
        var records = await find(scope, cancel).ConfigureAwait(false);
        bool? Test(RecordRowViewModel row) => records.Contains(row.Record.FormKey);
        _found = (key, Test);
        return Test;
    }
}
