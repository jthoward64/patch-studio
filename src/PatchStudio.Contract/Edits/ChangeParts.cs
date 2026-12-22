// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.Edits;

/// <summary>The part of a record a change decides, which the last change to it decides alone.</summary>
public static class ChangeParts
{
    // an NPC's level, its multiple of the player's and the flag telling which are one number in game
    private static readonly ChangePart NpcLevel = new(ChangePartKind.Field, RecordField.Level);

    /// <returns>The part; null for a change that adds alongside others, such as an item given out, or one whose effect follows the changes before it, such as one to a magic item's effects.</returns>
    public static ChangePart? Of(Change change) => change switch
    {
        AddKeyword add => new(ChangePartKind.Keyword, add.Keyword),
        RemoveKeyword remove => new(ChangePartKind.Keyword, remove.Keyword),
        SetName or AddNameTag => new(ChangePartKind.Name, null),
        SetDescription => new(ChangePartKind.Description, null),
        SetText set => new(ChangePartKind.Text, (set.Text, set.Index)),
        SetField { Field: RecordField.LevelMult } or AddToField { Field: RecordField.LevelMult } or MultiplyField { Field: RecordField.LevelMult }
            or SetRecordFlag { Flag: RecordFlagKind.PcLevelMult } => NpcLevel,
        SetField set => new(ChangePartKind.Field, set.Field),
        AddToField add => new(ChangePartKind.Field, add.Field),
        MultiplyField multiply => new(ChangePartKind.Field, multiply.Field),
        SetLink set => new(ChangePartKind.Link, set.Link),
        SetRecordFlag set => new(ChangePartKind.Flag, set.Flag),
        AddEntry add => new(ChangePartKind.Entry, (add.List, add.Form)),
        RemoveEntry remove => new(ChangePartKind.Entry, (remove.List, remove.Form)),
        AddAttachParentSlot add => new(ChangePartKind.AttachParentSlot, add.Slot),
        RemoveAttachParentSlot remove => new(ChangePartKind.AttachParentSlot, remove.Slot),
        AddObjectModProperty add => new(ChangePartKind.ObjectModProperty, add.Property),
        RemoveObjectModProperty remove => new(ChangePartKind.ObjectModProperty, remove.Property),
        SwapObjectModPropertyForm swap => new(ChangePartKind.ObjectModProperty, swap.From),
        DropObjectModProperties drop => new(ChangePartKind.ObjectModProperty, drop),
        AddBipedSlot add => new(ChangePartKind.BipedSlot, add.Slot),
        RemoveBipedSlot remove => new(ChangePartKind.BipedSlot, remove.Slot),
        HasTrait has => new(ChangePartKind.Trait, has.Trait),
        NotTrait not => new(ChangePartKind.Trait, not.Trait),
        RenameObjectTemplates rename => new(ChangePartKind.ObjectTemplateName, rename.From),
        ReplaceLinks replace => new(ChangePartKind.LinksTo, replace.From),
        SetIngredient set => new(ChangePartKind.Ingredient, set.Item),
        RemoveIngredient remove => new(ChangePartKind.Ingredient, remove.Item),
        CarryField carry => new(ChangePartKind.CarriedField, carry.Field),
        SetStatRange set => new(ChangePartKind.StatRange, set.Stat),
        DistributeItem or RemoveItem or ClearItems or AddToFormList or RemoveFromFormList or FrameworkAction or AddEffect or RemoveEffect or ClearEffects or SetEffectValues or AddToEffectValues
            or AddNamingRuleEntry or AddCondition or RemoveCondition => null,
    };

    /// <summary>Whether the change decides the part.</summary>
    public static bool Decides(Change change, ChangePart part) => Of(change) == part;
}
