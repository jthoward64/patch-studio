// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.NpcAppearance.Import;

/// <summary>An imported face left out, or taken with less than the tool gave.</summary>
/// <param name="Npc">The NPC given the face.</param>
/// <param name="EditorId">Its Editor ID, when the load order has it.</param>
/// <param name="Problem">What was wrong.</param>
/// <param name="Named">The plugins or mods the tool named for it.</param>
public sealed record NpcImportSkip(FormKey Npc, string? EditorId, NpcImportProblem Problem, string Named);
