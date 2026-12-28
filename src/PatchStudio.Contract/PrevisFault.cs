// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Contract;

/// <summary>A fault in a Fallout 4 cell's precombined meshes as the load order leaves them.</summary>
/// <param name="Cell">The cell.</param>
/// <param name="Kind">What is wrong.</param>
/// <param name="Blamed">The plugin whose record or files cause it.</param>
/// <param name="Subject">The reference, base object or landscape it is about; null when it is about the cell.</param>
/// <param name="Mesh">The precombined mesh it is about, relative to the data folder; null when none.</param>
/// <param name="Count">How many references it is about, for <see cref="PrevisFaultKind.Uncombined"/>; otherwise 0.</param>
public sealed record PrevisFault(FormKey Cell, PrevisFaultKind Kind, ModKey Blamed, FormKey? Subject = null, string? Mesh = null, int Count = 0);
