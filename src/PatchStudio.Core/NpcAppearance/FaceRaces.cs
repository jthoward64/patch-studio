// SPDX-FileCopyrightText: 2022 focustense
// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only
// Ported from https://github.com/focustense/easymod 7a6eda3e4b03cdaa5017de78fa87344ef7a03fec: Focus.Apps.EasyNpc/Build/Pipeline/RecordImporter.cs

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Games;
using PatchStudio.Core.Import;

namespace PatchStudio.Core.NpcAppearance;

internal static class FaceRaces
{
    /// <summary>The Edits that let the face mod's head parts and skin be worn by the NPC's race.</summary>
    /// <param name="walk">What the face mod gives.</param>
    /// <param name="target">The record an Edit goes on for each of the mod's: its merged copy, or itself when the mod stays a master.</param>
    /// <param name="appearance">The game's appearance table.</param>
    /// <param name="reader">Reads the game's records.</param>
    /// <param name="headParts">The NPC's head parts, when the face gives them.</param>
    /// <param name="skin">The NPC's skin, when the face gives it.</param>
    /// <param name="race">The race the NPC will be.</param>
    /// <param name="faceRace">The race of the face's NPC.</param>
    public static IEnumerable<Edit> Of(
        FaceWalk walk, Func<FormKey, FormKey> target, INpcAppearance appearance, IRecordReader reader, IEnumerable<FormKey> headParts, FormKey? skin, FormKey race, FormKey faceRace)
    {
        if (race.IsNull)
        {
            yield break;
        }
        foreach (var part in headParts)
        {
            if (walk.Versions.GetValueOrDefault(part) is { } headPart && appearance.RaceList(headPart) is { } list
                && walk.Versions.GetValueOrDefault(list) is { } races && !appearance.Links(races).Contains(race))
            {
                yield return new Edit(target(list), new AddToFormList(race));
            }
        }
        if (race == faceRace || skin is not { } armor || walk.Versions.GetValueOrDefault(armor) is not { } worn)
        {
            yield break;
        }
        foreach (var addon in reader.Entries(worn, RecordList.ArmorAddons) ?? new HashSet<FormKey>())
        {
            if (walk.Versions.GetValueOrDefault(addon) is { } version && reader.Races(version) is var on && on.Contains(faceRace) && !on.Contains(race))
            {
                yield return new Edit(target(addon), new AddEntry(RecordList.Races, race));
            }
        }
    }
}
