// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Caching;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Reading;

namespace PatchStudio.Core.Records;

/// <summary>A part of the load order the index could not read.</summary>
/// <param name="Plugin">The plugin.</param>
/// <param name="Kind">The record type whose records were cut short; null for one record.</param>
/// <param name="Record">The record whose links could not be read; null for a record type.</param>
/// <param name="Message">Why.</param>
public sealed record UnreadLinks(ModKey Plugin, string? Kind, FormKey? Record, string Message);

/// <summary>A winning record that links to a form.</summary>
/// <param name="Record">The record.</param>
/// <param name="Kind">Its record type's name.</param>
public readonly record struct LinkingRecord(FormKey Record, string Kind);

/// <summary>
/// The load order's winning records by each form they link to, read from every active plugin once and kept in a mapped file, so a lookup reads
/// only the pages it needs.
/// </summary>
/// <remarks>Millions of links, so a form is kept as its plugin's place in a table and its ID, packed in eight bytes with a linking record's type.</remarks>
public sealed class LinkIndex : IDisposable
{
    private const int TargetSize = 12;
    private const int KindShift = 48;
    private const ulong FormBits = (1UL << KindShift) - 1;

    private readonly MappedPayload _payload;
    private readonly ModKey[] _mods;
    private readonly string[] _kinds;
    private readonly Dictionary<ModKey, uint> _modIndex;
    private readonly long _targets;
    private readonly long _targetCount;
    private readonly long _referrers;
    private readonly long _referrerCount;

    private LinkIndex(MappedPayload payload)
    {
        _payload = payload;
        var view = payload.View;
        (_targets, _targetCount, _referrers, _referrerCount) = (view.ReadInt64(0), view.ReadInt64(8), view.ReadInt64(16), view.ReadInt64(24));
        var tail = view.ReadInt64(32);
        var bytes = new byte[payload.Length - tail];
        view.ReadArray(tail, bytes, 0, bytes.Length);
        using var reader = new BinaryReader(new MemoryStream(bytes), Encoding.UTF8);
        _mods = new ModKey[reader.ReadInt32()];
        for (var i = 0; i < _mods.Length; i++)
        {
            _mods[i] = ModKey.FromFileName(reader.ReadString());
        }
        _kinds = new string[reader.ReadInt32()];
        for (var i = 0; i < _kinds.Length; i++)
        {
            _kinds[i] = reader.ReadString();
        }
        _modIndex = _mods.Index().ToDictionary(m => m.Item, m => (uint)m.Index);
        var unread = new UnreadLinks[reader.ReadInt32()];
        for (var i = 0; i < unread.Length; i++)
        {
            var plugin = ModKey.FromFileName(reader.ReadString());
            var kind = reader.ReadString();
            var record = reader.ReadString();
            unread[i] = new UnreadLinks(plugin, kind.Length > 0 ? kind : null, record.Length > 0 ? FormKey.Factory(record) : null, reader.ReadString());
        }
        Unread = unread;
        var unseen = new FormKey[reader.ReadInt32()];
        for (var i = 0; i < unseen.Length; i++)
        {
            unseen[i] = FormKey.Factory(reader.ReadString());
        }
        Unseen = unseen;
    }

    /// <summary>What could not be read, so may link to a form unseen.</summary>
    public IReadOnlyList<UnreadLinks> Unread { get; }

    /// <summary>The forms winning records link to that no record of the types read gives, in order; one may still be a record of another type.</summary>
    public IReadOnlyList<FormKey> Unseen { get; }

    /// <summary>The winning records that link to a form, each once.</summary>
    public IReadOnlyList<LinkingRecord> Of(FormKey target)
    {
        if (!_modIndex.TryGetValue(target.ModKey, out var mod))
        {
            return [];
        }
        var key = Pack(mod, target.ID);
        var view = _payload.View;
        var (low, high) = (0L, _targetCount - 1);
        while (low <= high)
        {
            var middle = low + ((high - low) / 2);
            var found = view.ReadUInt64(_targets + (middle * TargetSize));
            if (found == key)
            {
                var start = view.ReadInt32(_targets + (middle * TargetSize) + 8);
                var end = middle + 1 < _targetCount ? view.ReadInt32(_targets + ((middle + 1) * TargetSize) + 8) : _referrerCount;
                var linking = new LinkingRecord[end - start];
                for (var i = 0; i < linking.Length; i++)
                {
                    var referrer = view.ReadUInt64(_referrers + ((start + i) * 8L));
                    linking[i] = new LinkingRecord(Unpack(referrer & FormBits), _kinds[(int)(referrer >> KindShift)]);
                }
                return linking;
            }
            (low, high) = found < key ? (middle + 1, high) : (low, middle - 1);
        }
        return [];
    }

