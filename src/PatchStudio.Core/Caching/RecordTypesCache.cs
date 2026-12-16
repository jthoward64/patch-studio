// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Caching;

/// <summary>The type each record was last found as on a modlist, so a session looks for it there first; any project's records, kept together.</summary>
/// <param name="path">The cache file; null to keep nothing.</param>
internal sealed class RecordTypesCache(string? path)
{
    private const string Header = "patchstudio-record-types-1";

    // guards the file's read-modify-write and _known
    private readonly Lock _gate = new();

    // what the file held when last read or written here
    private Dictionary<FormKey, string> _known = [];

    /// <summary>The types kept; none when the file is missing or does not read.</summary>
    public IReadOnlyDictionary<FormKey, string> Read()
    {
        lock (_gate)
        {
            return ReadLocked();
        }
    }

    private Dictionary<FormKey, string> ReadLocked() => _known = (path is null ? null : CacheFile.Read(path, Header, ReadTypes)) ?? [];

    /// <summary>Adds the types to those kept, a record's latest type replacing an earlier one; the file is written only when that changes what it holds.</summary>
    public void Keep(IReadOnlyDictionary<FormKey, string> types)
    {
        lock (_gate)
        {
            KeepLocked(types);
        }
    }

    private void KeepLocked(IReadOnlyDictionary<FormKey, string> types)
    {
        if (path is null || types.All(t => _known.TryGetValue(t.Key, out var known) && known == t.Value))
        {
            return;
        }
        var kept = new Dictionary<FormKey, string>(ReadLocked());
        foreach (var (record, type) in types)
        {
            kept[record] = type;
        }
        var written = CacheFile.Write(path, Header, writer =>
        {
            writer.Write(kept.Count);
            foreach (var (record, type) in kept)
            {
                writer.Write(record.ModKey.FileName.String);
                writer.Write(record.ID);
                writer.Write(type);
            }
        });
        if (written)
        {
            _known = kept;
        }
    }

    private static Dictionary<FormKey, string> ReadTypes(BinaryReader reader)
    {
        var count = reader.ReadInt32();
        var types = new Dictionary<FormKey, string>(count);
        for (var i = 0; i < count; i++)
        {
            var (plugin, id, type) = (reader.ReadString(), reader.ReadUInt32(), reader.ReadString());
            types[new FormKey(ModKey.FromFileName(plugin), id)] = type;
        }
        return types;
    }
}
