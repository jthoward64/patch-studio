// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Projects;

/// <summary>The rows a list shows whether or not they match its filters. Changed on the UI thread, read by the filter on any.</summary>
internal sealed class KeptRows
{
    private volatile HashSet<RecordRowViewModel> _rows = [];

    public bool Any => _rows.Count > 0;

    public bool Has(RecordRowViewModel row) => _rows.Contains(row);

    /// <summary>Keeps these rows and no others.</summary>
    public void Keep(IEnumerable<RecordRowViewModel> rows) => _rows = [.. rows];

    /// <summary>Lets go of the rows that do not pass.</summary>
    /// <returns>Whether any of them was listed only for being kept.</returns>
    public bool Narrow(Func<RecordRowViewModel, bool> passes)
    {
        var gone = _rows.Where(r => !passes(r)).ToHashSet();
        if (gone.Count > 0)
        {
            Keep(_rows.Except(gone));
        }
        return gone.Any(r => r.Unmatched);
    }
}