    /// <summary>The index mapped from a payload <see cref="Write"/> wrote; it owns the payload.</summary>
    internal static LinkIndex Open(MappedPayload payload) => new(payload);

    /// <summary>Reads every active plugin's records, the winning one of each form, and writes the index.</summary>
    /// <param name="data">The load order.</param>
    /// <param name="kinds">The record types to read.</param>
    /// <param name="writer">Where the payload goes.</param>
    internal static void Write(GameData data, IReadOnlyList<RecordKind> kinds, BinaryWriter writer)
    {
        var table = new Dictionary<ModKey, uint>();
        ulong Key(FormKey form) => Pack(table.TryGetValue(form.ModKey, out var m) ? m : table[form.ModKey] = (uint)table.Count, form.ID);
        var reader = new PluginReader(data);
        var seen = new HashSet<FormKey>();
        var pairs = new List<(ulong Target, ulong Referrer)>();
        var unread = new List<UnreadLinks>();
        var targets = new HashSet<ulong>();
        foreach (var plugin in data.LoadOrder.Active.Reverse().Select(p => p.ModKey))
        {
            using var mod = reader.Open(plugin);
            foreach (var (place, kind) in kinds.Index())
            {
                Untrusted.Run(() =>
                {
                    foreach (var record in kind.In(mod))
                    {
                        if (!seen.Add(record.FormKey))
                        {
                            continue;
                        }
                        targets.Clear();
                        if (Untrusted.Run(() => Links(record, targets, Key)) is var read && !read.TryGet(out _, out var error))
                        {
                            unread.Add(new UnreadLinks(plugin, null, record.FormKey, Text(error)));
                            continue;
                        }
                        var referrer = Key(record.FormKey) | ((ulong)place << KindShift);
                        pairs.AddRange(targets.Select(t => (t, referrer)));
                    }
                    return true;
                }).TryGet(out _, out var cut);
                if (cut is not null)
                {
                    unread.Add(new UnreadLinks(plugin, kind.Name, null, Text(cut)));
                }
            }
        }
        var mods = new ModKey[table.Count];
        foreach (var (mod, index) in table)
        {
            mods[index] = mod;
        }
        List<FormKey> unseen = [.. pairs.Select(p => p.Target).Distinct().Select(t => new FormKey(mods[(int)(t >> 32)], (uint)t)).Where(f => !seen.Contains(f)).OrderBy(f => f.ToString(), StringComparer.Ordinal)];
        seen.Clear();
        pairs.Sort();

        var targetCount = pairs.Count == 0 ? 0 : 1 + Enumerable.Range(1, pairs.Count - 1).Count(i => pairs[i].Target != pairs[i - 1].Target);
        const long header = 40;
        var referrers = header + (targetCount * (long)TargetSize);
        var tail = referrers + (pairs.Count * 8L);
        writer.Write(header);
        writer.Write((long)targetCount);
        writer.Write(referrers);
        writer.Write((long)pairs.Count);
        writer.Write(tail);
        for (var i = 0; i < pairs.Count; i++)
        {
            if (i == 0 || pairs[i].Target != pairs[i - 1].Target)
            {
                writer.Write(pairs[i].Target);
                writer.Write(i);
            }
        }
        foreach (var (_, referrer) in pairs)
        {
            writer.Write(referrer);
        }
        writer.Write(mods.Length);
        foreach (var mod in mods)
        {
            writer.Write(mod.FileName.String);
        }
        writer.Write(kinds.Count);
        foreach (var kind in kinds)
        {
            writer.Write(kind.Name);
        }
        writer.Write(unread.Count);
        foreach (var u in unread)
        {
            writer.Write(u.Plugin.FileName.String);
            writer.Write(u.Kind ?? "");
            writer.Write(u.Record?.ToString() ?? "");
            writer.Write(u.Message);
        }
        writer.Write(unseen.Count);
        foreach (var form in unseen)
        {
            writer.Write(form.ToString());
        }
    }

    public void Dispose() => _payload.Dispose();

    private static bool Links(IMajorRecordGetter record, HashSet<ulong> targets, Func<FormKey, ulong> key)
    {
        foreach (var link in record.EnumerateFormLinks(false))
        {
            if (!link.FormKey.IsNull)
            {
                targets.Add(key(link.FormKey));
            }
        }
        return true;
    }

    private static string Text(Contract.Problem problem) => problem is Failed failed ? failed.Message.Split('\n')[0] : problem.GetType().Name;

    private static ulong Pack(uint mod, uint id) => ((ulong)mod << 32) | id;

    private FormKey Unpack(ulong key) => new(_mods[(int)(key >> 32)], (uint)key);
}
