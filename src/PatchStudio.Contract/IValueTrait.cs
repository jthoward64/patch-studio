// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;

namespace PatchStudio.Contract;

/// <summary>A Trait set to a number or text rather than only on or off.</summary>
/// <remarks>The host expands the Trait <see cref="SetTo"/> gives; without a value it makes no Edits.</remarks>
public interface IValueTrait : ITrait
{
    /// <summary>What it takes.</summary>
    TraitValueKind Kind { get; }

    /// <summary>The value the record holds; null for none.</summary>
    /// <param name="record">The record with the project's Edits applied.</param>
    TraitValue? Held(IRecordContext record);

    /// <summary>The Trait set to a value, its <see cref="ITrait.Info"/> the same and present on a record holding that value; null for a value it does not take.</summary>
    /// <param name="value">The value.</param>
    ITrait? SetTo(TraitValue value);

    IEnumerable<Edit> ITrait.Expand(IRecordContext record) => [];

    bool ITrait.IsPresent(IRecordContext record) => Held(record) is not null;
}
