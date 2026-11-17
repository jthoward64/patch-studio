// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Assets.Swf;

/// <summary>Flash's colour transform: each channel times its multiplier over 256, plus its offset, clamped.</summary>
public readonly record struct SwfColorTransform(int RedMultiply, int GreenMultiply, int BlueMultiply, int AlphaMultiply, int RedAdd, int GreenAdd, int BlueAdd, int AlphaAdd)
{
    public static SwfColorTransform Identity { get; } = new(256, 256, 256, 256, 0, 0, 0, 0);

    public bool IsIdentity => this == Identity;

    /// <summary>Every colour replaced by <paramref name="rgb"/>, alpha kept, as setting ActionScript's <c>ColorTransform.rgb</c> does.</summary>
    public static SwfColorTransform Rgb(int rgb) => new(0, 0, 0, 256, (rgb >> 16) & 0xFF, (rgb >> 8) & 0xFF, rgb & 0xFF, 0);

    /// <summary>Every colour multiplied by <paramref name="rgb"/>, each channel over 255, as FallUI tints its icons.</summary>
    public static SwfColorTransform Multiply(int rgb) =>
        new(((rgb >> 16) & 0xFF) * 256 / 255, ((rgb >> 8) & 0xFF) * 256 / 255, (rgb & 0xFF) * 256 / 255, 256, 0, 0, 0, 0);

    public SwfColor Apply(SwfColor color) => new(
        Channel(color.R, RedMultiply, RedAdd),
        Channel(color.G, GreenMultiply, GreenAdd),
        Channel(color.B, BlueMultiply, BlueAdd),
        Channel(color.A, AlphaMultiply, AlphaAdd));

    /// <summary>This transform, then <paramref name="outer"/>.</summary>
    public SwfColorTransform Then(SwfColorTransform outer) => new(
        RedMultiply * outer.RedMultiply / 256,
        GreenMultiply * outer.GreenMultiply / 256,
        BlueMultiply * outer.BlueMultiply / 256,
        AlphaMultiply * outer.AlphaMultiply / 256,
        (RedAdd * outer.RedMultiply / 256) + outer.RedAdd,
        (GreenAdd * outer.GreenMultiply / 256) + outer.GreenAdd,
        (BlueAdd * outer.BlueMultiply / 256) + outer.BlueAdd,
        (AlphaAdd * outer.AlphaMultiply / 256) + outer.AlphaAdd);

    private static byte Channel(byte value, int multiply, int add) => (byte)Math.Clamp((value * multiply / 256) + add, 0, 255);
}
