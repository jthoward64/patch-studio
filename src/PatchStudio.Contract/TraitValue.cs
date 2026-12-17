// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract;

/// <summary>What an <see cref="IValueTrait"/> is set to.</summary>
public closed record TraitValue
{
    /// <summary>A number.</summary>
    /// <param name="value">The number.</param>
    public static TraitValue Of(double value) => new NumberValue(value);

    /// <summary>A text.</summary>
    /// <param name="value">The text.</param>
    public static TraitValue Of(string value) => new TextValue(value);
}

/// <param name="Value">The number.</param>
public sealed record NumberValue(double Value) : TraitValue;

/// <param name="Value">The text.</param>
public sealed record TextValue(string Value) : TraitValue;
