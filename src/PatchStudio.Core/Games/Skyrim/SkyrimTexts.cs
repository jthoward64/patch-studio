// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Core.Games.Skyrim;

/// <summary>The texts beyond name and description Skyrim shows for the records that keep them.</summary>
internal static class SkyrimTexts
{
    public static bool Has(IMajorRecordGetter record, RecordText text, int? index) => (record, text) switch
    {
        (IActivatorGetter or IFloraGetter, RecordText.ActivateText) or (INpcGetter, RecordText.ShortName) or (IWordOfPowerGetter, RecordText.WordTranslation)
            or (IRegionGetter { Map: not null }, RecordText.MapName) or (IBookGetter, RecordText.BookText) or (IDialogResponsesGetter, RecordText.Prompt)
            or (IPlacedObjectGetter { MapMarker: not null }, RecordText.MarkerName) or (IGameSettingStringGetter, RecordText.SettingText) => index is null,
        (IMessageGetter message, RecordText.ButtonText) => index is { } i && i >= 0 && i < message.MenuButtons.Count,
        (IPerkGetter perk, RecordText.ChoiceLabel) => index is { } i && Choices(perk).Any(c => c.Flags?.FragmentIndex == i),
        (IPerkGetter perk, RecordText.PerkText) => index is { } i && i >= 0 && i < TextEntries(perk).Count(),
        (IQuestGetter quest, RecordText.ObjectiveText) => index is { } i && quest.Objectives.Any(o => o.Index == i),
        (IDialogResponsesGetter info, RecordText.ResponseText) => index is { } i && info.Responses.Any(r => r.ResponseNumber == i),
        _ => false,
    };

    public static string? Of(IMajorRecordGetter record, RecordText text, int? index) => (record, text, index) switch
    {
        (IActivatorGetter r, RecordText.ActivateText, null) => r.ActivateTextOverride?.String,
        (IFloraGetter r, RecordText.ActivateText, null) => r.ActivateTextOverride?.String,
        (INpcGetter r, RecordText.ShortName, null) => r.ShortName?.String,
        (IWordOfPowerGetter r, RecordText.WordTranslation, null) => r.Translation?.String,
        (IRegionGetter r, RecordText.MapName, null) => r.Map?.Name?.String,
        (IBookGetter r, RecordText.BookText, null) => r.BookText.String,
        (IDialogResponsesGetter r, RecordText.Prompt, null) => r.Prompt?.String,
        (IPlacedObjectGetter r, RecordText.MarkerName, null) => r.MapMarker?.Name?.String,
        (IGameSettingStringGetter r, RecordText.SettingText, null) => r.Data?.String,
        (IMessageGetter r, RecordText.ButtonText, { } i) when i >= 0 && i < r.MenuButtons.Count => r.MenuButtons[i].Text?.String,
        (IPerkGetter r, RecordText.ChoiceLabel, { } i) => Choices(r).FirstOrDefault(c => c.Flags?.FragmentIndex == i)?.ButtonLabel?.String,
        (IPerkGetter r, RecordText.PerkText, { } i) => TextEntries(r).ElementAtOrDefault(i)?.Text.String,
        (IQuestGetter r, RecordText.ObjectiveText, { } i) => r.Objectives.FirstOrDefault(o => o.Index == i)?.DisplayText?.String,
        (IDialogResponsesGetter r, RecordText.ResponseText, { } i) => r.Responses.FirstOrDefault(x => x.ResponseNumber == i)?.Text.String,
        _ => null,
    };

    public static void Set(IMajorRecord record, RecordText text, int? index, string value)
    {
        switch (record, text)
        {
            case (IActivator r, RecordText.ActivateText):
                r.ActivateTextOverride = value;
                break;
            case (IFlora r, RecordText.ActivateText):
                r.ActivateTextOverride = value;
                break;
            case (INpc r, RecordText.ShortName):
                r.ShortName = value;
                break;
            case (IWordOfPower r, RecordText.WordTranslation):
                r.Translation = value;
                break;
            case (IRegion { Map: { } map }, RecordText.MapName):
                map.Name = value;
                break;
            case (IBook r, RecordText.BookText):
                r.BookText = value;
                break;
            case (IDialogResponses r, RecordText.Prompt):
                r.Prompt = value;
                break;
            case (IPlacedObject { MapMarker: { } marker }, RecordText.MarkerName):
                marker.Name = value;
                break;
            case (IGameSettingString r, RecordText.SettingText):
                r.Data = value;
                break;
            case (IMessage r, RecordText.ButtonText):
                r.MenuButtons[index!.Value].Text = value;
                break;
            case (IPerk r, RecordText.ChoiceLabel):
                foreach (var choice in r.Effects.OfType<PerkEntryPointAddActivateChoice>().Where(c => c.Flags?.FragmentIndex == index))
                {
                    choice.ButtonLabel = value;
                }
                break;
            case (IPerk r, RecordText.PerkText):
                r.Effects.OfType<PerkEntryPointSetText>().ElementAt(index!.Value).Text = value;
                break;
            case (IQuest r, RecordText.ObjectiveText):
                foreach (var objective in r.Objectives.Where(o => o.Index == index))
                {
                    objective.DisplayText = value;
                }
                break;
            case (IDialogResponses r, RecordText.ResponseText):
                foreach (var response in r.Responses.Where(x => x.ResponseNumber == index))
                {
                    response.Text = value;
                }
                break;
            default:
                throw new NotSupportedException($"{record.GetType().Name} keeps no {text}");
        }
    }

    private static IEnumerable<IPerkEntryPointAddActivateChoiceGetter> Choices(IPerkGetter perk) => perk.Effects.OfType<IPerkEntryPointAddActivateChoiceGetter>();

    private static IEnumerable<IPerkEntryPointSetTextGetter> TextEntries(IPerkGetter perk) => perk.Effects.OfType<IPerkEntryPointSetTextGetter>();
}
