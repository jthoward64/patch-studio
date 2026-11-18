// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Text;

namespace PatchStudio.Resources;

/// <summary>The strings with placeholders, parsed once.</summary>
internal static class Formats
{
    public static readonly CompositeFormat PatcherSummary = CompositeFormat.Parse(Strings.PatcherSummary);
    public static readonly CompositeFormat ModsSummary = CompositeFormat.Parse(Strings.ModsSummary);
    public static readonly CompositeFormat ModsLoadFailed = CompositeFormat.Parse(Strings.ModsLoadFailed);
    public static readonly CompositeFormat SourceDiscovered = CompositeFormat.Parse(Strings.SourceDiscovered);
    public static readonly CompositeFormat DroppedPluginsHeader = CompositeFormat.Parse(Strings.DroppedPluginsHeader);
    public static readonly CompositeFormat Reading = CompositeFormat.Parse(Strings.Reading);
    public static readonly CompositeFormat UnreadablePlugins = CompositeFormat.Parse(Strings.UnreadablePlugins);
    public static readonly CompositeFormat RecordsSummary = CompositeFormat.Parse(Strings.RecordsSummary);
    public static readonly CompositeFormat FieldError = CompositeFormat.Parse(Strings.FieldError);
    public static readonly CompositeFormat ModlistChoiceName = CompositeFormat.Parse(Strings.ModlistChoiceName);
    public static readonly CompositeFormat PluginMissing = CompositeFormat.Parse(Strings.PluginMissing);
    public static readonly CompositeFormat PluginUnreadable = CompositeFormat.Parse(Strings.PluginUnreadable);
    public static readonly CompositeFormat PluginMasterNotLoaded = CompositeFormat.Parse(Strings.PluginMasterNotLoaded);
    public static readonly CompositeFormat SuggestionRecords = CompositeFormat.Parse(Strings.SuggestionRecords);
    public static readonly CompositeFormat EditSkipped = CompositeFormat.Parse(Strings.EditSkipped);
    public static readonly CompositeFormat EditInvalidNumber = CompositeFormat.Parse(Strings.EditInvalidNumber);
    public static readonly CompositeFormat EditPropertyEditing = CompositeFormat.Parse(Strings.EditPropertyEditing);
    public static readonly CompositeFormat EditPropertyFormValue = CompositeFormat.Parse(Strings.EditPropertyFormValue);
    public static readonly CompositeFormat EditPropertyMultAndAddValue = CompositeFormat.Parse(Strings.EditPropertyMultAndAddValue);
    public static readonly CompositeFormat NewLocationCells = CompositeFormat.Parse(Strings.NewLocationCells);
    public static readonly CompositeFormat BaselineProblems = CompositeFormat.Parse(Strings.BaselineProblems);
    public static readonly CompositeFormat UnsavedMessage = CompositeFormat.Parse(Strings.UnsavedMessage);
    public static readonly CompositeFormat WindowTitle = CompositeFormat.Parse(Strings.WindowTitle);
    public static readonly CompositeFormat ProjectOnModlist = CompositeFormat.Parse(Strings.ProjectOnModlist);
    public static readonly CompositeFormat ImportDone = CompositeFormat.Parse(Strings.ImportDone);
    public static readonly CompositeFormat ExportChoice = CompositeFormat.Parse(Strings.ExportChoice);
    public static readonly CompositeFormat ExportNotExportedCount = CompositeFormat.Parse(Strings.ExportNotExportedCount);
    public static readonly CompositeFormat PatcherDetails = CompositeFormat.Parse(Strings.PatcherDetails);
    public static readonly CompositeFormat PatcherSuggestionsName = CompositeFormat.Parse(Strings.PatcherSuggestionsName);
    public static readonly CompositeFormat ChangeAddKeyword = CompositeFormat.Parse(Strings.ChangeAddKeyword);
    public static readonly CompositeFormat ChangeRemoveKeyword = CompositeFormat.Parse(Strings.ChangeRemoveKeyword);
    public static readonly CompositeFormat ChangeAddProperty = CompositeFormat.Parse(Strings.ChangeAddProperty);
    public static readonly CompositeFormat ChangeRemoveProperty = CompositeFormat.Parse(Strings.ChangeRemoveProperty);
    public static readonly CompositeFormat ChangeSetName = CompositeFormat.Parse(Strings.ChangeSetName);
    public static readonly CompositeFormat ChangeAddPrefix = CompositeFormat.Parse(Strings.ChangeAddPrefix);
    public static readonly CompositeFormat ChangeAddSuffix = CompositeFormat.Parse(Strings.ChangeAddSuffix);
    public static readonly CompositeFormat ChangeAddSlot = CompositeFormat.Parse(Strings.ChangeAddSlot);
    public static readonly CompositeFormat ChangeRemoveSlot = CompositeFormat.Parse(Strings.ChangeRemoveSlot);
    public static readonly CompositeFormat ChangeSet = CompositeFormat.Parse(Strings.ChangeSet);
    public static readonly CompositeFormat ChangeAddTo = CompositeFormat.Parse(Strings.ChangeAddTo);
    public static readonly CompositeFormat ChangeMultiply = CompositeFormat.Parse(Strings.ChangeMultiply);
    public static readonly CompositeFormat ChangeDegrees = CompositeFormat.Parse(Strings.ChangeDegrees);
    public static readonly CompositeFormat ChangeAddEntry = CompositeFormat.Parse(Strings.ChangeAddEntry);
    public static readonly CompositeFormat ChangeAddEntryRank = CompositeFormat.Parse(Strings.ChangeAddEntryRank);
    public static readonly CompositeFormat ChangeRemoveEntry = CompositeFormat.Parse(Strings.ChangeRemoveEntry);
    public static readonly CompositeFormat ChangeFrameworkAction = CompositeFormat.Parse(Strings.ChangeFrameworkAction);
    public static readonly CompositeFormat ChangeAddAttachSlot = CompositeFormat.Parse(Strings.ChangeAddAttachSlot);
    public static readonly CompositeFormat ChangeRemoveAttachSlot = CompositeFormat.Parse(Strings.ChangeRemoveAttachSlot);
    public static readonly CompositeFormat ChangeDistributeItem = CompositeFormat.Parse(Strings.ChangeDistributeItem);
    public static readonly CompositeFormat ChangeDistributeItemLevel = CompositeFormat.Parse(Strings.ChangeDistributeItemLevel);
    public static readonly CompositeFormat ChangeAddToFormList = CompositeFormat.Parse(Strings.ChangeAddToFormList);
    public static readonly CompositeFormat ChangeAddToFormListPair = CompositeFormat.Parse(Strings.ChangeAddToFormListPair);
    public static readonly CompositeFormat ChangeProperty = CompositeFormat.Parse(Strings.ChangeProperty);
    public static readonly CompositeFormat ChangeOverridden = CompositeFormat.Parse(Strings.ChangeOverridden);
    public static readonly CompositeFormat RulesOverridden = CompositeFormat.Parse(Strings.RulesOverridden);
    public static readonly CompositeFormat RulesPartlyOverridden = CompositeFormat.Parse(Strings.RulesPartlyOverridden);
    public static readonly CompositeFormat RulesRecords = CompositeFormat.Parse(Strings.RulesRecords);
    public static readonly CompositeFormat RecordsPluginChoice = CompositeFormat.Parse(Strings.RecordsPluginChoice);
    public static readonly CompositeFormat RecordsOutfitsFailed = CompositeFormat.Parse(Strings.RecordsOutfitsFailed);
    public static readonly CompositeFormat RecordsStackCount = CompositeFormat.Parse(Strings.RecordsStackCount);
    public static readonly CompositeFormat RecordsRacesFailed = CompositeFormat.Parse(Strings.RecordsRacesFailed);
    public static readonly CompositeFormat ExportPreviewBinary = CompositeFormat.Parse(Strings.ExportPreviewBinary);
    public static readonly CompositeFormat TextureSize = CompositeFormat.Parse(Strings.TextureSize);
    public static readonly CompositeFormat IconNoFrame = CompositeFormat.Parse(Strings.IconNoFrame);
    public static readonly CompositeFormat IconNoClass = CompositeFormat.Parse(Strings.IconNoClass);
    public static readonly CompositeFormat TraitsOther = CompositeFormat.Parse(Strings.TraitsOther);
    public static readonly CompositeFormat TraitsReplaces = CompositeFormat.Parse(Strings.TraitsReplaces);
    public static readonly CompositeFormat TraitsUsedOn = CompositeFormat.Parse(Strings.TraitsUsedOn);
    public static readonly CompositeFormat TraitsSelection = CompositeFormat.Parse(Strings.TraitsSelection);
    public static readonly CompositeFormat ProjectProblems = CompositeFormat.Parse(Strings.ProjectProblems);
    public static readonly CompositeFormat ExportPlanWriter = CompositeFormat.Parse(Strings.ExportPlanWriter);
    public static readonly CompositeFormat ExportUnexpressed = CompositeFormat.Parse(Strings.ExportUnexpressed);
    public static readonly CompositeFormat ExportDone = CompositeFormat.Parse(Strings.ExportDone);
    public static readonly CompositeFormat ExportFailed = CompositeFormat.Parse(Strings.ExportFailed);
    public static readonly CompositeFormat TraitsGivenBy = CompositeFormat.Parse(Strings.TraitsGivenBy);
    public static readonly CompositeFormat TraitsGivenByMod = CompositeFormat.Parse(Strings.TraitsGivenByMod);
    public static readonly CompositeFormat TraitsGivenByMany = CompositeFormat.Parse(Strings.TraitsGivenByMany);
    public static readonly CompositeFormat ExportConflictCount = CompositeFormat.Parse(Strings.ExportConflictCount);
    public static readonly CompositeFormat ExportConflictsMod = CompositeFormat.Parse(Strings.ExportConflictsMod);
    public static readonly CompositeFormat ExportConflictsRule = CompositeFormat.Parse(Strings.ExportConflictsRule);
    public static readonly CompositeFormat ExportConflictsChange = CompositeFormat.Parse(Strings.ExportConflictsChange);
    public static readonly CompositeFormat ExportConflictsFailed = CompositeFormat.Parse(Strings.ExportConflictsFailed);
    public static readonly CompositeFormat PatchersFailed = CompositeFormat.Parse(Strings.PatchersFailed);

    public static string Format(CompositeFormat format, params object?[] args) => string.Format(CultureInfo.CurrentCulture, format, args);
}
