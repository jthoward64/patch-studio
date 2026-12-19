// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Projects;

/// <summary>The face chosen for one NPC; choosing one for a templated NPC gives it its own face in place of its template's.</summary>
/// <param name="Plugin">The plugin whose version gives the face.</param>
/// <param name="FaceGenMod">The mod whose FaceGen goes with it; null for whichever goes with the plugin as found.</param>
public sealed record NpcFaceChoice(ModKey Plugin, string? FaceGenMod = null)
{
    /// <summary>Another NPC whose face, as <see cref="Plugin"/> has it, the NPC takes; null for the NPC's own.</summary>
    public FormKey? Donor { get; init; }

    /// <summary>Whether the face's race is taken, whatever its mod's settings say; null to follow them.</summary>
    public bool? TakesRace { get; init; }

    /// <summary>The NPC whose version gives the face.</summary>
    public FormKey FaceOf(FormKey npc) => Donor ?? npc;
}
