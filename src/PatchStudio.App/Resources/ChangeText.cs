// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Resources;

/// <summary>A change in words: what it changes and the value it gives.</summary>
/// <param name="What">What it changes, such as <c>Weight</c> or <c>Add keyword</c>.</param>
/// <param name="Value">The value, such as <c>40</c> or the keyword's name.</param>
/// <param name="Sets">Whether it reads as what is set to the value, rather than as an action on it.</param>
internal sealed record ChangeWords(string What, string Value, bool Sets);

/// <summary>A change as the user reads it.</summary>
internal static class ChangeText
{
    /// <summary>The change in one phrase, such as <c>Weight: 40</c> or <c>Add keyword Shiny</c>.</summary>
    /// <param name="change">The change.</param>
    /// <param name="formName">A form's name or editor ID.</param>
    /// <param name="traitName">A Trait's name from its qualified name; the qualified name when null.</param>
    public static string Of(Change change, Func<FormKey, string> formName, Func<string, string>? traitName = null) =>
        Words(change, formName, traitName) is var words && words.Sets
            ? Punctuation.Labeled(words.What, words.Value)
            : Formats.Format(Formats.ChangePhrase, words.What, words.Value);

    /// <summary>Every form the changes name, to look their names up at once.</summary>
    public static IReadOnlySet<FormKey> Forms(IEnumerable<Change> changes)
    {
        HashSet<FormKey> forms = [];
        foreach (var change in changes)
        {
            Words(change, form =>
            {
                forms.Add(form);
                return "";
            });
        }
        return forms;
    }

