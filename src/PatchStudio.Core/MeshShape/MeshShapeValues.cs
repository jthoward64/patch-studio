// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using PatchStudio.Core.Caching;
using PatchStudio.Core.Modlists;

namespace PatchStudio.Core.MeshShape;

/// <summary>Values worked out from mesh shape casts, by the meshes cast and what each value is, kept in memory and in a file between sessions.</summary>
/// <remarks>
/// A value is given back only while every data file its cast read comes from the same file, of the same size and time, as when it
/// was read, and the file of values was written by the same build, on the same device, for the same game and context; anything
/// else is worked out again.
/// </remarks>
/// <param name="data">The modlist's data, which stamps the files read.</param>
/// <param name="path">The file kept between sessions; null keeps values only in memory.</param>
/// <param name="context">What every value depends on besides the files its cast read, such as the order skeletons are tried in.</param>
/// <param name="saveAfter">How long after a value is added the file is written, so values added together are written once.</param>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1001", Justification = "The source only cancels a delay and holds nothing to let go of")]
public sealed class MeshShapeValues(GameData data, string? path, Func<string> context, TimeSpan saveAfter)
{
    // raised whenever what the file holds changes shape
    private const int Format = 1;
    private const long Absent = -1;

    private readonly Lazy<string> _header = new(() => $"{Format}|{typeof(MeshShapeValues).Module.ModuleVersionId:N}|{data.Source.Release}|{Tracer.Name}\n{context()}");
    private readonly Lock _loading = new();
    // held while the file is written or cleared, so a write never puts back values cleared
    private readonly Lock _saving = new();
    private int _pending;
    // under _saving
    private bool _retired;
    private readonly CancellationTokenSource _retiring = new();

    // read from the file on first use
    private ConcurrentDictionary<string, Entry> Entries
    {
        get
        {
            lock (_loading)
            {
                return field ??= (path is null ? null : CacheFile.Read(path, _header.Value, Read)) ?? new(StringComparer.Ordinal);
            }
        }
        set
        {
            lock (_loading)
            {
                field = value;
            }
        }
    }

    /// <summary>The values kept for the measures of a set of meshes, when every one is kept and still holds.</summary>
    /// <param name="meshes">The meshes cast, and the wearer's body.</param>
    /// <param name="measures">Each measure, named whole.</param>
    public double?[]? Get(string meshes, IReadOnlyList<string> measures)
    {
        if (!Entries.TryGetValue(meshes, out var entry) || !Holds(entry))
        {
            return null;
        }
        lock (entry)
        {
            var values = new double?[measures.Count];
            for (var i = 0; i < measures.Count; i++)
            {
                if (!entry.Values.TryGetValue(measures[i], out values[i]))
                {
                    return null;
                }
            }
            return values;
        }
    }

