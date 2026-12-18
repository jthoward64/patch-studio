// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Games;

namespace PatchStudio.Core.Tests.Games;

/// <summary>Checks one game's NPC appearance table against an NPC read from a plugin.</summary>
internal static class NpcAppearanceChecks
{
    /// <summary>Each field that fails to read or copy: a default one must differ from a blank NPC, and copying it must make it agree while the other defaults still differ; any other must copy into agreement, carrying what it holds.</summary>
    public static IEnumerable<string> FieldFailures(INpcAppearance appearance, IMajorRecordGetter source, Func<IMajorRecord> blank)
    {
        foreach (var field in appearance.Fields)
        {
            var target = blank();
            if (field.On && !field.Differs(target, source))
            {
                yield return $"{field.Name}: reads the same as a blank NPC";
                continue;
            }
            if (Record.Exception(() => field.CopyIn(target, source)) is { } failed)
            {
                yield return $"{field.Name}: {failed.GetBaseException().Message}";
                continue;
            }
            if (field.Differs(target, source))
            {
                yield return $"{field.Name}: differs after copying";
            }
            foreach (var other in appearance.Fields.Where(o => field.On && o.On && o != field && !o.Differs(target, source)))
            {
                yield return $"{field.Name}: copied {other.Name} too";
            }
        }
    }

    /// <summary>Every record merging would reach from the NPC through its default linked fields.</summary>
    public static IReadOnlyList<IMajorRecordGetter> Walk(INpcAppearance appearance, IMajorRecordGetter npc, IReadOnlyDictionary<FormKey, IMajorRecordGetter> records)
    {
        var seen = new HashSet<FormKey>();
        var reached = new List<IMajorRecordGetter>();
        var next = new Queue<FormKey>(appearance.Fields.Where(f => f.On).SelectMany(f => f.Targets(npc)));
        while (next.TryDequeue(out var key))
        {
            if (!seen.Add(key))
            {
                continue;
            }
            var record = records[key];
            reached.Add(record);
            foreach (var link in appearance.Links(record))
            {
                next.Enqueue(link);
            }
        }
        return reached;
    }
}
