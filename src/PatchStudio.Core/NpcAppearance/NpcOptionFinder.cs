// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Games;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Records;

namespace PatchStudio.Core.NpcAppearance;

/// <summary>The NPCs of a modlist whose face more than one plugin gives, and the faces each can take.</summary>
public static class NpcOptionFinder
{
    public static IReadOnlyList<NpcOptions> Find(RecordResolver records)
    {
        var data = records.Data;
        var appearance = KnownGames.For(data.Source.Release).NpcAppearance;
        var editorIds = records.Catalog(records.Kind("Npc")).Records.ToDictionary(r => r.FormKey, r => r.EditorId);
        var layers = data.LoadOrder.Plugins.Where(p => p.File is not null).ToDictionary(p => p.ModKey, p => p.File!.Value.Layer);
        string Mod(ModKey plugin) => layers.GetValueOrDefault(plugin)?.Name ?? plugin.FileName;
        bool Removable(ModKey plugin) => layers.GetValueOrDefault(plugin)?.Kind == DataLayerKind.Mod;
        return
        [
            .. NpcVersions.Read(records, appearance).AsParallel().AsOrdered()
                .Select(n => Options(n.Key, editorIds.GetValueOrDefault(n.Key), n.Value, appearance, data, Mod, Removable)),
        ];
    }

    private static NpcOptions Options(
        FormKey npc, string? editorId, IReadOnlyList<NpcVersion> versions, INpcAppearance appearance, GameData data, Func<ModKey, string> mod, Func<ModKey, bool> removable)
    {
        var faces = versions.Where(v => v.Face is not null).ToList();
        var faceMods = faces.Select(v => mod(v.Plugin)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var faceGen = data.Providers(appearance.FaceGenFiles(npc)[0]).Select(f => f.Installed.Layer.Name).ToList();
        var options = new List<NpcOption>();
        foreach (var version in faces)
        {
            var own = mod(version.Plugin);
            var (source, from) = faceGen.Contains(own, StringComparer.OrdinalIgnoreCase) ? (FaceGenSource.Own, own)
                : faceGen.LastOrDefault(m => !faceMods.Contains(m)) is { } pack ? (FaceGenSource.Pack, pack)
                : (FaceGenSource.None, null);
            var sameAs = options.FirstOrDefault(o => Same(appearance, faces[options.IndexOf(o)].Face!, version.Face!));
            var without = versions.LastOrDefault(v => !string.Equals(mod(v.Plugin), own, StringComparison.OrdinalIgnoreCase))?.Race;
            var willBe = removable(version.Plugin) && string.Equals(mod(version.Race.ModKey), own, StringComparison.OrdinalIgnoreCase) && without is { } race && race != version.Race
                ? race : (FormKey?)null;
            options.Add(new NpcOption(version.Plugin, own, source, from, sameAs?.SameAs ?? sameAs?.Plugin, version.Changes, version.Race, willBe));
        }

        var winner = versions[^1];
        var winningFace = options.LastOrDefault(o => o.Plugin == winner.Plugin) ?? options[0];
        var winningFaceMods = options.Where(o => (o.SameAs ?? o.Plugin) == (winningFace.SameAs ?? winningFace.Plugin)).Select(o => o.Mod).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var winningFaceGen = faceGen.LastOrDefault();
        return new NpcOptions(npc, editorId, options, winner.Plugin, winningFaceGen, winningFaceGen is not null && !winningFaceMods.Contains(winningFaceGen), winner.Template);
    }

    private static bool Same(INpcAppearance appearance, IMajorRecordGetter first, IMajorRecordGetter second)
    {
        var differing = FieldCopy.Differing(first, second).ToHashSet(StringComparer.Ordinal);
        return !appearance.Fields.Any(f => f.On && f.Differs(differing, first, second));
    }
}
