// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;

namespace PatchStudio.Previsibine;

/// <summary>A base object's OBND.</summary>
public sealed record PrevisBounds(Vector3 Min, Vector3 Max);
