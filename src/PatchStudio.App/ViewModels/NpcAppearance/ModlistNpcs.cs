// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.NpcAppearance;
using PatchStudio.Core.Records;

namespace PatchStudio.ViewModels.NpcAppearance;

/// <summary>A modlist's NPCs with more than one face, as read once for the NPC Appearance workspace.</summary>
/// <param name="Npcs">The NPCs and their faces.</param>
/// <param name="Kind">The NPC record type.</param>
/// <param name="Records">The NPCs' records as the load order leaves them.</param>
/// <param name="FormName">The names of the races and templates they name.</param>
/// <param name="Fields">The fields a face mod can give in the game.</param>
internal sealed record ModlistNpcs(
    IReadOnlyList<NpcOptions> Npcs, RecordKind Kind, IReadOnlyDictionary<FormKey, RecordSummary> Records, Func<FormKey, string> FormName, IReadOnlyList<FaceField> Fields);
