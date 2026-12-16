// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Patching;

/// <summary>What one run read of the modlist while asking Recipes about each record, gathered as the session's modlist answers.</summary>
/// <remarks>The run and the record being asked about are ambient, flowing into the work a Recipe starts, so patchers report nothing themselves.</remarks>
internal sealed class InputRecorder
{
    private static readonly AsyncLocal<InputRecorder?> Running = new();
    private static readonly AsyncLocal<RecordReads?> Asking = new();

    private readonly ConcurrentDictionary<FormKey, RecordReads> _reads = new();

    /// <summary>What was read while asked about each record, by the record.</summary>
    public IReadOnlyDictionary<FormKey, RecordReads> Reads => _reads;

    /// <summary>Records what is read from here on, on this flow of work, until disposed.</summary>
    public IDisposable Recording()
    {
        var before = Running.Value;
        Running.Value = this;
        return new Restore(() => Running.Value = before);
    }

    /// <summary>Counts what is read from here on as read for the record, while a run records, until disposed.</summary>
    public static IDisposable Asked(Contract.IRecordContext record)
    {
        if (Running.Value is not { } run)
        {
            return Restore.Nothing;
        }
        var before = Asking.Value;
        var reads = run._reads.GetOrAdd(record.FormKey, r => new RecordReads(r));
        reads.Type(record.RecordType);
        Asking.Value = reads;
        return new Restore(() => Asking.Value = before);
    }

    /// <summary>Where the modlist reports a read; null when nothing records.</summary>
    public static RecordReads? Current => Asking.Value;

    private sealed class Restore(Action undo) : IDisposable
    {
        public static readonly IDisposable Nothing = new Restore(() => { });

        public void Dispose() => undo();
    }
}

/// <summary>What was read while asked about one record: the types of the records read, files and folder listings.</summary>
internal sealed class RecordReads(FormKey record)
{
    private readonly ConcurrentDictionary<string, byte> _types = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, byte> _files = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, byte> _listings = new(StringComparer.OrdinalIgnoreCase);

    public FormKey Record => record;

    public IEnumerable<string> Types => _types.Keys;

    public IEnumerable<string> Files => _files.Keys;

    public IEnumerable<string> Listings => _listings.Keys;

    public void Type(string recordType) => _types.TryAdd(recordType, 0);

    public void File(string path) => _files.TryAdd(Modlists.DataPath.Normalize(path), 0);

    public void Listing(string folder) => _listings.TryAdd(Modlists.DataPath.Normalize(folder), 0);
}