    /// <param name="change">The change.</param>
    /// <param name="formName">A form's name or editor ID.</param>
    /// <param name="traitName">A Trait's name from its qualified name; the qualified name when null.</param>
    public static ChangeWords Words(Change change, Func<FormKey, string> formName, Func<string, string>? traitName = null)
    {
        string Trait(string trait) => traitName?.Invoke(trait) ?? trait;
        string Form(FormKey? form) => form is { } key ? formName(key) : Strings.EditLinkNone;
        string Keyword(KeywordRef keyword) => keyword switch
        {
            KeywordForm form => formName(form.FormKey),
            RuntimeKeyword created => created.EditorId,
            _ => throw new System.Diagnostics.UnreachableException(),
        };
        string Property(ObjectModProperty property) =>
            Formats.Format(Formats.ChangeProperty, property.Name, RecordLabels.PropertyFunction(property.Function), RecordLabels.PropertyValue(property, formName));
        static ChangeWords Set(string what, string value) => new(what, value, true);
        static ChangeWords Act(string what, string value) => new(what, value, false);
        return change switch
        {
            AddKeyword add => Act(Strings.ChangeAddKeyword, Keyword(add.Keyword)),
            RemoveKeyword remove => Act(Strings.ChangeRemoveKeyword, Keyword(remove.Keyword)),
            AddObjectModProperty add => Act(Strings.ChangeAddProperty, Property(add.Property)),
            RemoveObjectModProperty remove => Act(Strings.ChangeRemoveProperty, Property(remove.Property)),
            SwapObjectModPropertyForm swap => Act(Strings.ChangeSwapPropertyForm, Formats.Format(Formats.ChangeSwapForm, formName(swap.From), formName(swap.To))),
            ReplaceLinks replace => Act(Strings.ChangeReplaceLinks, Formats.Format(Formats.ChangeSwapForm, formName(replace.From), formName(replace.To))),
            DropObjectModProperties drop => Act(Strings.ChangeDropProperties, drop.Name ?? formName(drop.Form!.Value)),
            SetName set => Set(Strings.EditName, set.Name),
            SetDescription set => Set(Strings.EditDescription, set.Text),
            SetText set => Set(RecordLabels.Text(set.Text, set.Index), set.Value),
            AddNameTag tag => Set(tag.Position == NameTagPosition.Prefix ? Strings.EditPrefix : Strings.EditSuffix, tag.Text),
            AddBipedSlot add => Act(Strings.ChangeAddSlot, add.Slot.ToString(System.Globalization.CultureInfo.CurrentCulture)),
            RemoveBipedSlot remove => Act(Strings.ChangeRemoveSlot, remove.Slot.ToString(System.Globalization.CultureInfo.CurrentCulture)),
            SetLink set => Set(RecordLabels.Link(set.Link), Form(set.Value)),
            SetField set => Set(RecordLabels.Field(set.Field), Value(set.Field, set.Value)),
            AddToField add => Set(RecordLabels.Field(add.Field), Formats.Format(Formats.ChangeAddTo, Value(add.Field, add.Amount))),
            MultiplyField multiply => Set(RecordLabels.Field(multiply.Field), Formats.Format(Formats.ChangeMultiply, RecordLabels.Number(multiply.Factor))),
            SetRecordFlag set => Set(RecordLabels.Flag(set.Flag), set.On ? Strings.ChangeOn : Strings.ChangeOff),
            AddEntry { List: RecordList.Factions } add => Set(Formats.Format(Formats.ChangeAddEntry, RecordLabels.List(add.List)), Formats.Format(Formats.ChangeEntryRank, formName(add.Form), add.Rank)),
            AddEntry add => Set(Formats.Format(Formats.ChangeAddEntry, RecordLabels.List(add.List)), formName(add.Form)),
            RemoveEntry remove => Set(Formats.Format(Formats.ChangeRemoveEntry, RecordLabels.List(remove.List)), formName(remove.Form)),
            FrameworkAction action => Set(action.Key, Formats.Format(Formats.ChangeNotSimulated, action.Value)),
            AddAttachParentSlot add => Act(Strings.ChangeAddAttachSlot, formName(add.Slot)),
            RemoveAttachParentSlot remove => Act(Strings.ChangeRemoveAttachSlot, formName(remove.Slot)),
            DistributeItem item => Act(item.Once ? Strings.ChangeGiveOnce : Strings.ChangeGive, Given(item, formName)),
            RemoveItem remove => Act(Strings.ChangeTakeOut, Taken(remove, formName(remove.Item))),
            ClearItems => Set(Strings.EditEntries, Strings.EditLinkNone),
            AddToFormList { Pair: { } pair } add => Act(Strings.ChangeAddToFormList, Formats.Format(Formats.ChangeFormListPair, formName(add.Item), formName(pair.Item), formName(pair.List))),
            AddToFormList add => Act(Strings.ChangeAddToFormList, formName(add.Item)),
            RemoveFromFormList remove => Act(Strings.ChangeTakeOut, formName(remove.Item)),
            RenameObjectTemplates rename => Set(Formats.Format(Formats.ChangeObjectTemplates, rename.From), rename.To),
            AddNamingRuleEntry { Keywords.Count: 0 } entry => Act(Strings.ChangeAddNamingEntry, Formats.Format(Formats.ChangeNamingEntryAll, entry.Text, entry.Set + 1)),
            AddNamingRuleEntry entry => Act(Strings.ChangeAddNamingEntry, Formats.Format(Formats.ChangeNamingEntry, entry.Text, Punctuation.List(entry.Keywords.Select(Keyword)), entry.Set + 1)),
            HasTrait has => Act(Strings.ChangeApplyTrait, TraitValues.Named(Trait(has.Trait), has.Value)),
            NotTrait not => Act(Strings.ChangeRemoveTrait, Trait(not.Trait)),
            CarryField carry => Act(Strings.ChangeCarryField, carry.Field),
            AddEffect add => Set(Formats.Format(add.First ? Formats.ChangeAddEffectFirst : Formats.ChangeAddEffectOf, formName(add.Effect)), EffectValues(add.Magnitude, add.Area, add.Duration)),
            RemoveEffect remove => Act(Strings.ChangeRemoveEffect, formName(remove.Effect)),
            ClearEffects => Act(Strings.ChangeClearEffects, Strings.ChangeAllEffects),
            SetIngredient set => Act(Strings.ChangeSetIngredient, Formats.Format(Formats.ChangeItemCount, set.Count, formName(set.Item))),
            RemoveIngredient remove => Act(Strings.ChangeRemoveIngredient, formName(remove.Item)),
            AddCondition add => Act(add.First ? Strings.ChangeAddConditionFirst : Strings.ChangeAddCondition, Condition(add.Condition, formName)),
            RemoveCondition remove => Act(Strings.ChangeRemoveCondition, Condition(remove.Condition, formName)),
            SetEffectValues set => Set(
                set.Effect is { } effect ? Formats.Format(Formats.ChangeEffectOf, formName(effect)) : Strings.ChangeFirstEffect,
                EffectValues(set.Magnitude, set.Area, set.Duration, set.MagnitudeFactor)),
            AddToEffectValues add => Set(Formats.Format(Formats.ChangeAddToEffect, formName(add.Effect)), EffectValues(add.Magnitude, add.Area, add.Duration)),
            SetStatRange { Range.Enabled: false } set => Set(RecordLabels.Stat(set.Stat), Strings.ChangeStatRangeOff),
            SetStatRange set => Set(
                RecordLabels.Stat(set.Stat),
                Formats.Format(Formats.ChangeStatRange, RecordLabels.Number(set.Range.Min), RecordLabels.Number(set.Range.Max), RecordLabels.Number(set.Range.Bias), RecordLabels.Number(set.Range.Mult))),
            _ => throw new System.Diagnostics.UnreachableException(),
        };
    }

