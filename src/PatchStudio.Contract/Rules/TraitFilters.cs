// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;

namespace PatchStudio.Contract.Rules;

/// <summary>A numeric field lies in a range, bounds included; a record without the field never does.</summary>
/// <param name="Field">The field.</param>
/// <param name="Min">The lowest value; null for no lower bound.</param>
/// <param name="Max">The highest value; null for no upper bound.</param>
public sealed record InRange(RecordField Field, double? Min, double? Max) : RuleFilter
{
    /// <inheritdoc/>
    public override RecordMatch Compile(IModlistContext modlist) =>
        record => record.Field(Field) is { } value && (Min is null || value >= Min) && (Max is null || value <= Max);

    internal override int Cost() => FilterCost.Lookup;
}

/// <summary>A trait of the record has a value; a record without the trait never does.</summary>
/// <param name="Trait">The trait.</param>
/// <param name="Value">Its value, as <see cref="IRecordContext.Trait"/> gives it.</param>
public sealed record TraitIs(RecordTrait Trait, string Value) : RuleFilter
{
    /// <inheritdoc/>
    public override RecordMatch Compile(IModlistContext modlist) => record => record.Trait(Trait) == Value;

    internal override int Cost() => FilterCost.Derived;
}

/// <summary>The record takes a biped slot; a record without slots never does.</summary>
/// <param name="Slot">The slot's number, 30 to 61.</param>
public sealed record HasBipedSlot(int Slot) : RuleFilter
{
    /// <inheritdoc/>
    public override RecordMatch Compile(IModlistContext modlist) => record => record.BipedSlots?.Contains(Slot) == true;

    internal override int Cost() => FilterCost.Lookup;
}
