// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Resources;

/// <summary>A change as the user reads it.</summary>
internal static class ChangeText
{
    /// <param name="change">The change.</param>
    /// <param name="formName">A form's name or editor ID.</param>
    public static string Of(Change change, Func<FormKey, string> formName)
    {
        string Form(FormKey? form) => form is { } key ? formName(key) : Strings.EditLinkNone;
        string Keyword(KeywordRef keyword) => keyword switch
        {
            KeywordForm form => formName(form.FormKey),
            RuntimeKeyword created => created.EditorId,
            _ => throw new System.Diagnostics.UnreachableException(),
        };
        string Property(ObjectModProperty property) =>
            Formats.Format(Formats.ChangeProperty, property.Name, RecordLabels.PropertyFunction(property.Function), RecordLabels.PropertyValue(property, formName));
        return change switch
        {
            AddKeyword add => Formats.Format(Formats.ChangeAddKeyword, Keyword(add.Keyword)),
            RemoveKeyword remove => Formats.Format(Formats.ChangeRemoveKeyword, Keyword(remove.Keyword)),
            AddObjectModProperty add => Formats.Format(Formats.ChangeAddProperty, Property(add.Property)),
            RemoveObjectModProperty remove => Formats.Format(Formats.ChangeRemoveProperty, Property(remove.Property)),
            SetName set => Formats.Format(Formats.ChangeSetName, set.Name),
            AddNameTag { Position: NameTagPosition.Prefix } tag => Formats.Format(Formats.ChangeAddPrefix, tag.Text),
            AddNameTag tag => Formats.Format(Formats.ChangeAddSuffix, tag.Text),
            AddBipedSlot add => Formats.Format(Formats.ChangeAddSlot, add.Slot),
            RemoveBipedSlot remove => Formats.Format(Formats.ChangeRemoveSlot, remove.Slot),
            SetLink set => Formats.Format(Formats.ChangeSet, RecordLabels.Link(set.Link), Form(set.Value)),
            SetField set => Formats.Format(Formats.ChangeSet, RecordLabels.Field(set.Field), Value(set.Field, set.Value)),
            AddToField add => Formats.Format(Formats.ChangeAddTo, RecordLabels.Field(add.Field), Value(add.Field, add.Amount)),
            MultiplyField multiply => Formats.Format(Formats.ChangeMultiply, RecordLabels.Field(multiply.Field), RecordLabels.Number(multiply.Factor)),
            SetRecordFlag set => Formats.Format(Formats.ChangeSet, RecordLabels.Flag(set.Flag), set.On ? Strings.ChangeOn : Strings.ChangeOff),
            AddEntry { List: RecordList.Factions } add => Formats.Format(Formats.ChangeAddEntryRank, RecordLabels.List(add.List), formName(add.Form), add.Rank),
            AddEntry add => Formats.Format(Formats.ChangeAddEntry, RecordLabels.List(add.List), formName(add.Form)),
            RemoveEntry remove => Formats.Format(Formats.ChangeRemoveEntry, RecordLabels.List(remove.List), formName(remove.Form)),
            FrameworkAction action => Formats.Format(Formats.ChangeFrameworkAction, action.Key, action.Value),
            AddAttachParentSlot add => Formats.Format(Formats.ChangeAddAttachSlot, formName(add.Slot)),
            RemoveAttachParentSlot remove => Formats.Format(Formats.ChangeRemoveAttachSlot, formName(remove.Slot)),
            DistributeItem { Level: > 1 } item => Formats.Format(Formats.ChangeDistributeItemLevel, item.Count, formName(item.Item), item.Level),
            DistributeItem item => Formats.Format(Formats.ChangeDistributeItem, item.Count, formName(item.Item)),
            AddToFormList { Pair: { } pair } add => Formats.Format(Formats.ChangeAddToFormListPair, formName(add.Item), formName(pair.Item), formName(pair.List)),
            AddToFormList add => Formats.Format(Formats.ChangeAddToFormList, formName(add.Item)),
            _ => throw new System.Diagnostics.UnreachableException(),
        };
    }

    // rotations are kept in radians and read in degrees
    private static string Value(RecordField field, double value) => field is RecordField.RotationX or RecordField.RotationY or RecordField.RotationZ
        ? Formats.Format(Formats.ChangeDegrees, RecordLabels.Number(value * 180 / Math.PI))
        : RecordLabels.Number(value);
}
