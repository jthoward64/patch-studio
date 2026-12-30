// SPDX-FileCopyrightText: 2005-2009 Wrye
// SPDX-FileCopyrightText: 2010-2026 Wrye Bash Team
// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-or-later
// Ported from https://github.com/wrye-bash/wrye-bash 6b34d6bdccd6ec4d2e93479f34b330aa43376e92: Mopy/bash/patcher/patchers/mergers.py

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Records.Merges;

/// <summary>A container's or NPC's items merged over its override chain: what each plugin adds against its masters is put back on the winner, and
/// what it takes out or changes too where it is tagged Invent.Remove or Invent.Change.</summary>
internal static class InventoryMerge
{
    public const string Remove = "Invent.Remove";

    public const string Change = "Invent.Change";

    private sealed record Delta<T>(ModKey From, IReadOnlyList<T> Removed, IReadOnlyList<(T Entry, int Wanted)> Added, IReadOnlyList<(T Old, T New)> Changed);

    /// <summary>The merged entries: the winner's, then each plugin's changes in load order.</summary>
    /// <param name="chain">The versions in load order, the origin first.</param>
    /// <param name="form">The form an entry gives.</param>
    public static MergeResult<T> Of<T>(IReadOnlyList<MergeVersion<T>> chain, Func<T, FormKey> form)
        where T : notnull
    {
        ArgumentNullException.ThrowIfNull(chain);
        List<Delta<T>> deltas = [];
        foreach (var version in chain.Skip(1))
        {
            if (chain.TakeWhile(v => v != version).LastOrDefault(v => version.Masters.Contains(v.Plugin)) is not { } master)
            {
                continue;
            }
            var before = deltas.Where(d => version.Masters.Contains(d.From)).Aggregate(master.Entries.ToList(), (entries, delta) => Apply(delta, entries, form));
            var (removed, added, changed) = Diff(before, version.Entries, form);
            var kept = new Delta<T>(version.Plugin, version.Tags.Contains(Remove) ? removed : [], added, version.Tags.Contains(Change) ? changed : []);
            if (kept.Removed.Count + kept.Added.Count + kept.Changed.Count > 0)
            {
                deltas.Add(kept);
            }
        }
        var merged = chain[^1].Entries.ToList();
        Dictionary<FormKey, ModKey> removedBy = [];
        foreach (var delta in deltas)
        {
            var applied = Apply(delta, merged, form);
            foreach (var gone in merged.Select(form).Except(applied.Select(form)))
            {
                removedBy[gone] = delta.From;
            }
            merged = applied;
        }
        return new(merged, removedBy);
    }

    private static (List<T> Removed, List<(T, int)> Added, List<(T, T)> Changed) Diff<T>(List<T> master, IReadOnlyList<T> mod, Func<T, FormKey> form)
        where T : notnull
    {
        var removed = master.ToList();
        var fresh = mod.Where(e => !removed.Remove(e)).ToList();
        var counts = mod.GroupBy(form).ToDictionary(g => g.Key, g => g.Count());
        List<(T, int)> added = [];
        List<(T, T)> changed = [];
        foreach (var entry in fresh)
        {
            if (removed.FindIndex(e => form(e) == form(entry)) is var i and >= 0)
            {
                changed.Add((removed[i], entry));
                removed.RemoveAt(i);
            }
            else
            {
                added.Add((entry, counts[form(entry)]));
            }
        }
        return (removed, added, changed);
    }

    private static List<T> Apply<T>(Delta<T> delta, List<T> current, Func<T, FormKey> form)
        where T : notnull
    {
        var entries = current.ToList();
        int Find(T entry) => entries.IndexOf(entry) is var i and >= 0 ? i : entries.FindIndex(e => form(e) == form(entry));
        foreach (var old in delta.Removed)
        {
            if (Find(old) is var i and >= 0)
            {
                entries.RemoveAt(i);
            }
        }
        foreach (var (old, @new) in delta.Changed)
        {
            if (Find(old) is var i and >= 0)
            {
                entries[i] = @new;
            }
        }
        var counts = entries.GroupBy(form).ToDictionary(g => g.Key, g => g.Count());
        foreach (var (@new, wanted) in delta.Added)
        {
            if (counts.GetValueOrDefault(form(@new)) < wanted)
            {
                entries.Add(@new);
                counts[form(@new)] = counts.GetValueOrDefault(form(@new)) + 1;
            }
        }
        return entries;
    }
}
