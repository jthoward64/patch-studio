// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;

namespace PatchStudio.Core.Assets.Swf;

/// <summary>What a path is filled or stroked with.</summary>
public closed record SwfPaint;

public sealed record SolidPaint(SwfColor Color) : SwfPaint;

/// <summary>
/// A gradient across Flash's gradient square, from -16384 to 16384 each way, placed in pixels by <paramref name="Transform"/>: with
/// <paramref name="Radial"/> from the square's centre out, otherwise from its left edge to its right.
/// </summary>
public sealed record GradientPaint(bool Radial, IReadOnlyList<SwfGradientStop> Stops, Matrix3x2 Transform) : SwfPaint;

/// <summary>A bitmap placed by <paramref name="Transform"/> from its pixels, with a colour transform still to apply to them.</summary>
public sealed record BitmapPaint(SwfBitmap Bitmap, Matrix3x2 Transform, bool Repeat, bool Smooth, SwfColorTransform Tint) : SwfPaint;
