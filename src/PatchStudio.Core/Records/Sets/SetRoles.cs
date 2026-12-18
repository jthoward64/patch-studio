// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Records.Sets;

/// <summary>A set's roles, the pieces sharing slots, and each role's alternatives, the pieces or groups of pieces that stand in for each other.</summary>
internal static class SetRoles
{
    // several-piece alternatives made of one piece of each group inside a host, at most
    private const int Combined = 12;

    /// <param name="set">The set's pieces in order.</param>
    /// <param name="slots">Each piece's biped slots, as flags.</param>
    /// <returns>Each role's alternatives, in order.</returns>
    public static List<List<List<FormKey>>> Of(IReadOnlyList<FormKey> set, Func<FormKey, uint> slots) =>
        [.. SetGrouping.Components(set.Count, (a, b) => (slots(set[a]) & slots(set[b])) != 0).Select(r => Alternatives([.. r.Select(i => set[i])], slots))];

    private static List<List<FormKey>> Alternatives(List<FormKey> role, Func<FormKey, uint> slots)
    {
        // a piece whose slots lie within others' is part of what stands in for them
        Dictionary<FormKey, List<FormKey>> inside = [];
        foreach (var piece in role)
        {
            List<FormKey> hosts = [.. role.Where(h => h != piece && Within(slots(piece), slots(h)))];
            if (hosts.Count > 0)
            {
                inside[piece] = hosts;
            }
        }
        List<List<FormKey>> alternatives = [.. role.Where(p => !inside.ContainsKey(p)).Select(p => new List<FormKey> { p })];
        foreach (var hosted in inside.GroupBy(i => string.Join(' ', i.Value.Select(h => h.ToString()).Order(StringComparer.Ordinal))).Select(g => g.Select(i => i.Key).ToList()))
        {
            // pieces sharing slots stand in for each other; one from each such group together stand in for the hosts
            List<List<FormKey>> parts = [.. SetGrouping.Components(hosted.Count, (a, b) => (slots(hosted[a]) & slots(hosted[b])) != 0).Select(c => c.Select(i => hosted[i]).ToList())];
            alternatives.AddRange(parts.Count == 1 ? parts[0].Select(p => new List<FormKey> { p }) : Product(parts).Take(Combined));
        }
        return alternatives;
    }

    private static bool Within(uint piece, uint host) => piece != host && (piece & ~host) == 0;

    // in the order itertools.product gives: the last part changing fastest
    private static IEnumerable<List<FormKey>> Product(List<List<FormKey>> parts)
    {
        var at = new int[parts.Count];
        while (true)
        {
            yield return [.. parts.Select((p, i) => p[at[i]])];
            var i = parts.Count - 1;
            while (i >= 0 && ++at[i] == parts[i].Count)
            {
                at[i--] = 0;
            }
            if (i < 0)
            {
                yield break;
            }
        }
    }
}
