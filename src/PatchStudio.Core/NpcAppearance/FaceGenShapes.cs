// SPDX-FileCopyrightText: 2026 Piranha91
// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-or-later
// Ported from https://github.com/Piranha91/NPC-Plugin-Chooser-2 49b6a9d2ce38482647a71622c66c237d9f77ca16: BackEnd/FaceGenConsistencyAnalyzer.cs

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;

namespace PatchStudio.Core.NpcAppearance;

/// <summary>Whether a FaceGen mesh has a shape for every head part an NPC takes, as the game matches them.</summary>
internal static class FaceGenShapes
{
    private sealed record Expected(FormKey Key, string EditorId, string Slot, bool FromRace, FormKey? Ancestor, string? Model);

    /// <param name="own">The NPC's head parts in order; null for an empty link.</param>
    /// <param name="raceDefaults">Its race's default head parts for its sex.</param>
    /// <param name="part">A head part as the load order gives it; null when no active plugin does.</param>
    /// <param name="baked">The mesh's shape names, case ignored.</param>
    /// <param name="slotOf">The slot type of the head part an editor ID names; null for none.</param>
    public static (IReadOnlyList<MissingFacePart> Missing, IReadOnlyList<FormKey> Unresolved, int NullLinks) Of(
        IReadOnlyList<FormKey?> own, IReadOnlyList<FormKey> raceDefaults, Func<FormKey, FacePart?> part, IReadOnlySet<string> baked, Func<string, string?> slotOf)
    {
        ArgumentNullException.ThrowIfNull(own);
        ArgumentNullException.ThrowIfNull(raceDefaults);
        ArgumentNullException.ThrowIfNull(part);
        ArgumentNullException.ThrowIfNull(baked);
        ArgumentNullException.ThrowIfNull(slotOf);
        var named = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var expected = new List<Expected>();
        var unresolved = new List<FormKey>();
        var visited = new HashSet<FormKey>();
        var singular = new HashSet<string>(StringComparer.Ordinal);
        var nulls = 0;

        // a surplus part leaves its slot to the first listed, its shape neither expected nor an orphan
        void Walk(FormKey? link, bool fromRace, FormKey? ancestor, bool surplus)
        {
            if (link is not { } key)
            {
                nulls += surplus ? 0 : 1;
                return;
            }
            if (!visited.Add(key))
            {
                return;
            }
            if (part(key) is not { } found)
            {
                unresolved.Add(key);
                return;
            }
            if (found.EditorId is { Length: > 0 } id)
            {
                named.Add(id);
            }
            var dropped = surplus || (ancestor is not null && found.Singular && found.Slot is { } slot && singular.Contains(slot));
            if (!dropped && found.Modeled && found.EditorId is { Length: > 0 } editorId)
            {
                expected.Add(new(key, editorId, found.Slot ?? "", fromRace, ancestor, found.Model));
            }
            foreach (var extra in found.Extras)
            {
                Walk(extra, fromRace, ancestor ?? key, surplus);
            }
        }

        var slots = new HashSet<string>(StringComparer.Ordinal);
        foreach (var link in own)
        {
            if (link is null)
            {
                nulls++;
                continue;
            }
            var peek = part(link.Value);
            if (peek?.Slot is { } slot)
            {
                slots.Add(slot);
            }
            Walk(link, false, null, peek is { Singular: true, Slot: { } taken } && !singular.Add(taken));
        }
        // an unresolved part's slot is unknown, so the race would seem to fill it twice
        if (unresolved.Count == 0)
        {
            foreach (var key in raceDefaults.Where(k => part(k)?.Slot is not { } slot || !slots.Contains(slot)))
            {
                Walk(key, true, null, false);
            }
        }

        var orphans = baked.Where(b => !named.Contains(b) && !Generic(b)).ToList();
        List<MissingFacePart> missing =
        [
            .. expected.Where(e => !baked.Contains(e.EditorId) && !Present(e, orphans.Count > 0, expected, baked))
                .Select(e => new MissingFacePart(e.EditorId, e.Slot, e.FromRace, [.. orphans.Where(o => e.Slot.Length > 0 && slotOf(o) == e.Slot)])),
        ];
        return (missing, unresolved, nulls);
    }

    // an Extra Part stands in by presence: any orphan shape, a baked sibling, or its baked ancestor sharing its mesh
    private static bool Present(Expected extra, bool anyOrphans, List<Expected> expected, IReadOnlySet<string> baked) =>
        extra.Ancestor is { } ancestor && (anyOrphans || expected.Any(o => baked.Contains(o.EditorId)
            && ((o.Ancestor == ancestor && o.Key != extra.Key) || (o.Ancestor is null && o.Key == ancestor && SameMesh(o.Model, extra.Model)))));

    private static bool SameMesh(string? first, string? second) =>
        first is { Length: > 0 } && second is not null && string.Equals(first.Replace('/', '\\'), second.Replace('/', '\\'), StringComparison.OrdinalIgnoreCase);

    private static bool Generic(string shape) =>
        shape.Contains("NPC Head", StringComparison.OrdinalIgnoreCase) || shape.StartsWith("BSFaceGen", StringComparison.OrdinalIgnoreCase)
        || shape.StartsWith("FaceGen", StringComparison.OrdinalIgnoreCase);
}
