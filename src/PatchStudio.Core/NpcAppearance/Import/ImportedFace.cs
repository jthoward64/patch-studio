// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.NpcAppearance.Import;

/// <summary>A face another tool chose for an NPC, as its file names it.</summary>
/// <param name="Npc">The NPC given the face.</param>
/// <param name="Donor">Another NPC whose face it takes; null for its own.</param>
/// <param name="Plugins">The plugins that may give the face, the one to take first; empty to find it by <paramref name="Mods"/>.</param>
/// <param name="Mods">The mods the face comes from, latest first: the mod of the plugin taken when no plugin is named, and the mod whose FaceGen goes with it.</param>
/// <param name="DefaultPlugin">The plugin the tool takes the rest of the NPC from, when it chooses one.</param>
public sealed record ImportedFace(FormKey Npc, FormKey? Donor, IReadOnlyList<ModKey> Plugins, IReadOnlyList<string> Mods, ModKey? DefaultPlugin = null)
{
    /// <summary>The NPC whose face it is.</summary>
    public FormKey Face => Donor ?? Npc;
}
