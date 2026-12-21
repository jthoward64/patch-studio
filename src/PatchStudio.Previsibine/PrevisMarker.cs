// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;

namespace PatchStudio.Previsibine;

/// <summary>A room or portal marker of an interior.</summary>
/// <param name="FormId">Its form id.</param>
/// <param name="Portal">Whether it is a portal, else a room.</param>
/// <param name="Master">Bit 0 of the third byte of its XRMR.</param>
/// <param name="Position">Its position.</param>
/// <param name="Rotation">As the record stores it, in radians.</param>
/// <param name="Scale">Its scale.</param>
/// <param name="HalfExtents">Half its size along each of its axes.</param>
/// <param name="Linked">Its XLRM rooms.</param>
public sealed record PrevisMarker(
    uint FormId, bool Portal, bool Master, Vector3 Position, Vector3 Rotation, float Scale, Vector3 HalfExtents, IReadOnlyList<uint> Linked);
