// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.Layout;

/// <summary>One branch of a <see cref="TraitChoice"/>.</summary>
/// <param name="Name">Shown in the dropdown; unique within the choice.</param>
/// <param name="Content">What it shows when chosen.</param>
/// <param name="Icon">Shown beside the name.</param>
/// <param name="Default">
/// A Trait applied when the branch is chosen, and whenever nothing more specific under it is set; a branch with one
/// needs no content.
/// </param>
public sealed record TraitBranch(string Name, TraitNode Content, PreviewIcon? Icon = null, string? Default = null);
