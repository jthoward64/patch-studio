// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;

namespace PatchStudio.Core.Patching;

/// <param name="Group">The group, as <see cref="SessionTrait.Group"/> gives it.</param>
/// <param name="Name">Its full name.</param>
public sealed record TraitGroup(string Group, string Name);

/// <summary>The installed patchers' Traits taken a group at a time, such as every SAKR keyword.</summary>
public static class TraitGroups
{
    /// <returns>The groups with a Trait that applies to any of the records, in order of group; a Trait that throws is left out.</returns>
    public static IReadOnlyList<TraitGroup> On(PatcherSessions sessions, IReadOnlyList<IRecordContext> records) =>
        [.. sessions.Traits.GroupBy(t => t.Group)
            .AsParallel()
            .Where(g => g.Any(t => records.Any(r => Untrusted.Holds(static (t, r) => t.AppliesTo(r), t.Trait, r))))
            .Select(g => new TraitGroup(g.Key, g.First().GroupName))
            .OrderBy(g => g.Group, StringComparer.OrdinalIgnoreCase)];

    /// <returns>Those of the records a Trait of the group applies to that have it applied or have what it gives; a Trait that throws counts as absent.</returns>
    /// <param name="sessions">The installed patchers.</param>
    /// <param name="replay">The project's applied Traits.</param>
    /// <param name="effective">The records as runtime frameworks and the project's Edits leave them.</param>
    /// <param name="group">The group.</param>
    public static IReadOnlySet<FormKey> Having(PatcherSessions sessions, ReplayResult replay, IReadOnlyList<IRecordContext> effective, string group)
    {
        List<SessionTrait> traits = [.. sessions.Traits.Where(t => t.Group == group)];
        return effective.AsParallel().Where(r => traits.Any(t => Has(t, r))).Select(r => r.FormKey).ToHashSet();

        bool Has(SessionTrait trait, IRecordContext record) =>
            Untrusted.Holds(static (t, r) => t.AppliesTo(r), trait.Trait, record)
            && ((replay.Traits.TryGetValue(record.FormKey, out var on) && on.ContainsKey(trait.QualifiedName))
                || Untrusted.Holds(static (t, r) => t.IsPresent(r), trait.Trait, record));
    }
}
