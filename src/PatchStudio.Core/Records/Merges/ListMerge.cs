// SPDX-FileCopyrightText: 2005-2009 Wrye
// SPDX-FileCopyrightText: 2010-2026 Wrye Bash Team
// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-or-later
// Ported from https://github.com/wrye-bash/wrye-bash 6b34d6bdccd6ec4d2e93479f34b330aa43376e92: Mopy/bash/brec/common_records.py
// Ported from https://github.com/wrye-bash/wrye-bash 6b34d6bdccd6ec4d2e93479f34b330aa43376e92: Mopy/bash/patcher/patchers/mergers.py

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Records.Merges;

/// <summary>A leveled list's entries merged over its override chain: each plugin adds the forms not listed yet, a Delev plugin takes out what its
/// masters list and it does not, and a Relev plugin's own entries replace those of the same forms.</summary>
internal static class ListMerge
{
    public const string Delev = "Delev";

    public const string Relev = "Relev";

    /// <summary>The merged entries, by level and then as they came; the first plugin's entries for a form unless a Relev plugin gives it.</summary>
    /// <param name="chain">The versions in load order, the origin first.</param>
    /// <param name="form">The form an entry gives.</param>
    /// <param name="level">The level an entry needs.</param>
    public static MergeResult<T> Of<T>(IReadOnlyList<MergeVersion<T>> chain, Func<T, FormKey> form, Func<T, int> level)
    {
        ArgumentNullException.ThrowIfNull(chain);
        var entries = chain[0].Entries.ToList();
        var items = entries.Select(form).ToHashSet();
        var added = false;
        Dictionary<FormKey, ModKey> removedBy = [];
        foreach (var version in chain.Skip(1))
        {
            var own = version.Entries.Select(form).ToHashSet();
            var re = version.Tags.Contains(Relev) ? own : [];
            var de = version.Tags.Contains(Delev) ? Masters(chain, version, form).Where(f => !own.Contains(f)).ToHashSet() : [];
            if (de.Count > 0 || re.Count > 0)
            {
                foreach (var gone in entries.Select(form).Where(de.Contains))
                {
                    removedBy[gone] = version.Plugin;
                }
                entries.RemoveAll(e => de.Contains(form(e)) || re.Contains(form(e)));
                items.UnionWith(de);
                items.ExceptWith(re);
            }
            var fresh = version.Entries.Where(e => !items.Contains(form(e))).ToList();
            entries.AddRange(fresh);
            items.UnionWith(fresh.Select(form));
            added |= fresh.Count > 0;
        }
        return new(added ? [.. entries.OrderBy(level)] : entries, removedBy);
    }

    /// <summary>The list's own fields merged the same way: a Relev plugin's replace them whole, any other's replace those it sets and add its flags.</summary>
    /// <param name="chain">The versions in load order, the origin first.</param>
    /// <param name="fields">A version's fields.</param>
    public static ListFields Fields<T>(IReadOnlyList<MergeVersion<T>> chain, Func<MergeVersion<T>, ListFields> fields)
    {
        ArgumentNullException.ThrowIfNull(chain);
        ArgumentNullException.ThrowIfNull(fields);
        return chain.Skip(1).Aggregate(fields(chain[0]), (merged, version) => version.Tags.Contains(Relev) ? fields(version) : merged.Under(fields(version)));
    }

    private static IEnumerable<FormKey> Masters<T>(IReadOnlyList<MergeVersion<T>> chain, MergeVersion<T> version, Func<T, FormKey> form) =>
        chain.TakeWhile(v => v != version).Where(v => version.Masters.Contains(v.Plugin)).SelectMany(v => v.Entries.Select(form));
}
