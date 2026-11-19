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
    public static readonly CompositeFormat SuggestionClash = CompositeFormat.Parse(Strings.SuggestionClash);
    public static readonly CompositeFormat ApplyingSuggestions = CompositeFormat.Parse(Strings.ApplyingSuggestions);
    public static readonly CompositeFormat SuggestionsLeftClashing = CompositeFormat.Parse(Strings.SuggestionsLeftClashing);
    public static readonly CompositeFormat EditSkipped = CompositeFormat.Parse(Strings.EditSkipped);
    public static readonly CompositeFormat EditSkippedOn = CompositeFormat.Parse(Strings.EditSkippedOn);
    public static readonly CompositeFormat TraitsMissing = CompositeFormat.Parse(Strings.TraitsMissing);
    public static readonly CompositeFormat PatcherInactive = CompositeFormat.Parse(Strings.PatcherInactive);
    public static readonly CompositeFormat ExportMissingMasters = CompositeFormat.Parse(Strings.ExportMissingMasters);
    public static readonly CompositeFormat EditSkippedMore = CompositeFormat.Parse(Strings.EditSkippedMore);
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
    public static readonly CompositeFormat ImportRules = CompositeFormat.Parse(Strings.ImportRules);
    public static readonly CompositeFormat RuleImportTitle = CompositeFormat.Parse(Strings.RuleImportTitle);
    public static readonly CompositeFormat PatcherImportTitle = CompositeFormat.Parse(Strings.PatcherImportTitle);
    public static readonly CompositeFormat RuleEditorNew = CompositeFormat.Parse(Strings.RuleEditorNew);
    public static readonly CompositeFormat RuleEditorEdit = CompositeFormat.Parse(Strings.RuleEditorEdit);
    public static readonly CompositeFormat RuleEditorMatches = CompositeFormat.Parse(Strings.RuleEditorMatches);
    public static readonly CompositeFormat NewProjectTookIn = CompositeFormat.Parse(Strings.NewProjectTookIn);
    public static readonly CompositeFormat PatcherImportDone = CompositeFormat.Parse(Strings.PatcherImportDone);
    public static readonly CompositeFormat RuleImportDone = CompositeFormat.Parse(Strings.RuleImportDone);
    public static readonly CompositeFormat ExportChoice = CompositeFormat.Parse(Strings.ExportChoice);
    public static readonly CompositeFormat ExportNotExportedCount = CompositeFormat.Parse(Strings.ExportNotExportedCount);
    public static readonly CompositeFormat PatcherDetails = CompositeFormat.Parse(Strings.PatcherDetails);
    public static readonly CompositeFormat PatcherSuggestionsName = CompositeFormat.Parse(Strings.PatcherSuggestionsName);
    public static readonly CompositeFormat ChangeSet = CompositeFormat.Parse(Strings.ChangeSet);
    public static readonly CompositeFormat ChangeAddTo = CompositeFormat.Parse(Strings.ChangeAddTo);
    public static readonly CompositeFormat ChangeMultiply = CompositeFormat.Parse(Strings.ChangeMultiply);
    public static readonly CompositeFormat ChangeDegrees = CompositeFormat.Parse(Strings.ChangeDegrees);
    public static readonly CompositeFormat ChangeAddEntry = CompositeFormat.Parse(Strings.ChangeAddEntry);
    public static readonly CompositeFormat ChangeRemoveEntry = CompositeFormat.Parse(Strings.ChangeRemoveEntry);
    public static readonly CompositeFormat ChangeProperty = CompositeFormat.Parse(Strings.ChangeProperty);
    public static readonly CompositeFormat ChangePhrase = CompositeFormat.Parse(Strings.ChangePhrase);
    public static readonly CompositeFormat ChangeEntryRank = CompositeFormat.Parse(Strings.ChangeEntryRank);
    public static readonly CompositeFormat ChangeNotSimulated = CompositeFormat.Parse(Strings.ChangeNotSimulated);
    public static readonly CompositeFormat ChangeItemCount = CompositeFormat.Parse(Strings.ChangeItemCount);
    public static readonly CompositeFormat ChangeItemCountLevel = CompositeFormat.Parse(Strings.ChangeItemCountLevel);
    public static readonly CompositeFormat ChangeFormListPair = CompositeFormat.Parse(Strings.ChangeFormListPair);
    public static readonly CompositeFormat ChangeOverridden = CompositeFormat.Parse(Strings.ChangeOverridden);
    public static readonly CompositeFormat RulesOverridden = CompositeFormat.Parse(Strings.RulesOverridden);
    public static readonly CompositeFormat RulesPartlyOverridden = CompositeFormat.Parse(Strings.RulesPartlyOverridden);
    public static readonly CompositeFormat RulesRecords = CompositeFormat.Parse(Strings.RulesRecords);
    public static readonly CompositeFormat RecordsPluginChoice = CompositeFormat.Parse(Strings.RecordsPluginChoice);
    public static readonly CompositeFormat RecordsOutfitsFailed = CompositeFormat.Parse(Strings.RecordsOutfitsFailed);
    public static readonly CompositeFormat RecordsStackCount = CompositeFormat.Parse(Strings.RecordsStackCount);

    public static readonly CompositeFormat RecordsNameBefore = CompositeFormat.Parse(Strings.RecordsNameBefore);
    public static readonly CompositeFormat RecordsSameMeshesAs = CompositeFormat.Parse(Strings.RecordsSameMeshesAs);
    public static readonly CompositeFormat RecordsSameMeshesAsMany = CompositeFormat.Parse(Strings.RecordsSameMeshesAsMany);
    public static readonly CompositeFormat RecordsFiltersActive = CompositeFormat.Parse(Strings.RecordsFiltersActive);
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
    public static readonly CompositeFormat ExportPlanRules = CompositeFormat.Parse(Strings.ExportPlanRules);
    public static readonly CompositeFormat ExportPlanNotes = CompositeFormat.Parse(Strings.ExportPlanNotes);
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
