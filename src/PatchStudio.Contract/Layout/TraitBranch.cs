// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.Layout;

/// <summary>One branch of a <see cref="TraitChoice"/>.</summary>
/// <param name="Name">Shown in the dropdown; unique within the choice.</param>
/// <param name="Content">What it shows when chosen.</param>
/// <param name="Icon">Shown beside the name.</param>
public sealed record TraitBranch(string Name, TraitNode Content, PreviewIcon? Icon = null);
