// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Core.Assets;
using PatchStudio.Core.Games;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Reading;

namespace PatchStudio.Core.NpcAppearance;

/// <summary>The NPCs whose winning FaceGen mesh lacks a head part their winning record gives them.</summary>
internal static class FaceGenScan
{
    /// <returns>By NPC; an NPC taking its face from a template, or with no FaceGen mesh, is left out.</returns>
    public static IReadOnlyList<FaceGenMismatch> Of(GameData data, CancellationToken cancel = default)
    {
        ArgumentNullException.ThrowIfNull(data);
        var appearance = KnownGames.For(data.Source.Release).NpcAppearance;
        var reader = new PluginReader(data);
        var opened = data.LoadOrder.Active.Select(p => reader.Open(p.ModKey)).ToList();
        try
        {
            var (npcType, partType, raceType) = appearance.FaceGetters;
            var npcs = Winning(opened, npcType);
            var parts = Winning(opened, partType).ToDictionary(p => p.Key, p => appearance.FacePart(p.Value.Record));
            var races = Winning(opened, raceType);
            var slots = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var part in parts.Values.Where(p => p.EditorId is { Length: > 0 } && p.Slot is not null))
            {
                slots.TryAdd(part.EditorId!, part.Slot!);
            }
            return
            [
                .. npcs.AsParallel().WithCancellation(cancel)
                    .Select(n => Check(data, appearance, n.Key, n.Value.Record, n.Value.Plugin, parts, races, slots))
                    .OfType<FaceGenMismatch>()
                    .OrderBy(m => m.Npc.ToString(), StringComparer.Ordinal),
            ];
        }
        finally
        {
            foreach (var mod in opened)
            {
                mod.Dispose();
            }
        }
    }

    private static Dictionary<FormKey, (IMajorRecordGetter Record, ModKey Plugin)> Winning(List<IModDisposeGetter> mods, Type getter)
    {
        var winning = new Dictionary<FormKey, (IMajorRecordGetter, ModKey)>();
        for (var i = mods.Count - 1; i >= 0; i--)
        {
            foreach (var record in mods[i].EnumerateMajorRecords(getter, throwIfUnknown: false))
            {
                winning.TryAdd(record.FormKey, (record, mods[i].ModKey));
            }
        }
        return winning;
    }

    private static FaceGenMismatch? Check(
        GameData data, INpcAppearance appearance, FormKey key, IMajorRecordGetter npc, ModKey winner, Dictionary<FormKey, FacePart> parts,
        Dictionary<FormKey, (IMajorRecordGetter Record, ModKey Plugin)> races, Dictionary<string, string> slots)
    {
        if (appearance.FaceTemplate(npc) is not null || data.Providers(appearance.FaceGenFiles(key)[0]) is not [.., var mesh])
        {
            return null;
        }
        var mod = mesh.Installed.Layer.Name;
        if (!Untrusted.Run(() =>
            {
                using var stream = data.OpenRead(mesh);
                return NifShapes.Read(stream);
            }).TryGet(out var shapes, out _))
        {
            return new(key, winner, mod, [], [], 0, Unreadable: true);
        }
        var raceDefaults = races.TryGetValue(appearance.Race(npc), out var race) ? appearance.RaceHeadParts(race.Record, appearance.Sex(npc)) : [];
        var (missing, unresolved, nulls) = FaceGenShapes.Of(
            appearance.HeadParts(npc), raceDefaults, k => parts.GetValueOrDefault(k), shapes.Select(s => s.Name.Trim()).ToHashSet(StringComparer.OrdinalIgnoreCase),
            id => slots.GetValueOrDefault(id));
        return missing.Count > 0 || unresolved.Count > 0 || nulls > 0 ? new(key, winner, mod, missing, unresolved, nulls) : null;
    }
}
