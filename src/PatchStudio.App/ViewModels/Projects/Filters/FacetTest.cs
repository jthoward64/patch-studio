// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Projects.Filters;

/// <summary>The rows whose records have one value of a facet.</summary>
internal sealed class FacetTest(IFacet facet, object key) : IRowTest
{
    public bool Ready(FilterScope scope) => facet.Ready(scope);

    public async Task<Func<RecordRowViewModel, bool?>> Prepare(FilterScope scope, CancellationToken cancel)
    {
        var read = await facet.Read(scope).WaitAsync(cancel).ConfigureAwait(false);
        return row => read.Has(row.Record.FormKey, key);
    }
}
