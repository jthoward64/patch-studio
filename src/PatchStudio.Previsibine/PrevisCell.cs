// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Previsibine;

/// <summary>A cell, to build or only to read for the tome of a cluster it is in or beside.</summary>
/// <param name="FormId">Its form id.</param>
/// <param name="Plugin">File name of the plugin its form id belongs to.</param>
/// <param name="Exterior">Where it is; null for an interior.</param>
/// <param name="Markers">Room and portal markers of an interior.</param>
/// <param name="Refs">Its placed references.</param>
/// <param name="Physics">Its XPRI as the load order has it.</param>
/// <param name="Combined">Its XCRI keys as the load order has it.</param>
/// <param name="Precombine">Whether its combined meshes are built again; a tome it had no longer fits them.</param>
/// <param name="Previs">Whether its tome is built again: an exterior's is its cluster's.</param>
public sealed record PrevisCell(
    uint FormId, string Plugin, PrevisExterior? Exterior, IReadOnlyList<PrevisMarker> Markers, IReadOnlyList<PrevisRef> Refs,
    IReadOnlyList<uint> Physics, IReadOnlyList<uint> Combined, bool Precombine, bool Previs);
