// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Previsibine;

/// <summary>An exterior cell's LAND.</summary>
/// <param name="FormId">Its form id.</param>
/// <param name="Offset">Its VHGT height offset.</param>
/// <param name="Deltas">Its VHGT: 33 x 33 height deltas, x fastest.</param>
public sealed record PrevisLand(uint FormId, float Offset, IReadOnlyList<sbyte> Deltas);
