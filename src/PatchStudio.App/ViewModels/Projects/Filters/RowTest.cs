// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Projects.Filters;

/// <summary>A value read off the row itself, such as its plugin or slots.</summary>
internal sealed class RowTest(Func<RecordRowViewModel, bool> test) : IRowTest
{
    public bool Ready(FilterScope scope) => true;

    public Task<Func<RecordRowViewModel, bool>> Prepare(FilterScope scope, CancellationToken cancel) => Task.FromResult(test);
}
