// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.NpcAppearance;

/// <summary>A plugin's version of an NPC with a face of its own, which another NPC can take.</summary>
/// <param name="Npc">The NPC.</param>
/// <param name="Plugin">The plugin with the version.</param>
/// <param name="Mod">The mod installing the plugin.</param>
/// <param name="EditorId">Its Editor ID as the version has it.</param>
/// <param name="Name">Its name as the version has it.</param>
/// <param name="Race">Its race.</param>
/// <param name="Disabled">Whether its mod is disabled, so the face is merged.</param>
/// <param name="FaceGen">Where the FaceGen going with it comes from.</param>
/// <param name="FaceGenMod">The mod whose FaceGen goes with it; null with <see cref="FaceGenSource.None"/>.</param>
public sealed record NpcDonor(FormKey Npc, ModKey Plugin, string Mod, string? EditorId, string? Name, FormKey Race, bool Disabled, FaceGenSource FaceGen, string? FaceGenMod)
{
    /// <summary>The face as an option of the NPC taking it.</summary>
    public NpcOption Option => new(Plugin, Mod, FaceGen, FaceGenMod, null, [], Race, null) { Disabled = Disabled };
}
