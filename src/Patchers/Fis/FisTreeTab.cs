// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Fis;

/// <summary>A tab of the FIS picker.</summary>
/// <param name="Name">Shown in the picker.</param>
/// <param name="Category">The game's inventory category it stands for, as a FIS tab's <c>src</c> names it; null for none.</param>
/// <param name="Nodes">Its groups.</param>
internal sealed record FisTreeTab(string Name, string? Category, IReadOnlyList<FisTreeNode> Nodes);
