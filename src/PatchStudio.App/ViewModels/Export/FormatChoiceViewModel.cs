// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Export;

/// <summary>The format one kind of Edit is written in, or that it is not exported.</summary>
/// <param name="choice">The kind and the formats that can write it.</param>
/// <param name="choose">Records the writer ID chosen, null for none.</param>
internal sealed class FormatChoiceViewModel(FormatChoice choice, Action<EditType, string?> choose) : ReactiveObject
{
    public string Label { get; } = Formats.Format(Formats.ExportChoice, KindName(choice.Type.Kind), choice.Type.RecordType, choice.Count);

    public IReadOnlyList<FormatOption> Options { get; } =
        [new(null, Strings.ExportNotExported), .. choice.Writers.Select(w => new FormatOption(w.Info.Id, WriterText.Name(w.Info), w.Info.Description))];

    public FormatOption Selected
    {
        get => field ??= Options.First(o => o.Writer == choice.Chosen?.Info.Id);
        set
        {
            if (value is not null && value != Selected)
            {
                this.RaiseAndSetIfChanged(ref field, value);
                choose(choice.Type, value.Writer);
            }
        }
    }

    private static string KindName(string kind) => kind switch
    {
        nameof(AddKeyword) => Strings.ExportKindAddKeyword,
        nameof(RemoveKeyword) => Strings.ExportKindRemoveKeyword,
        EditType.Name => Strings.ExportKindName,
        nameof(SetField) => Strings.ExportKindSetField,
        nameof(SetLink) => Strings.ExportKindSetLink,
        nameof(SetRecordFlag) => Strings.ExportKindSetRecordFlag,
        nameof(AddAttachParentSlot) => Strings.ExportKindAddAttachParentSlot,
        nameof(RemoveAttachParentSlot) => Strings.ExportKindRemoveAttachParentSlot,
        nameof(AddObjectModProperty) => Strings.ExportKindAddObjectModProperty,
        nameof(RemoveObjectModProperty) => Strings.ExportKindRemoveObjectModProperty,
        nameof(SwapObjectModPropertyForm) => Strings.ExportKindSwapObjectModPropertyForm,
        nameof(ReplaceLinks) => Strings.ExportKindReplaceLinks,
        nameof(DropObjectModProperties) => Strings.ExportKindDropObjectModProperties,
        nameof(AddEffect) => Strings.ExportKindAddEffect,
        nameof(RemoveEffect) => Strings.ExportKindRemoveEffect,
        nameof(SetIngredient) => Strings.ExportKindSetIngredient,
        nameof(RemoveIngredient) => Strings.ExportKindRemoveIngredient,
        nameof(AddCondition) => Strings.ExportKindAddCondition,
        nameof(RemoveCondition) => Strings.ExportKindRemoveCondition,
        nameof(ClearEffects) => Strings.ExportKindClearEffects,
        nameof(SetEffectValues) => Strings.ExportKindSetEffectValues,
        nameof(AddToEffectValues) => Strings.ExportKindAddToEffectValues,
        nameof(AddEntry) => Strings.ExportKindAddEntry,
        nameof(RemoveEntry) => Strings.ExportKindRemoveEntry,
        nameof(DistributeItem) => Strings.ExportKindDistributeItem,
        nameof(RemoveItem) => Strings.ExportKindRemoveItem,
        nameof(ClearItems) => Strings.ExportKindClearItems,
        nameof(AddToFormList) => Strings.ExportKindAddToFormList,
        nameof(RemoveFromFormList) => Strings.ExportKindRemoveFromFormList,
        nameof(AddBipedSlot) => Strings.ExportKindAddBipedSlot,
        nameof(RemoveBipedSlot) => Strings.ExportKindRemoveBipedSlot,
        _ => kind,
    };
}
