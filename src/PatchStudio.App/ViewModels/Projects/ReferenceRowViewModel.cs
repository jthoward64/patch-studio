// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Records;

namespace PatchStudio.ViewModels.Projects;

/// <summary>A placed reference of a base object shown in the References panel.</summary>
/// <param name="Reference">The reference as the load order leaves it.</param>
/// <param name="Base">The base object's name or editor ID.</param>
/// <param name="Cell">The cell's editor ID, or its FormKey.</param>
/// <param name="RuntimeBase">The base a runtime framework swaps it to in game, by name or editor ID; empty when none does.</param>
internal sealed record ReferenceRowViewModel(IndexedReference Reference, string Base, string Cell, string RuntimeBase = "")
{
    public string FormKey => Reference.Reference.ToString();

    public string Plugin => Reference.Overrides[^1].FileName;
}
