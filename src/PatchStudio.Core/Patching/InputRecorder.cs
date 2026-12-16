// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;

namespace PatchStudio.Core.Patching;

/// <summary>What one run read of the modlist while asking Recipes about each record, gathered through the modlist each ask hands them.</summary>
internal sealed class InputRecorder
{
    private readonly ConcurrentDictionary<FormKey, RecordReads> _reads = new();

    /// <summary>What was read while asked about each record, by the record.</summary>
    public IReadOnlyDictionary<FormKey, RecordReads> Reads => _reads;

    /// <summary>The modlist as Recipes asked about the record read it, what is read through it counted as read for the record.</summary>
    public IModlistContext Asking(IRecordContext record, IModlistContext modlist)
    {
        var reads = _reads.GetOrAdd(record.FormKey, r => new RecordReads(r));
        reads.Type(record.RecordType);
        return new Recorded(modlist, reads);
    }

    private sealed class Recorded(IModlistContext modlist, RecordReads reads) : ForwardedModlist(modlist)
    {
        public override IRecordContext? Record(FormKey form, string recordType)
        {
            reads.Type(recordType);
            return Inner.Record(form, recordType);
        }

        public override IReadOnlyDictionary<FormKey, IReadOnlySet<ModKey>>? KeywordsUsedOn(string recordType)
        {
            reads.Type(recordType);
            return Inner.KeywordsUsedOn(recordType);
        }

        public override bool FileExists(string path)
        {
            reads.File(path);
            return Inner.FileExists(path);
        }

        public override Stream? OpenFile(string path)
        {
            reads.File(path);
            return Inner.OpenFile(path);
        }

        public override IEnumerable<string> FilesUnder(string folder, bool nested = true)
        {
            reads.Listing(folder);
            return Inner.FilesUnder(folder, nested);
        }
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
