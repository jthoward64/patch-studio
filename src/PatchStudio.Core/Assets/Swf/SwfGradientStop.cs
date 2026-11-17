// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Assets.Swf;

/// <summary>A colour at an offset from 0 to 1 along a gradient.</summary>
public readonly record struct SwfGradientStop(float Offset, SwfColor Color);
