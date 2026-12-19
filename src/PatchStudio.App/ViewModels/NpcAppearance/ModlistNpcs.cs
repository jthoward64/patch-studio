// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.NpcAppearance;
using PatchStudio.Core.Records;

namespace PatchStudio.ViewModels.NpcAppearance;

/// <summary>A modlist's NPCs and their faces, as read once for the NPC Appearance workspace.</summary>
/// <param name="Npcs">The NPCs and their faces.</param>
/// <param name="Kind">The NPC record type.</param>
/// <param name="Records">The NPCs' records as the load order leaves them.</param>
/// <param name="FormName">The names of the races and templates they name.</param>
/// <param name="Fields">The fields a face mod can give in the game.</param>
/// <param name="Donors">Every NPC version with a face of its own, which another NPC can take.</param>
internal sealed record ModlistNpcs(
    IReadOnlyList<NpcOptions> Npcs, RecordKind Kind, IReadOnlyDictionary<FormKey, RecordSummary> Records, Func<FormKey, string> FormName, IReadOnlyList<FaceField> Fields,
    IReadOnlyList<NpcDonor> Donors)
{
    private readonly Lazy<Dictionary<(FormKey, ModKey), NpcDonor>> _donor = new(() => Donors.ToDictionary(d => (d.Npc, d.Plugin)));

    /// <returns>A plugin's version of an NPC as a donor; null when it has no face of its own there.</returns>
    public NpcDonor? Donor(FormKey npc, ModKey plugin) => _donor.Value.GetValueOrDefault((npc, plugin));

    /// <returns>The NPC's name, else its Editor ID, as the load order or else a donor version has it.</returns>
    public string NameOf(FormKey npc) =>
        Records.GetValueOrDefault(npc) is { } record ? record.Name ?? record.EditorId ?? npc.ToString()
        : Donors.FirstOrDefault(d => d.Npc == npc) is { } donor ? donor.Name ?? donor.EditorId ?? npc.ToString()
        : npc.ToString();
}
