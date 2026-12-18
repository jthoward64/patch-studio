// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.NpcAppearance;

/// <summary>What building an NPC Appearance layer gave.</summary>
/// <param name="Step">What the layer is to take; until it does, its files count as not built.</param>
/// <param name="Files">How many files were built into the mod.</param>
/// <param name="Problems">What the layer's log names.</param>
public sealed record NpcFaceBuilt(GeneratedStep Step, int Files, IReadOnlyList<Problem> Problems);
