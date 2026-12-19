// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.NpcAppearance;
using PatchStudio.Core.Projects;

namespace PatchStudio.ViewModels.NpcAppearance;

/// <summary>What choosing faces does to a layer's choices.</summary>
internal static class NpcChoosing
{
    /// <returns>The choices with the NPC taking the option's face.</returns>
    public static NpcFaceChoices Choose(NpcFaceChoices faces, FormKey npc, NpcOption option) =>
        faces with { Chosen = new Dictionary<FormKey, NpcFaceChoice>(faces.Chosen) { [npc] = new(option.Plugin) } };

    /// <returns>The choices with the NPC taking another NPC's face as a plugin gives it, and its race when <paramref name="takesRace"/> says.</returns>
    public static NpcFaceChoices Borrow(NpcFaceChoices faces, FormKey npc, NpcDonor face, bool? takesRace) =>
        faces with { Chosen = new Dictionary<FormKey, NpcFaceChoice>(faces.Chosen) { [npc] = new(face.Plugin) { Donor = face.Npc, TakesRace = takesRace } } };

    /// <returns>The NPC's race as the load order leaves it.</returns>
    public static FormKey RaceOf(NpcOptions npc, ModlistNpcs npcs) =>
        npcs.Donor(npc.Npc, npc.Winner)?.Race ?? (npc.Options.LastOrDefault(o => o.Plugin == npc.Winner) ?? npc.Options[0]).Race;

    /// <returns>The choices with the NPC left as the load order has it.</returns>
    public static NpcFaceChoices Unchoose(NpcFaceChoices faces, FormKey npc)
    {
        var chosen = new Dictionary<FormKey, NpcFaceChoice>(faces.Chosen);
        chosen.Remove(npc);
        return faces with { Chosen = chosen };
    }

    /// <returns>For every NPC a mod gives a face, the latest of its plugins giving one; with <paramref name="fixes"/>, fixes to head parts and tints too.</returns>
    public static IReadOnlyDictionary<FormKey, NpcFaceChoice> ForAll(IEnumerable<NpcOptions> npcs, string mod, bool fixes) =>
        npcs.Select(n => (n.Npc, Option: n.Options.LastOrDefault(o => string.Equals(o.Mod, mod, StringComparison.OrdinalIgnoreCase) && (fixes || o.ChangesFace))))
            .Where(n => n.Option is not null)
            .ToDictionary(n => n.Npc, n => new NpcFaceChoice(n.Option!.Plugin));

    /// <returns>How many NPCs of <paramref name="all"/> have another face chosen.</returns>
    public static int Others(NpcFaceChoices faces, IReadOnlyDictionary<FormKey, NpcFaceChoice> all) =>
        all.Count(c => faces.Chosen.TryGetValue(c.Key, out var before) && before != c.Value);

    /// <returns>The choices with <paramref name="all"/> taken: in place of other choices, or only where none is.</returns>
    public static NpcFaceChoices Take(NpcFaceChoices faces, IReadOnlyDictionary<FormKey, NpcFaceChoice> all, bool replacing)
    {
        var chosen = new Dictionary<FormKey, NpcFaceChoice>(faces.Chosen);
        foreach (var (npc, choice) in all)
        {
            if (replacing || !chosen.ContainsKey(npc))
            {
                chosen[npc] = choice;
            }
        }
        return faces with { Chosen = chosen };
    }
}