    // as the game's condition functions read, such as GetGlobalValue(CCO_Option) == 1
    private static string Condition(RecordCondition condition, Func<FormKey, string> formName)
    {
        var compared = condition.Global is { } global ? formName(global) : RecordLabels.Number(condition.Value ?? 0);
        var text = $"{condition.Function}({(condition.Parameter is { } parameter ? formName(parameter) : "")}) {Comparison(condition.Operator)} {compared}";
        return condition.Or ? Formats.Format(Formats.ChangeConditionOr, text) : text;
    }

    private static string Comparison(string comparison) => comparison switch
    {
        "EqualTo" => "==",
        "NotEqualTo" => "!=",
        "GreaterThan" => ">",
        "GreaterThanOrEqualTo" => ">=",
        "LessThan" => "<",
        "LessThanOrEqualTo" => "<=",
        _ => comparison,
    };

    // the values given, such as magnitude 5, duration 60
    private static string EffectValues(float? magnitude, int? area, int? duration, float? factor = null) => Punctuation.List(new[]
    {
        magnitude is { } m ? Formats.Format(Formats.ChangeEffectMagnitude, RecordLabels.Number(m)) : null,
        area is { } a ? Formats.Format(Formats.ChangeEffectArea, RecordLabels.Number(a)) : null,
        duration is { } d ? Formats.Format(Formats.ChangeEffectDuration, RecordLabels.Number(d)) : null,
        factor is { } f ? Formats.Format(Formats.ChangeEffectFactor, RecordLabels.Number(f)) : null,
    }.OfType<string>());

    private static string Given(DistributeItem item, Func<FormKey, string> formName)
    {
        var given = item.Level > 1
            ? Formats.Format(Formats.ChangeItemCountLevel, item.Count, formName(item.Item), item.Level)
            : Formats.Format(Formats.ChangeItemCount, item.Count, formName(item.Item));
        return item.ChanceNone > 0 ? Formats.Format(Formats.ChangeItemChanceNone, given, item.ChanceNone) : given;
    }

    private static string Taken(RemoveItem remove, string item)
    {
        string[] bounds =
        [
            .. remove.First ? [Strings.ChangeFirstEntry] : Array.Empty<string>(),
            .. Bound(Strings.EditLevel, remove.MinLevel, remove.MaxLevel),
            .. Bound(Strings.EditCount, remove.MinCount, remove.MaxCount),
        ];
        return bounds.Length == 0 ? item : Punctuation.Qualified(item, Punctuation.List(bounds));
    }

    private static IEnumerable<string> Bound(string what, int? min, int? max)
    {
        static string Number(int value) => value.ToString(System.Globalization.CultureInfo.CurrentCulture);
        return (min, max) switch
        {
            ({ } low, { } high) when low == high => [Formats.Format(Formats.FilterLinksTo, what, Number(low))],
            ({ } low, { } high) => [Formats.Format(Formats.FilterFromTo, what, Number(low), Number(high))],
            ({ } low, null) => [Formats.Format(Formats.FilterAtLeast, what, Number(low))],
            (null, { } high) => [Formats.Format(Formats.FilterAtMost, what, Number(high))],
            _ => [],
        };
    }

    // rotations are kept in radians and read in degrees
    private static string Value(RecordField field, double value) => field is RecordField.RotationX or RecordField.RotationY or RecordField.RotationZ
        ? Formats.Format(Formats.ChangeDegrees, RecordLabels.Number(value * 180 / Math.PI))
        : RecordLabels.Number(value);
}
