// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.NpcAppearance;

/// <summary>An NPC whose face more than one plugin gives.</summary>
/// <param name="Npc">The NPC.</param>
/// <param name="EditorId">Its winning version's editor ID.</param>
/// <param name="Options">Its faces in load order: the first plugin's, then each override changing a default field; the winner's is the last of them only when the winner changes the face.</param>
/// <param name="Winner">The plugin winning the record.</param>
/// <param name="WinningFaceGenMod">The mod whose FaceGen the game uses for it; null when none ships any.</param>
/// <param name="FaceGenMismatch">Whether the winning FaceGen comes from another mod than the winning plugin: a flag, not proof, since FaceGen packs are made for this.</param>
/// <param name="Template">The NPC or leveled list its winning version takes its face from; null when it has its own.</param>
public sealed record NpcOptions(FormKey Npc, string? EditorId, IReadOnlyList<NpcOption> Options, ModKey Winner, string? WinningFaceGenMod, bool FaceGenMismatch, FormKey? Template)
{
    /// <summary>Its in-game name as the load order leaves it, when it has one.</summary>
    public string? Name { get; init; }
}
