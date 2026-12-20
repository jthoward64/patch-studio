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
    private sealed record Face(ModKey Winner, FormKey Race, MaleFemaleGender Sex, IReadOnlyList<FormKey?> HeadParts);

    /// <returns>By NPC; an NPC taking its face from a template, or with no FaceGen mesh, is left out.</returns>
    public static FaceGenReading Of(GameData data, CancellationToken cancel = default)
    {
        ArgumentNullException.ThrowIfNull(data);
        var appearance = KnownGames.For(data.Source.Release).NpcAppearance;
        var reader = new PluginReader(data);
        var unreadable = new HashSet<ModKey>();
        var opened = new List<IModDisposeGetter>();
        foreach (var plugin in data.LoadOrder.Active)
        {
            if (Untrusted.Run(() => reader.Open(plugin.ModKey)).TryGet(out var mod, out _))
            {
                opened.Add(mod);
            }
            else
            {
                unreadable.Add(plugin.ModKey);
            }
        }
        try
        {
            var (npcType, partType, raceType) = appearance.FaceGetters;
            var npcs = Winning(opened, npcType, unreadable, (n, plugin) => appearance.FaceTemplate(n) is null ? new Face(plugin, appearance.Race(n), appearance.Sex(n), appearance.HeadParts(n)) : null);
            var parts = Winning(opened, partType, unreadable, (p, _) => appearance.FacePart(p));
            var races = Winning(opened, raceType, unreadable, (r, _) => (Male: appearance.RaceHeadParts(r, MaleFemaleGender.Male), Female: appearance.RaceHeadParts(r, MaleFemaleGender.Female)));
            var slots = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var part in parts.Values.Where(p => p.EditorId is { Length: > 0 } && p.Slot is not null))
            {
                slots.TryAdd(part.EditorId!, part.Slot!);
            }
            return new(
                [
                    .. npcs.Where(n => n.Value is not null).AsParallel().WithCancellation(cancel)
                        .Select(n => Check(data, appearance, n.Key, n.Value!, parts, races, slots))
                        .OfType<FaceGenMismatch>()
                        .OrderBy(m => m.Npc.ToString(), StringComparer.Ordinal),
                ],
                [.. data.LoadOrder.Active.Select(p => p.ModKey).Where(unreadable.Contains)]);
        }
        finally
        {
            foreach (var mod in opened)
            {
                mod.Dispose();
            }
        }
    }

    // a plugin whose records of the type do not read is left out, so a lower plugin's version wins
    private static Dictionary<FormKey, T> Winning<T>(List<IModDisposeGetter> mods, Type getter, HashSet<ModKey> unreadable, Func<IMajorRecordGetter, ModKey, T> read)
    {
        var winning = new Dictionary<FormKey, T>();
        for (var i = mods.Count - 1; i >= 0; i--)
        {
            var mod = mods[i];
            if (!Untrusted.Run(() => mod.EnumerateMajorRecords(getter, throwIfUnknown: false).Where(r => !winning.ContainsKey(r.FormKey)).Select(r => (r.FormKey, read(r, mod.ModKey))).ToList())
                .TryGet(out var records, out _))
            {
                unreadable.Add(mod.ModKey);
                continue;
            }
            foreach (var (key, value) in records)
            {
                winning.TryAdd(key, value);
            }
        }
        return winning;
    }

    private static FaceGenMismatch? Check(
        GameData data, INpcAppearance appearance, FormKey key, Face face, Dictionary<FormKey, FacePart> parts,
        Dictionary<FormKey, (IReadOnlyList<FormKey> Male, IReadOnlyList<FormKey> Female)> races, Dictionary<string, string> slots)
    {
        if (data.Providers(appearance.FaceGenFiles(key)[0]) is not [.., var mesh])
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
            return new(key, face.Winner, mod, [], [], 0, Unreadable: true);
        }
        var raceDefaults = races.TryGetValue(face.Race, out var race) ? face.Sex == MaleFemaleGender.Female ? race.Female : race.Male : [];
        var (missing, unresolved, nulls) = FaceGenShapes.Of(
            face.HeadParts, raceDefaults, k => parts.GetValueOrDefault(k), shapes.Select(s => s.Name.Trim()).ToHashSet(StringComparer.OrdinalIgnoreCase),
            id => slots.GetValueOrDefault(id));
        return missing.Count > 0 || unresolved.Count > 0 || nulls > 0 ? new(key, face.Winner, mod, missing, unresolved, nulls) : null;
    }
}
