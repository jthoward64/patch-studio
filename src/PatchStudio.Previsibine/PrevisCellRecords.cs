// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Previsibine;

/// <summary>What a built cell's record has to say; PCMB and VISI are the writer's to date.</summary>
/// <param name="FormId">The cell.</param>
/// <param name="Combined">XCRI: its combined meshes in order; null when they are kept.</param>
/// <param name="Apart">References left out of its combined meshes.</param>
/// <param name="Physics">XPRI: what its tome culls one by one; null when its tome is kept.</param>
/// <param name="InTomeOf">RVIS: the centre of its exterior cluster.</param>
public sealed record PrevisCellRecords(uint FormId, IReadOnlyList<PrevisMesh>? Combined, IReadOnlyList<PrevisApart> Apart, IReadOnlyList<uint>? Physics, uint? InTomeOf);
