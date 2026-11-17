// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;

namespace PatchStudio.Core.Assets.Swf;

/// <summary>A line to <paramref name="To"/>, or with <paramref name="Control"/> a quadratic curve to it.</summary>
public readonly record struct SwfSegment(Vector2? Control, Vector2 To);
