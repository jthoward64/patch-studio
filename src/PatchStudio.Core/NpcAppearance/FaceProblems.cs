// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;

namespace PatchStudio.Core.NpcAppearance;

/// <summary>A face chosen from a plugin whose version of the NPC has the face the load order already gives it, so there is nothing to build.</summary>
public sealed record FaceAlreadyLoads(FormKey Npc, ModKey Plugin) : Problem;

/// <summary>A face chosen from a plugin that no longer has the NPC; the NPC is left as the load order leaves it.</summary>
public sealed record FaceChoiceGone(FormKey Npc, ModKey Plugin) : Problem;

/// <summary>A link from the face the walk cannot follow, its record in no plugin of the modlist; the NPC is left as the load order leaves it.</summary>
/// <param name="Npc">The NPC.</param>
/// <param name="Link">The record linked to.</param>
public sealed record FaceLinkMissing(FormKey Npc, FormKey Link) : Problem;

/// <summary>A race the face would give, which only its merged mod adds; the NPC keeps its race.</summary>
/// <param name="Npc">The NPC.</param>
/// <param name="Race">The face's race.</param>
/// <param name="Mod">The mod.</param>
public sealed record FaceRaceKept(FormKey Npc, FormKey Race, string Mod) : Problem;

/// <summary>A link of a merged record to one of its merged mod's records that is not merged, such as a race, left out so the mod's plugin can be
/// turned off.</summary>
/// <param name="Record">The record as the mod has it.</param>
/// <param name="Link">The record linked to.</param>
/// <param name="Mod">The mod.</param>
public sealed record FaceLinkCleared(FormKey Record, FormKey Link, string Mod) : Problem;

/// <summary>An NPC whose face has no FaceGen to go with it in the mod chosen for it, or none chosen, so the game draws its head from the record.</summary>
/// <param name="Npc">The NPC.</param>
/// <param name="Mod">The mod; null when no mod has its FaceGen.</param>
public sealed record FaceGenMissing(FormKey Npc, string? Mod) : Problem;