    /// <summary>Keeps values worked out from a cast, with the files it read as they stood before they were first read this session.</summary>
    /// <param name="meshes">The meshes cast, and the wearer's body.</param>
    /// <param name="inputs">Every data file the values can depend on, relative to the data folder.</param>
    /// <param name="measures">Each measure, named whole.</param>
    /// <param name="values">Each measure's value.</param>
    public void Put(string meshes, IEnumerable<string> inputs, IReadOnlyList<string> measures, IReadOnlyList<double?> values)
    {
        Input[] stamped = [.. inputs.Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.OrdinalIgnoreCase).Select(Stamp)];
        var entry = Entries.AddOrUpdate(
            meshes,
            _ => new Entry(stamped),
            (_, kept) => Holds(kept) && kept.Inputs.SequenceEqual(stamped) ? kept : new Entry(stamped));
        lock (entry)
        {
            for (var i = 0; i < measures.Count; i++)
            {
                entry.Values[measures[i]] = values[i];
            }
        }
        if (path is not null && Interlocked.Exchange(ref _pending, 1) == 0)
        {
            _ = Task.Delay(saveAfter, _retiring.Token).ContinueWith(_ => Save(), CancellationToken.None, TaskContinuationOptions.NotOnCanceled, TaskScheduler.Default);
        }
    }

    /// <summary>Writes the file now, with every value that still holds.</summary>
    public void Save()
    {
        if (path is null)
        {
            return;
        }
        lock (_saving)
        {
            if (_retired)
            {
                return;
            }
            Interlocked.Exchange(ref _pending, 0);
            var kept = Entries.Where(e => Holds(e.Value)).Select(e => (e.Key, e.Value.Inputs, Values: Snapshot(e.Value))).ToList();
            CacheFile.Write(path, _header.Value, writer => Write(writer, kept));
        }
    }

    /// <summary>Writes the file now when a value was added since it was last written.</summary>
    public void SaveAdded()
    {
        if (Volatile.Read(ref _pending) != 0)
        {
            Save();
        }
    }

    /// <summary>Never writes the file again, which values of the same modlist read since are kept in.</summary>
    public void Retire()
    {
        lock (_saving)
        {
            _retired = true;
        }
        _retiring.Cancel();
    }

    /// <summary>Forgets every value, in memory and in the file.</summary>
    public void Clear()
    {
        lock (_saving)
        {
            Entries = new(StringComparer.Ordinal);
            if (path is not null && File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    private Input Stamp(string path) =>
        data.Stamp(path) is var (from, stamp) ? new Input(path, from, stamp?.Length ?? Absent, stamp?.Ticks ?? Absent) : new Input(path, "", Absent, Absent);

    private bool Holds(Entry entry)
    {
        entry.Holds ??= entry.Inputs.All(i => Stamp(i.Path) == i);
        return entry.Holds.Value;
    }

    private static KeyValuePair<string, double?>[] Snapshot(Entry entry)
    {
        lock (entry)
        {
            return [.. entry.Values];
        }
    }

    // every string once, then each entry by the strings' places
    private static void Write(BinaryWriter writer, List<(string Key, Input[] Inputs, KeyValuePair<string, double?>[] Values)> entries)
    {
        var places = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var text in entries.SelectMany(e => e.Inputs.SelectMany(i => new[] { i.Path, i.From }).Concat(e.Values.Select(v => v.Key))))
        {
            places.TryAdd(text, places.Count);
        }
        writer.Write(places.Count);
        foreach (var text in places.Keys)
        {
            writer.Write(text);
        }
        writer.Write(entries.Count);
        foreach (var (key, inputs, values) in entries)
        {
            writer.Write(key);
            writer.Write(inputs.Length);
            foreach (var input in inputs)
            {
                writer.Write(places[input.Path]);
                writer.Write(places[input.From]);
                writer.Write(input.Length);
                writer.Write(input.Ticks);
            }
            writer.Write(values.Length);
            foreach (var (measure, value) in values)
            {
                writer.Write(places[measure]);
                writer.Write(value.HasValue);
                writer.Write(value ?? 0);
            }
        }
    }

    private static ConcurrentDictionary<string, Entry> Read(BinaryReader reader)
    {
        var texts = new string[reader.ReadInt32()];
        for (var i = 0; i < texts.Length; i++)
        {
            texts[i] = reader.ReadString();
        }
        var entries = new ConcurrentDictionary<string, Entry>(StringComparer.Ordinal);
        for (var count = reader.ReadInt32(); count > 0; count--)
        {
            var key = reader.ReadString();
            var inputs = new Input[reader.ReadInt32()];
            for (var i = 0; i < inputs.Length; i++)
            {
                inputs[i] = new Input(texts[reader.ReadInt32()], texts[reader.ReadInt32()], reader.ReadInt64(), reader.ReadInt64());
            }
            var entry = new Entry(inputs);
            for (var values = reader.ReadInt32(); values > 0; values--)
            {
                var measure = texts[reader.ReadInt32()];
                var has = reader.ReadBoolean();
                var value = reader.ReadDouble();
                entry.Values[measure] = has ? value : null;
            }
            entries[key] = entry;
        }
        return entries;
    }

    /// <param name="Path">Relative to the data folder.</param>
    /// <param name="From">The file it is read from, its archive for an archived one; empty when the data folder lacks it.</param>
    /// <param name="Length">That file's size; -1 when absent.</param>
    /// <param name="Ticks">That file's last write; -1 when absent.</param>
    private readonly record struct Input(string Path, string From, long Length, long Ticks);

    // values guarded by locking the entry
    private sealed class Entry(Input[] inputs)
    {
        public Input[] Inputs { get; } = inputs;

        public Dictionary<string, double?> Values { get; } = [with(StringComparer.Ordinal)];

        // whether every input is as stamped; null until looked at this session
        public bool? Holds { get; set; }
    }
}
