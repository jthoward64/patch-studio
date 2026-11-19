// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Runtime.InteropServices;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Import;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Reading;

namespace PatchStudio.Core.Records;

/// <summary>The load order's placed objects and NPCs by the base object they place, read from every active plugin's cells once.</summary>
/// <remarks>Millions of references, so each form is kept as an index into a table of plugins and an ID rather than a <see cref="FormKey"/>.</remarks>
public sealed class ReferenceIndex
{
    private readonly ModKey[] _mods;
    private readonly ModKey[] _plugins;
    private readonly Entry[] _entries;
    private readonly Dictionary<Key, int[]> _byBase;
    private readonly Dictionary<int, short[]> _overridden;
    private readonly Dictionary<Key, Key> _worldspaces;

    private ReferenceIndex(
        ModKey[] mods, ModKey[] plugins, Entry[] entries, Dictionary<Key, int[]> byBase, Dictionary<int, short[]> overridden, Dictionary<Key, Key> worldspaces,
        IReadOnlyList<UnreadablePlugin> unreadable) =>
        (_mods, _plugins, _entries, _byBase, _overridden, _worldspaces, Unreadable) = (mods, plugins, entries, byBase, overridden, worldspaces, unreadable);

    /// <summary>Active plugins whose references could not be read; their references are missing.</summary>
    public IReadOnlyList<UnreadablePlugin> Unreadable { get; }

    public int Count => _entries.Length;

    /// <summary>The references that place a base object.</summary>
    public IReadOnlyList<IndexedReference> Of(FormKey baseObject) =>
        Key.Of(baseObject, _mods) is { } key && _byBase.TryGetValue(key, out var found) ? [.. found.Select(Reference)] : [];

    public IndexedReference? Find(FormKey reference)
    {
        if (Key.Of(reference, _mods) is not { } key)
        {
            return null;
        }
        var at = Array.BinarySearch(_entries, new Entry(key, default, default, 0, 0));
        return at >= 0 ? Reference(at) : null;
    }

    /// <summary>The worldspace an exterior cell is in; null for an interior cell.</summary>
    public FormKey? WorldspaceOf(FormKey cell) =>
        Key.Of(cell, _mods) is { } key && _worldspaces.TryGetValue(key, out var worldspace) ? worldspace.FormKey(_mods) : null;

    public static ReferenceIndex Build(GameData data)
    {
        var reader = new PluginReader(data);
        var records = RecordReaders.For(data.Source.Release);
        var plugins = data.LoadOrder.Active.Select(p => p.ModKey).ToArray();
        var perPlugin = new IReadOnlyList<PlacedReference>?[plugins.Length];
        var cells = new IReadOnlyList<(FormKey Cell, FormKey Worldspace)>?[plugins.Length];
        var errors = new Contract.Problem?[plugins.Length];
        Parallel.For(0, plugins.Length, i =>
        {
            var read = Untrusted.Run(() => Read(reader, records, plugins[i])) is var run && run.TryGet(out var value, out errors[i]) ? value : null;
            (perPlugin[i], cells[i]) = (read?.References, read?.Cells);
        });

        var table = new Dictionary<ModKey, int>();
        int Mod(ModKey mod) => table.TryGetValue(mod, out var index) ? index : table[mod] = table.Count;
        var placed = new List<Entry>(perPlugin.Sum(p => p?.Count ?? 0));
        for (short plugin = 0; plugin < plugins.Length; plugin++)
        {
            foreach (var reference in perPlugin[plugin] ?? [])
            {
                placed.Add(new Entry(
                    new Key(Mod(reference.Reference.ModKey), reference.Reference.ID),
                    new Key(Mod(reference.Base.ModKey), reference.Base.ID),
                    new Key(Mod(reference.Cell.ModKey), reference.Cell.ID),
                    plugin,
                    reference.Kind == PlacedKinds.Npc ? (byte)1 : (byte)0));
            }
            perPlugin[plugin] = null;
        }
        // stable, so a reference's entries stay in load order and the last one wins
        var sorted = placed.Index().OrderBy(e => e.Item).ThenBy(e => e.Index).Select(e => e.Item).ToArray();
        placed.Clear();
        var winners = new List<Entry>(sorted.Length);
        var overridden = new Dictionary<int, short[]>();
        for (var start = 0; start < sorted.Length;)
        {
            var end = start + 1;
            while (end < sorted.Length && sorted[end].Reference.Equals(sorted[start].Reference))
            {
                end++;
            }
            if (end - start > 1)
            {
                overridden[winners.Count] = [.. sorted[start..end].Select(e => e.Winner)];
            }
            winners.Add(sorted[end - 1]);
            start = end;
        }
        var entries = winners.ToArray();
        var worldspaces = new Dictionary<Key, Key>();
        foreach (var (cell, worldspace) in cells.SelectMany(c => c ?? []))
        {
            worldspaces[new Key(Mod(cell.ModKey), cell.ID)] = new Key(Mod(worldspace.ModKey), worldspace.ID);
        }
        var byBase = entries.Index().GroupBy(e => e.Item.Base, e => e.Index).ToDictionary(g => g.Key, g => g.ToArray());
        var mods = new ModKey[table.Count];
        foreach (var (mod, index) in table)
        {
            mods[index] = mod;
        }
        return new ReferenceIndex(mods, plugins, entries, byBase, overridden, worldspaces,
            [.. plugins.Zip(errors).Where(p => p.Second is not null).Select(p => new UnreadablePlugin(p.First, p.Second!))]);
    }

