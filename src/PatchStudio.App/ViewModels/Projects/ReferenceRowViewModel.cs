// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Records;

namespace PatchStudio.ViewModels.Projects;

/// <summary>A placed reference of a base object shown in the References panel.</summary>
/// <param name="Reference">The reference as the load order leaves it.</param>
/// <param name="Base">The base object's name or editor ID.</param>
/// <param name="Cell">The cell's editor ID, or its FormKey.</param>
/// <param name="RuntimeBase">The base a runtime framework swaps it to in game, by name or editor ID, or how many it may have when the game rolls for it; empty
/// when none does.</param>
/// <param name="PossibleBases">Each base it may have in game, a line each with its rule's chance; null when the game rolls for none.</param>
/// <param name="Precombined">Whether its cell's precombined meshes may hide changes to how it looks.</param>
internal sealed record ReferenceRowViewModel(
    IndexedReference Reference, string Base, string Cell, string RuntimeBase = "", string? PossibleBases = null, bool Precombined = false)
{
    public string FormKey => Reference.Reference.ToString();

    public string Plugin => Reference.Overrides[^1].FileName;
}
