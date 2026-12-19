// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.NpcAppearance;

/// <summary>A face an NPC can take: a plugin's version of it and the FaceGen that goes with it.</summary>
/// <param name="Plugin">The plugin whose version gives the face.</param>
/// <param name="Mod">The mod installing the plugin; the game's own data folder by its folder name.</param>
/// <param name="FaceGen">Where its FaceGen comes from.</param>
/// <param name="FaceGenMod">The mod whose FaceGen goes with it; null with <see cref="FaceGenSource.None"/>.</param>
/// <param name="SameAs">An earlier option whose default fields are all the same as this one's; null when none is.</param>
/// <param name="Changes">The default fields its version changes from the first plugin's, by Mutagen's names; none for the first.</param>
/// <param name="Race">Its version's race.</param>
/// <param name="WillBeRace">With the face mod merged: the race the NPC has without the mod, when the option's mod can be turned off, its race is one only that mod adds and it differs; null otherwise.</param>
public sealed record NpcOption(ModKey Plugin, string Mod, FaceGenSource FaceGen, string? FaceGenMod, ModKey? SameAs, IReadOnlyList<string> Changes, FormKey Race, FormKey? WillBeRace)
{
    /// <summary>Whether its mod is disabled in the modlist, so its plugin never loads and the face is always merged.</summary>
    public bool Disabled { get; init; }

    /// <summary>Whether it changes more than head parts and tints, as a face mod does rather than a fix; the first plugin's always does.</summary>
    public bool ChangesFace { get; init; } = true;
}
