// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;

namespace PatchStudio.Previsibine;

/// <summary>Where a static collection has one of its parts, as the record stores it.</summary>
/// <param name="Position">Its position.</param>
/// <param name="Rotation">In radians.</param>
/// <param name="Scale">Its scale.</param>
public sealed record PrevisPlacement(Vector3 Position, Vector3 Rotation, float Scale);
