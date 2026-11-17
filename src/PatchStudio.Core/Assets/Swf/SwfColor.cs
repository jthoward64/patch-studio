// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Assets.Swf;

/// <summary>A colour, not premultiplied.</summary>
public readonly record struct SwfColor(byte R, byte G, byte B, byte A);
