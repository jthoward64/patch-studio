// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Records;

namespace PatchStudio.ViewModels.Projects.Filters;

/// <summary>A value slow to find, looked for only among the rows every other chip passes; what was found is kept until the project changes, even when stopped.</summary>
/// <param name="kind">Its kind, whose record types alone can have it.</param>
/// <param name="find">Finds the records with it among some of one type.</param>
/// <param name="progress">Told how many of the rows have been looked at, off the UI thread, while there are many.</param>
[SuppressMessage("Design", "CA1001", Justification = "The semaphore's wait handle, all it would dispose, is never made")]
internal sealed class MeasuredTest(
    FilterKind kind, Func<RecordKind, IReadOnlyList<RecordSummary>, CancellationToken, Task<IReadOnlySet<FormKey>>> find, Action<int, int> progress) : IRowTest
{
    private const int Together = 128;

    // the list and the counts ask at once; the second waits for what the first finds
    private readonly SemaphoreSlim _finding = new(1);
    private Known? _known;

    public bool OfTheRest => true;

    public bool Ready(FilterScope scope) => Of(scope) is { } known && scope.Rows.All(r => known.Has.ContainsKey(r.Record.FormKey));

    public async Task<Func<RecordRowViewModel, bool?>> Prepare(FilterScope scope, CancellationToken cancel)
    {
        await _finding.WaitAsync(cancel).ConfigureAwait(false);
        try
        {
            var known = Of(scope) ?? (_known = new Known(scope.Listed, scope.Changes, new()));
            List<RecordRowViewModel> wanted = [.. scope.Rows.Where(r => !known.Has.ContainsKey(r.Record.FormKey))];
            for (var done = 0; done < wanted.Count; done += Together)
            {
                if (wanted.Count > Together)
                {
                    progress(done, wanted.Count);
                }
                foreach (var rows in wanted.Skip(done).Take(Together).GroupBy(r => r.Kind))
                {
                    cancel.ThrowIfCancellationRequested();
                    List<RecordSummary> records = [.. rows.Select(r => r.Record)];
                    var found = kind.AppliesTo(rows.Key) ? await find(rows.Key, records, cancel).ConfigureAwait(false) : new HashSet<FormKey>();
                    foreach (var record in records)
                    {
                        known.Has[record.FormKey] = found.Contains(record.FormKey);
                    }
                }
            }
            return row => !known.Has.TryGetValue(row.Record.FormKey, out var has) || has;
        }
        finally
        {
            _finding.Release();
        }
    }

    private Known? Of(FilterScope scope) => _known is { } known && ReferenceEquals(known.Listed, scope.Listed) && known.Changes == scope.Changes ? known : null;

    /// <param name="Listed">The records listed when looked at.</param>
    /// <param name="Changes">The project's changes by then.</param>
    /// <param name="Has">Whether each record looked at has the value.</param>
    private sealed record Known(RecordCatalog Listed, long Changes, ConcurrentDictionary<FormKey, bool> Has);
}
