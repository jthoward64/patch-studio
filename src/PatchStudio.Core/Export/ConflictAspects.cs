// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Core.Export;

/// <summary>One thing an Edit changes, compared between what the project means and what the game has.</summary>
public abstract record ConflictAspect
{
    // a property is one aspect whatever its value, so a framework changing the value shows against the project's
    internal static ConflictAspect? Of(Edit edit) => ChangeParts.Of(edit.Change) switch
    {
        { Kind: ChangePartKind.Keyword, Key: KeywordRef keyword } => new KeywordAspect(keyword),
        { Kind: ChangePartKind.Name } => new NameAspect(),
        { Kind: ChangePartKind.Description } => new DescriptionAspect(),
        { Kind: ChangePartKind.Field, Key: RecordField field } => new FieldAspect(field),
        { Kind: ChangePartKind.Link, Key: RecordLink link } => new LinkAspect(link),
        { Kind: ChangePartKind.Flag, Key: RecordFlagKind flag } => new FlagAspect(flag),
        { Kind: ChangePartKind.AttachParentSlot, Key: FormKey slot } => new AttachParentSlotAspect(slot),
        { Kind: ChangePartKind.ObjectModProperty, Key: ObjectModProperty property } => new ObjectModPropertyAspect(property.Name),
        { Kind: ChangePartKind.ObjectModProperty, Key: DropObjectModProperties { Name: { } name } } => new ObjectModPropertyAspect(name),
        { Kind: ChangePartKind.Entry, Key: (RecordList list, FormKey form) } => new EntryAspect(list, form),
        { Kind: ChangePartKind.BipedSlot, Key: int slot } => new SlotAspect(slot),
        _ => null,
    };

    internal abstract object? In(EffectiveContext record);

    internal abstract bool Touches(Edit edit);
}

public sealed record KeywordAspect(KeywordRef Keyword) : ConflictAspect
{
    internal override object? In(EffectiveContext record) => record.KeywordRefs.Contains(Keyword);

    internal override bool Touches(Edit edit) => edit.Change switch
    {
        AddKeyword add => add.Keyword == Keyword,
        RemoveKeyword remove => remove.Keyword == Keyword,
        DropObjectModProperties drop => drop.DropsKeyword(Keyword),
        _ => false,
    };
}

public sealed record NameAspect : ConflictAspect
{
    internal override object? In(EffectiveContext record) => record.Name;

    internal override bool Touches(Edit edit) => edit.Change is SetName or AddNameTag;
}

public sealed record DescriptionAspect : ConflictAspect
{
    internal override object? In(EffectiveContext record) => record.Trait(RecordTrait.Description);

    internal override bool Touches(Edit edit) => edit.Change is SetDescription;
}

public sealed record FieldAspect(RecordField Field) : ConflictAspect
{
    internal override object? In(EffectiveContext record) => record.ChangedFields.TryGetValue(Field, out var value) ? value : null;

    internal override bool Touches(Edit edit) => edit.Change switch
    {
        SetField set => set.Field == Field,
        AddToField add => add.Field == Field,
        MultiplyField multiply => multiply.Field == Field,
        _ => false,
    };
}

public sealed record LinkAspect(RecordLink Link) : ConflictAspect
{
    internal override object? In(EffectiveContext record) => record.ChangedLinks.TryGetValue(Link, out var value) ? value : null;

    internal override bool Touches(Edit edit) => edit.Change is SetLink set && set.Link == Link;
}

public sealed record FlagAspect(RecordFlagKind Flag) : ConflictAspect
{
    internal override object? In(EffectiveContext record) => record.ChangedFlags.TryGetValue(Flag, out var on) ? on : null;

    internal override bool Touches(Edit edit) => edit.Change is SetRecordFlag set && set.Flag == Flag;
}

public sealed record EntryAspect(RecordList List, FormKey Form) : ConflictAspect
{
    internal override object? In(EffectiveContext record) => record.ChangedLists.Contains(List) ? record.Entries(List)!.Contains(Form) : null;

    internal override bool Touches(Edit edit) => edit.Change is AddEntry add ? add.List == List && add.Form == Form : edit.Change is RemoveEntry remove && remove.List == List && remove.Form == Form;
}

public sealed record AttachParentSlotAspect(FormKey Slot) : ConflictAspect
{
    internal override object? In(EffectiveContext record) => record.AttachParentSlots?.Contains(Slot);

    internal override bool Touches(Edit edit) => (edit.Change is AddAttachParentSlot add && add.Slot == Slot) || (edit.Change is RemoveAttachParentSlot remove && remove.Slot == Slot);
}

public sealed record ObjectModPropertyAspect(string Name) : ConflictAspect
{
    internal override object? In(EffectiveContext record) =>
        record.ObjectModProperties is { } properties ? string.Join(';', Applying(properties.Where(p => p.Name == Name))) : null;

    // a set repeating the one before it changes nothing
    private static IEnumerable<ObjectModProperty> Applying(IEnumerable<ObjectModProperty> properties)
    {
        ObjectModProperty? before = null;
        foreach (var property in properties)
        {
            if (property.Function != ObjectModFunction.Set || property != before)
            {
                yield return property;
            }
            before = property;
        }
    }

    internal override bool Touches(Edit edit) =>
        edit.Change switch
        {
            AddObjectModProperty add => add.Property.Name == Name,
            RemoveObjectModProperty remove => remove.Property.Name == Name,
            // a drop by form may take off a property of this name
            DropObjectModProperties drop => drop.Name is null || drop.Name == Name,
            _ => false,
        };
}

public sealed record SlotAspect(int Slot) : ConflictAspect
{
    internal override object? In(EffectiveContext record) => record.BipedSlots?.Contains(Slot);

    internal override bool Touches(Edit edit) => edit.Change switch
    {
        AddBipedSlot add => add.Slot == Slot,
        RemoveBipedSlot remove => remove.Slot == Slot,
        _ => false,
    };
}
