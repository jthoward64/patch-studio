// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Core.Patching;

/// <summary>Records as one Recipe run sees them: what runtime frameworks and the project's Edits do to them applied.</summary>
/// <remarks>The run is ambient, flowing into the work a Recipe starts, so the session's modlist answers through it.</remarks>
/// <param name="edits">The project's Edits on a record.</param>
/// <param name="modlist">Resolves keywords named by editor ID.</param>
/// <param name="baseline">What runtime frameworks do to a record, before the project's Edits.</param>
/// <param name="own">The records the project makes, before its Edits; none when null.</param>
internal sealed class RunView(
    Func<FormKey, IEnumerable<AppliedEdit>> edits, IModlistContext modlist, Func<IRecordContext, IEnumerable<AppliedEdit>> baseline, IReadOnlyList<IRecordContext>? own = null)
{
    private static readonly AsyncLocal<RunView?> Running = new();

    private readonly ConcurrentDictionary<FormKey, IRecordContext> _seen = new();
    private readonly IReadOnlyList<IRecordContext> _own = own ?? [];

    /// <summary>Answers through this run from here on, on this flow of work, until disposed.</summary>
    public IDisposable Viewing()
    {
        var before = Running.Value;
        Running.Value = this;
        return new Restore(() => Running.Value = before);
    }

    /// <summary>The record as the running run sees it; as given while no run is.</summary>
    /// <param name="record">The record as the load order leaves it.</param>
    public static IRecordContext Seen(IRecordContext record) => Running.Value is { } run ? run.Of(record) : record;

    /// <summary>The records of a type the project makes, while a run is running.</summary>
    public static IReadOnlyList<FormKey> Made(string recordType) =>
        Running.Value is { } run ? [.. run._own.Where(r => r.RecordType == recordType).Select(r => r.FormKey)] : [];

    /// <summary>A record of a type the project makes, before its Edits, while a run is running; null otherwise.</summary>
    public static IRecordContext? Own(FormKey form, string recordType) =>
        Running.Value?._own.FirstOrDefault(r => r.FormKey == form && r.RecordType == recordType);

    private IRecordContext Of(IRecordContext record) => _seen.GetOrAdd(record.FormKey, _ =>
    {
        // what the frameworks read of other records while working this one out is the load order's
        Running.Value = null;
        try
        {
            return EffectiveContext.Of(record, edits(record.FormKey).Concat(baseline(record)).Select(e => e.Edit), modlist);
        }
        finally
        {
            Running.Value = this;
        }
    });

    private sealed class Restore(Action undo) : IDisposable
    {
        public void Dispose() => undo();
    }
}
