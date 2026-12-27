// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;

namespace PatchStudio.Tests.NpcAppearance;

internal static class FacedNpcs
{
    /// <summary>Adds NPCs two mods give different faces.</summary>
    public static (FormKey Lydia, FormKey Faendal) Npcs(SkyrimMo2 game)
    {
        var race = game.Master.Races.AddNew("NordRace");
        Npc Person(string editorId)
        {
            var npc = game.Master.Npcs.AddNew(editorId);
            npc.Race.SetTo(race);
            npc.Height = 1f;
            return npc;
        }
        var (lydia, faendal, camilla) = (Person("Lydia"), Person("Faendal"), Person("Camilla"));
        var faceA = game.Mod("FaceA");
        faceA.Npcs.GetOrAddAsOverride(lydia).Height = 1.05f;
        faceA.Npcs.GetOrAddAsOverride(faendal).Height = 1.1f;
        game.Files("FaceA", FaceGen(lydia.FormKey), "lydia");
        game.Mod("FaceB").Npcs.GetOrAddAsOverride(lydia).Height = 0.95f;
        var fixes = game.Mod("Fixes");
        fixes.Npcs.GetOrAddAsOverride(camilla).HeadParts.Add(fixes.HeadParts.AddNew("CamillaEyes"));
        return (lydia.FormKey, faendal.FormKey);
    }

    public static string FaceGen(FormKey npc) => $"meshes/actors/character/facegendata/facegeom/Skyrim.esm/{npc.ID:X8}.nif";
}
