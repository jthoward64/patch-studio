// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Assets.Swf;

/// <summary>
/// Contours in pixels, filled by <paramref name="Paint"/>, or stroked with it when <paramref name="StrokeWidth"/> is set. Fills use the
/// even-odd rule unless <paramref name="NonZero"/>, which only DefineShape4 can ask for.
/// </summary>
public sealed record SwfPath(IReadOnlyList<SwfContour> Contours, SwfPaint Paint, float? StrokeWidth = null, bool NonZero = false);