    /// <summary>Writes the index for <see cref="ReadFrom"/>; an index with plugins it could not read is not written.</summary>
    internal void WriteTo(BinaryWriter writer)
    {
        if (Unreadable.Count > 0)
        {
            throw new InvalidOperationException("An index missing plugins it could not read is not kept");
        }
        WriteMods(writer, _mods);
        WriteMods(writer, _plugins);
        writer.Write(_entries.Length);
        writer.Write(MemoryMarshal.AsBytes(_entries.AsSpan()));
        writer.Write(_overridden.Count);
        foreach (var (entry, plugins) in _overridden)
        {
            writer.Write(entry);
            writer.Write(plugins.Length);
            writer.Write(MemoryMarshal.AsBytes(plugins.AsSpan()));
        }
        writer.Write(_worldspaces.Count);
        foreach (var (cell, worldspace) in _worldspaces)
        {
            writer.Write(MemoryMarshal.AsBytes(new[] { cell, worldspace }.AsSpan()));
        }
    }

    /// <summary>An index as <see cref="WriteTo"/> wrote it.</summary>
    /// <exception cref="EndOfStreamException">The file is cut short.</exception>
    internal static ReferenceIndex ReadFrom(BinaryReader reader)
    {
        var mods = ReadMods(reader);
        var plugins = ReadMods(reader);
        var entries = new Entry[reader.ReadInt32()];
        reader.BaseStream.ReadExactly(MemoryMarshal.AsBytes(entries.AsSpan()));
        var overridden = new Dictionary<int, short[]>();
        for (var count = reader.ReadInt32(); count > 0; count--)
        {
            var entry = reader.ReadInt32();
            var winners = new short[reader.ReadInt32()];
            reader.BaseStream.ReadExactly(MemoryMarshal.AsBytes(winners.AsSpan()));
            overridden[entry] = winners;
        }
        var worldspaces = new Dictionary<Key, Key>();
        var pair = new Key[2];
        for (var count = reader.ReadInt32(); count > 0; count--)
        {
            reader.BaseStream.ReadExactly(MemoryMarshal.AsBytes(pair.AsSpan()));
            worldspaces[pair[0]] = pair[1];
        }
        var byBase = entries.Index().GroupBy(e => e.Item.Base, e => e.Index).ToDictionary(g => g.Key, g => g.ToArray());
        return new ReferenceIndex(mods, plugins, entries, byBase, overridden, worldspaces, []);
    }

    private static void WriteMods(BinaryWriter writer, ModKey[] mods)
    {
        writer.Write(mods.Length);
        foreach (var mod in mods)
        {
            writer.Write(mod.FileName.String);
        }
    }

    private static ModKey[] ReadMods(BinaryReader reader)
    {
        var mods = new ModKey[reader.ReadInt32()];
        for (var i = 0; i < mods.Length; i++)
        {
            mods[i] = ModKey.FromFileName(reader.ReadString());
        }
        return mods;
    }

    private static Placements Read(PluginReader reader, IRecordReader records, ModKey plugin)
    {
        using var mod = reader.Open(plugin);
        return new Placements([.. records.PlacedReferences(mod)], [.. records.ExteriorCells(mod)]);
    }

    // a plugin's references and the worldspaces of its exterior cells
    private sealed record Placements(List<PlacedReference> References, List<(FormKey Cell, FormKey Worldspace)> Cells);

    private IndexedReference Reference(int index)
    {
        var entry = _entries[index];
        return new IndexedReference(
            entry.Reference.FormKey(_mods), entry.Base.FormKey(_mods), entry.Cell.FormKey(_mods),
            entry.Kind == 1 ? PlacedKinds.Npc : PlacedKinds.ObjectReference,
            _overridden.TryGetValue(index, out var plugins) ? [.. plugins.Select(p => _plugins[p])] : [_plugins[entry.Winner]]);
    }

    // a form as its plugin's place in the index's table and its ID
    private readonly record struct Key(int Mod, uint Id) : IComparable<Key>
    {
        public static Key? Of(FormKey form, ModKey[] mods) => Array.IndexOf(mods, form.ModKey) is var mod and >= 0 ? new Key(mod, form.ID) : null;

        public FormKey FormKey(ModKey[] mods) => new(mods[Mod], Id);

        public int CompareTo(Key other) => Mod != other.Mod ? Mod.CompareTo(other.Mod) : Id.CompareTo(other.Id);
    }

    // ordered by reference alone
    private readonly record struct Entry(Key Reference, Key Base, Key Cell, short Winner, byte Kind) : IComparable<Entry>
    {
        public int CompareTo(Entry other) => Reference.CompareTo(other.Reference);
    }
}
