// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Tests.Support.Fakes;

/// <summary>A Trait setting an armor's weight to a number no less than 0, or its name to a text.</summary>
public sealed class FakeValueTrait(string name, TraitValueKind kind = TraitValueKind.Number) : IValueTrait
{
    public TraitInfo Info { get; } = new(name, name);

    public TraitValueKind Kind => kind;

    public bool AppliesTo(IRecordContext record) => record.RecordType == "Armor";

    public TraitValue? Held(IRecordContext record) =>
        kind == TraitValueKind.Text ? record.Name is { } text ? TraitValue.Of(text) : null
        : record.Field(RecordField.Weight) is { } weight and not 0 ? TraitValue.Of(weight) : null;

    public ITrait? SetTo(TraitValue value) => (kind, value) switch
    {
        (TraitValueKind.Number, NumberValue { Value: >= 0 } number) => Set(new SetField(RecordField.Weight, number.Value), value),
        (TraitValueKind.Text, TextValue text) => Set(new SetName(text.Value), value),
        _ => null,
    };

    private FakeTrait Set(Change change, TraitValue value) => new(Info.Name, r => [new Edit(r.FormKey, change)], present: r => Held(r) == value, applies: AppliesTo);
}
