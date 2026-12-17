// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract;

/// <summary>What an <see cref="IValueTrait"/> takes, and so how its value is typed.</summary>
public enum TraitValueKind
{
    /// <summary>A <see cref="NumberValue"/>.</summary>
    Number,

    /// <summary>A <see cref="TextValue"/>.</summary>
    Text,
}
