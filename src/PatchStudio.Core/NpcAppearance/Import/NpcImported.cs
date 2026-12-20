// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Projects;

namespace PatchStudio.Core.NpcAppearance.Import;

/// <summary>What a tool's face choices come to in the modlist.</summary>
/// <param name="Tool">The tool that chose them.</param>
/// <param name="Choices">The faces taken, as an NPC Appearance layer gives them.</param>
/// <param name="Problems">Faces left out, or taken with less than the tool gave.</param>
/// <param name="OtherDefaults">NPCs the tool takes the rest of from a plugin other than the load order's winner, which an NPC Appearance layer leaves to the load order.</param>
public sealed record NpcImported(NpcChoiceTool Tool, NpcFaceChoices Choices, IReadOnlyList<NpcImportSkip> Problems, int OtherDefaults);
