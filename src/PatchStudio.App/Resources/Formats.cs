// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Text;

namespace PatchStudio.Resources;

/// <summary>The strings with placeholders, parsed once.</summary>
internal static class Formats
{
    public static readonly CompositeFormat Qualified = CompositeFormat.Parse(Strings.Qualified);
    public static readonly CompositeFormat Labeled = CompositeFormat.Parse(Strings.Labeled);
    public static readonly CompositeFormat PatcherSummary = CompositeFormat.Parse(Strings.PatcherSummary);
    public static readonly CompositeFormat AboutVersion = CompositeFormat.Parse(Strings.AboutVersion);
    public static readonly CompositeFormat SettingsCachesSummary = CompositeFormat.Parse(Strings.SettingsCachesSummary);
    public static readonly CompositeFormat SettingsCachesLeft = CompositeFormat.Parse(Strings.SettingsCachesLeft);
    public static readonly CompositeFormat ModsSummary = CompositeFormat.Parse(Strings.ModsSummary);
    public static readonly CompositeFormat ModsLoadFailed = CompositeFormat.Parse(Strings.ModsLoadFailed);
    public static readonly CompositeFormat SourceDiscovered = CompositeFormat.Parse(Strings.SourceDiscovered);
    public static readonly CompositeFormat DroppedPluginsHeader = CompositeFormat.Parse(Strings.DroppedPluginsHeader);
    public static readonly CompositeFormat Reading = CompositeFormat.Parse(Strings.Reading);
    public static readonly CompositeFormat UnreadablePlugins = CompositeFormat.Parse(Strings.UnreadablePlugins);
    public static readonly CompositeFormat RecordsSummary = CompositeFormat.Parse(Strings.RecordsSummary);
    public static readonly CompositeFormat FieldError = CompositeFormat.Parse(Strings.FieldError);
    public static readonly CompositeFormat PluginMissing = CompositeFormat.Parse(Strings.PluginMissing);
    public static readonly CompositeFormat PluginUnreadable = CompositeFormat.Parse(Strings.PluginUnreadable);
    public static readonly CompositeFormat PluginMasterNotLoaded = CompositeFormat.Parse(Strings.PluginMasterNotLoaded);
    public static readonly CompositeFormat SuggestionRecords = CompositeFormat.Parse(Strings.SuggestionRecords);
    public static readonly CompositeFormat SuggestionClash = CompositeFormat.Parse(Strings.SuggestionClash);
    public static readonly CompositeFormat SuggestionRule = CompositeFormat.Parse(Strings.SuggestionRule);
    public static readonly CompositeFormat ApplyingSuggestions = CompositeFormat.Parse(Strings.ApplyingSuggestions);
    public static readonly CompositeFormat TimeLeft = CompositeFormat.Parse(Strings.TimeLeft);
    public static readonly CompositeFormat SuggestionsLeftClashing = CompositeFormat.Parse(Strings.SuggestionsLeftClashing);
    public static readonly CompositeFormat RunResultChanged = CompositeFormat.Parse(Strings.RunResultChanged);
    public static readonly CompositeFormat RunResultByType = CompositeFormat.Parse(Strings.RunResultByType);
    public static readonly CompositeFormat RunResultMade = CompositeFormat.Parse(Strings.RunResultMade);
    public static readonly CompositeFormat RunRecipesRecords = CompositeFormat.Parse(Strings.RunRecipesRecords);
    public static readonly CompositeFormat RunRecipesApplies = CompositeFormat.Parse(Strings.RunRecipesApplies);
    public static readonly CompositeFormat FollowOnsGroup = CompositeFormat.Parse(Strings.FollowOnsGroup);
    public static readonly CompositeFormat MeshSiblingsShared = CompositeFormat.Parse(Strings.MeshSiblingsShared);
    public static readonly CompositeFormat MeshSiblingsDisagree = CompositeFormat.Parse(Strings.MeshSiblingsDisagree);
    public static readonly CompositeFormat SuggestedTrait = CompositeFormat.Parse(Strings.SuggestedTrait);
    public static readonly CompositeFormat EditSkipped = CompositeFormat.Parse(Strings.EditSkipped);
    public static readonly CompositeFormat EditSkippedOn = CompositeFormat.Parse(Strings.EditSkippedOn);
    public static readonly CompositeFormat ReplaceLinksTo = CompositeFormat.Parse(Strings.ReplaceLinksTo);
    public static readonly CompositeFormat ReplaceScopeIntro = CompositeFormat.Parse(Strings.ReplaceScopeIntro);
    public static readonly CompositeFormat ReplaceScopeBased = CompositeFormat.Parse(Strings.ReplaceScopeBased);
    public static readonly CompositeFormat ReplaceScopeEverything = CompositeFormat.Parse(Strings.ReplaceScopeEverything);
    public static readonly CompositeFormat ReplaceLinksNoticeIntro = CompositeFormat.Parse(Strings.ReplaceLinksNoticeIntro);
    public static readonly CompositeFormat ReplaceLinksSkipped = CompositeFormat.Parse(Strings.ReplaceLinksSkipped);
    public static readonly CompositeFormat ReplaceLinksUnread = CompositeFormat.Parse(Strings.ReplaceLinksUnread);
    public static readonly CompositeFormat TraitsMissing = CompositeFormat.Parse(Strings.TraitsMissing);
    public static readonly CompositeFormat PanelCopy = CompositeFormat.Parse(Strings.PanelCopy);
    public static readonly CompositeFormat LayerEditsTitle = CompositeFormat.Parse(Strings.LayerEditsTitle);
    public static readonly CompositeFormat EditsInOtherLayer = CompositeFormat.Parse(Strings.EditsInOtherLayer);
    public static readonly CompositeFormat RerunKeepIntro = CompositeFormat.Parse(Strings.RerunKeepIntro);
    public static readonly CompositeFormat RerunKeepIntroFilesStay = CompositeFormat.Parse(Strings.RerunKeepIntroFilesStay);
    public static readonly CompositeFormat LayersOverriddenEdits = CompositeFormat.Parse(Strings.LayersOverriddenEdits);
    public static readonly CompositeFormat LayersUnusedMask = CompositeFormat.Parse(Strings.LayersUnusedMask);
    public static readonly CompositeFormat LayersReadOtherwise = CompositeFormat.Parse(Strings.LayersReadOtherwise);
    public static readonly CompositeFormat PatcherInactive = CompositeFormat.Parse(Strings.PatcherInactive);
    public static readonly CompositeFormat ExportMissingMasters = CompositeFormat.Parse(Strings.ExportMissingMasters);
    public static readonly CompositeFormat EditSkippedMore = CompositeFormat.Parse(Strings.EditSkippedMore);
    public static readonly CompositeFormat EditInvalidNumber = CompositeFormat.Parse(Strings.EditInvalidNumber);
    public static readonly CompositeFormat TraitValueRefused = CompositeFormat.Parse(Strings.TraitValueRefused);
    public static readonly CompositeFormat EditPropertyEditing = CompositeFormat.Parse(Strings.EditPropertyEditing);
    public static readonly CompositeFormat EditPropertyMultAndAddValue = CompositeFormat.Parse(Strings.EditPropertyMultAndAddValue);
    public static readonly CompositeFormat NewLocationCells = CompositeFormat.Parse(Strings.NewLocationCells);
    public static readonly CompositeFormat RecordsNewRecord = CompositeFormat.Parse(Strings.RecordsNewRecord);
    public static readonly CompositeFormat UnsavedMessage = CompositeFormat.Parse(Strings.UnsavedMessage);
    public static readonly CompositeFormat WindowTitle = CompositeFormat.Parse(Strings.WindowTitle);
    public static readonly CompositeFormat ImportDone = CompositeFormat.Parse(Strings.ImportDone);
    public static readonly CompositeFormat ImportRules = CompositeFormat.Parse(Strings.ImportRules);
    public static readonly CompositeFormat RuleImportTitle = CompositeFormat.Parse(Strings.RuleImportTitle);
    public static readonly CompositeFormat PatcherImportTitle = CompositeFormat.Parse(Strings.PatcherImportTitle);
    public static readonly CompositeFormat RuleEditorNew = CompositeFormat.Parse(Strings.RuleEditorNew);
    public static readonly CompositeFormat RuleEditorEdit = CompositeFormat.Parse(Strings.RuleEditorEdit);
    public static readonly CompositeFormat RuleImportNone = CompositeFormat.Parse(Strings.RuleImportNone);
    public static readonly CompositeFormat RuleEditorMatches = CompositeFormat.Parse(Strings.RuleEditorMatches);
    public static readonly CompositeFormat GroupStandsFor = CompositeFormat.Parse(Strings.GroupStandsFor);
    public static readonly CompositeFormat ReadingRuleFolder = CompositeFormat.Parse(Strings.ReadingRuleFolder);
    public static readonly CompositeFormat FolderTookIn = CompositeFormat.Parse(Strings.FolderTookIn);
    public static readonly CompositeFormat ImportUnmatched = CompositeFormat.Parse(Strings.ImportUnmatched);
    public static readonly CompositeFormat RuleImportAddTitle = CompositeFormat.Parse(Strings.RuleImportAddTitle);
    public static readonly CompositeFormat RuleImportUnplaced = CompositeFormat.Parse(Strings.RuleImportUnplaced);
    public static readonly CompositeFormat RuleImportReadsNothing = CompositeFormat.Parse(Strings.RuleImportReadsNothing);
    public static readonly CompositeFormat RuleFoldersTitle = CompositeFormat.Parse(Strings.RuleFoldersTitle);
    public static readonly CompositeFormat RuleFoldersHint = CompositeFormat.Parse(Strings.RuleFoldersHint);
    public static readonly CompositeFormat DistributeAtLevel = CompositeFormat.Parse(Strings.DistributeAtLevel);
    public static readonly CompositeFormat DistributeTimes = CompositeFormat.Parse(Strings.DistributeTimes);
    public static readonly CompositeFormat DistributeCommon = CompositeFormat.Parse(Strings.DistributeCommon);
    public static readonly CompositeFormat DistributeWornList = CompositeFormat.Parse(Strings.DistributeWornList);
    public static readonly CompositeFormat DistributeBadNumber = CompositeFormat.Parse(Strings.DistributeBadNumber);
    public static readonly CompositeFormat NewProjectTookIn = CompositeFormat.Parse(Strings.NewProjectTookIn);
    public static readonly CompositeFormat PatcherImportDone = CompositeFormat.Parse(Strings.PatcherImportDone);
    public static readonly CompositeFormat RuleImportDone = CompositeFormat.Parse(Strings.RuleImportDone);
    public static readonly CompositeFormat ExportChoice = CompositeFormat.Parse(Strings.ExportChoice);
    public static readonly CompositeFormat PatcherDetails = CompositeFormat.Parse(Strings.PatcherDetails);
    public static readonly CompositeFormat PatcherSuggestionsName = CompositeFormat.Parse(Strings.PatcherSuggestionsName);
    public static readonly CompositeFormat ChangeAddTo = CompositeFormat.Parse(Strings.ChangeAddTo);
    public static readonly CompositeFormat ChangeMultiply = CompositeFormat.Parse(Strings.ChangeMultiply);
    public static readonly CompositeFormat ChangeDegrees = CompositeFormat.Parse(Strings.ChangeDegrees);
    public static readonly CompositeFormat ChangeAddEntry = CompositeFormat.Parse(Strings.ChangeAddEntry);
    public static readonly CompositeFormat ChangeRemoveEntry = CompositeFormat.Parse(Strings.ChangeRemoveEntry);
    public static readonly CompositeFormat ChangeProperty = CompositeFormat.Parse(Strings.ChangeProperty);
    public static readonly CompositeFormat ChangeSwapForm = CompositeFormat.Parse(Strings.ChangeSwapForm);
    public static readonly CompositeFormat ChangeAddEffectOf = CompositeFormat.Parse(Strings.ChangeAddEffectOf);
    public static readonly CompositeFormat ChangeAddEffectFirst = CompositeFormat.Parse(Strings.ChangeAddEffectFirst);
    public static readonly CompositeFormat ChangeEffectOf = CompositeFormat.Parse(Strings.ChangeEffectOf);
    public static readonly CompositeFormat ChangeAddToEffect = CompositeFormat.Parse(Strings.ChangeAddToEffect);
    public static readonly CompositeFormat ChangeEffectMagnitude = CompositeFormat.Parse(Strings.ChangeEffectMagnitude);
    public static readonly CompositeFormat ChangeEffectArea = CompositeFormat.Parse(Strings.ChangeEffectArea);
    public static readonly CompositeFormat ChangeEffectDuration = CompositeFormat.Parse(Strings.ChangeEffectDuration);
    public static readonly CompositeFormat ChangeEffectFactor = CompositeFormat.Parse(Strings.ChangeEffectFactor);
    public static readonly CompositeFormat ChangePhrase = CompositeFormat.Parse(Strings.ChangePhrase);
    public static readonly CompositeFormat ChangeEntryRank = CompositeFormat.Parse(Strings.ChangeEntryRank);
    public static readonly CompositeFormat TextButton = CompositeFormat.Parse(Strings.TextButton);
    public static readonly CompositeFormat TextChoiceLabel = CompositeFormat.Parse(Strings.TextChoiceLabel);
    public static readonly CompositeFormat TextPerkEntry = CompositeFormat.Parse(Strings.TextPerkEntry);
    public static readonly CompositeFormat TextObjective = CompositeFormat.Parse(Strings.TextObjective);
    public static readonly CompositeFormat TextResponse = CompositeFormat.Parse(Strings.TextResponse);
    public static readonly CompositeFormat ChangeNotSimulated = CompositeFormat.Parse(Strings.ChangeNotSimulated);
    public static readonly CompositeFormat ChangeItemCount = CompositeFormat.Parse(Strings.ChangeItemCount);
    public static readonly CompositeFormat ChangeConditionOr = CompositeFormat.Parse(Strings.ChangeConditionOr);
    public static readonly CompositeFormat ChangeItemCountLevel = CompositeFormat.Parse(Strings.ChangeItemCountLevel);
    public static readonly CompositeFormat ChangeItemChanceNone = CompositeFormat.Parse(Strings.ChangeItemChanceNone);
    public static readonly CompositeFormat ChangeFormListPair = CompositeFormat.Parse(Strings.ChangeFormListPair);
    public static readonly CompositeFormat ChangeNamingEntry = CompositeFormat.Parse(Strings.ChangeNamingEntry);
    public static readonly CompositeFormat ChangeNamingEntryAll = CompositeFormat.Parse(Strings.ChangeNamingEntryAll);
    public static readonly CompositeFormat ChangeObjectTemplates = CompositeFormat.Parse(Strings.ChangeObjectTemplates);
    public static readonly CompositeFormat ChangeOverridden = CompositeFormat.Parse(Strings.ChangeOverridden);
    public static readonly CompositeFormat RulesOverridden = CompositeFormat.Parse(Strings.RulesOverridden);
    public static readonly CompositeFormat RulesPartlyOverridden = CompositeFormat.Parse(Strings.RulesPartlyOverridden);
    public static readonly CompositeFormat RulesRecords = CompositeFormat.Parse(Strings.RulesRecords);
    public static readonly CompositeFormat RecordsStackCount = CompositeFormat.Parse(Strings.RecordsStackCount);

    public static readonly CompositeFormat RecordsNameBefore = CompositeFormat.Parse(Strings.RecordsNameBefore);
    public static readonly CompositeFormat RecordsSameMeshesAs = CompositeFormat.Parse(Strings.RecordsSameMeshesAs);
    public static readonly CompositeFormat RecordsSameMeshesAsMany = CompositeFormat.Parse(Strings.RecordsSameMeshesAsMany);
    public static readonly CompositeFormat ChipFinding = CompositeFormat.Parse(Strings.ChipFinding);
    public static readonly CompositeFormat ChipFailed = CompositeFormat.Parse(Strings.ChipFailed);
    public static readonly CompositeFormat ChipOffersFailed = CompositeFormat.Parse(Strings.ChipOffersFailed);
    public static readonly CompositeFormat ChipValuesOr = CompositeFormat.Parse(Strings.ChipValuesOr);
    public static readonly CompositeFormat RecordsFiltersActive = CompositeFormat.Parse(Strings.RecordsFiltersActive);
    public static readonly CompositeFormat FacetShowMore = CompositeFormat.Parse(Strings.FacetShowMore);
    public static readonly CompositeFormat FacetIncluded = CompositeFormat.Parse(Strings.FacetIncluded);
    public static readonly CompositeFormat FacetExcluded = CompositeFormat.Parse(Strings.FacetExcluded);
    public static readonly CompositeFormat ChipValuesAnd = CompositeFormat.Parse(Strings.ChipValuesAnd);
    public static readonly CompositeFormat ChipTypedNotNegatable = CompositeFormat.Parse(Strings.ChipTypedNotNegatable);
    public static readonly CompositeFormat ChipTypedNone = CompositeFormat.Parse(Strings.ChipTypedNone);
    public static readonly CompositeFormat ChipMissing = CompositeFormat.Parse(Strings.ChipMissing);
    public static readonly CompositeFormat SavedFilterApply = CompositeFormat.Parse(Strings.SavedFilterApply);
    public static readonly CompositeFormat SavedFilterDelete = CompositeFormat.Parse(Strings.SavedFilterDelete);
    public static readonly CompositeFormat ChipTypedMany = CompositeFormat.Parse(Strings.ChipTypedMany);
    public static readonly CompositeFormat ExportPreviewBinary = CompositeFormat.Parse(Strings.ExportPreviewBinary);
    public static readonly CompositeFormat TextureSize = CompositeFormat.Parse(Strings.TextureSize);
    public static readonly CompositeFormat IconNoFrame = CompositeFormat.Parse(Strings.IconNoFrame);
    public static readonly CompositeFormat PreviewRecordPlugins = CompositeFormat.Parse(Strings.PreviewRecordPlugins);
    public static readonly CompositeFormat InspectorEntries = CompositeFormat.Parse(Strings.InspectorEntries);
    public static readonly CompositeFormat InspectorRemoved = CompositeFormat.Parse(Strings.InspectorRemoved);
    public static readonly CompositeFormat InspectorNoMatch = CompositeFormat.Parse(Strings.InspectorNoMatch);
    public static readonly CompositeFormat InspectorOnlyOneLayer = CompositeFormat.Parse(Strings.InspectorOnlyOneLayer);
    public static readonly CompositeFormat InspectorNothingChanged = CompositeFormat.Parse(Strings.InspectorNothingChanged);
    public static readonly CompositeFormat IconNoClass = CompositeFormat.Parse(Strings.IconNoClass);
    public static readonly CompositeFormat TraitsOther = CompositeFormat.Parse(Strings.TraitsOther);
    public static readonly CompositeFormat TraitsReplaces = CompositeFormat.Parse(Strings.TraitsReplaces);
    public static readonly CompositeFormat TraitsUsedOn = CompositeFormat.Parse(Strings.TraitsUsedOn);
    public static readonly CompositeFormat TraitsSelection = CompositeFormat.Parse(Strings.TraitsSelection);
    public static readonly CompositeFormat OutfitAppliesTip = CompositeFormat.Parse(Strings.OutfitAppliesTip);
    public static readonly CompositeFormat OutfitOddsNormal = CompositeFormat.Parse(Strings.OutfitOddsNormal);
    public static readonly CompositeFormat OutfitOddsTransparent = CompositeFormat.Parse(Strings.OutfitOddsTransparent);
    public static readonly CompositeFormat OutfitOddsShows = CompositeFormat.Parse(Strings.OutfitOddsShows);
    public static readonly CompositeFormat OutfitOddsNothingWorn = CompositeFormat.Parse(Strings.OutfitOddsNothingWorn);
    public static readonly CompositeFormat ProjectProblems = CompositeFormat.Parse(Strings.ProjectProblems);
    public static readonly CompositeFormat ExportPlanWriter = CompositeFormat.Parse(Strings.ExportPlanWriter);
    public static readonly CompositeFormat ExportPlanRules = CompositeFormat.Parse(Strings.ExportPlanRules);
    public static readonly CompositeFormat ExportPlanFiles = CompositeFormat.Parse(Strings.ExportPlanFiles);
    public static readonly CompositeFormat ExportPlanNotes = CompositeFormat.Parse(Strings.ExportPlanNotes);
    public static readonly CompositeFormat ExportUnexpressed = CompositeFormat.Parse(Strings.ExportUnexpressed);
    public static readonly CompositeFormat ExportDone = CompositeFormat.Parse(Strings.ExportDone);
    public static readonly CompositeFormat ExportFailed = CompositeFormat.Parse(Strings.ExportFailed);
    public static readonly CompositeFormat ProblemNotWritable = CompositeFormat.Parse(Strings.ProblemNotWritable);
    public static readonly CompositeFormat ProblemNotInDataFolder = CompositeFormat.Parse(Strings.ProblemNotInDataFolder);
    public static readonly CompositeFormat ProblemPatcherAssemblyMissing = CompositeFormat.Parse(Strings.ProblemPatcherAssemblyMissing);
    public static readonly CompositeFormat ProblemNoPatcherExported = CompositeFormat.Parse(Strings.ProblemNoPatcherExported);
    public static readonly CompositeFormat ProblemSeveralPatchersExported = CompositeFormat.Parse(Strings.ProblemSeveralPatchersExported);
    public static readonly CompositeFormat ProblemContractMismatch = CompositeFormat.Parse(Strings.ProblemContractMismatch);
    public static readonly CompositeFormat ProblemNotWellFormed = CompositeFormat.Parse(Strings.ProblemNotWellFormed);
    public static readonly CompositeFormat ProblemWrongRoot = CompositeFormat.Parse(Strings.ProblemWrongRoot);
    public static readonly CompositeFormat ProblemNoVersion = CompositeFormat.Parse(Strings.ProblemNoVersion);
    public static readonly CompositeFormat ProblemWrittenByNewer = CompositeFormat.Parse(Strings.ProblemWrittenByNewer);
    public static readonly CompositeFormat ProblemNotEmpty = CompositeFormat.Parse(Strings.ProblemNotEmpty);
    public static readonly CompositeFormat ProblemNotAProject = CompositeFormat.Parse(Strings.ProblemNotAProject);
    public static readonly CompositeFormat ProblemLayerMissing = CompositeFormat.Parse(Strings.ProblemLayerMissing);
    public static readonly CompositeFormat ProblemNoModlistInProject = CompositeFormat.Parse(Strings.ProblemNoModlistInProject);
    public static readonly CompositeFormat ProblemUnreadableAction = CompositeFormat.Parse(Strings.ProblemUnreadableAction);
    public static readonly CompositeFormat ProblemUnreadableModlist = CompositeFormat.Parse(Strings.ProblemUnreadableModlist);
    public static readonly CompositeFormat ProblemNoGamePath = CompositeFormat.Parse(Strings.ProblemNoGamePath);
    public static readonly CompositeFormat ProblemIniKeyMissing = CompositeFormat.Parse(Strings.ProblemIniKeyMissing);
    public static readonly CompositeFormat ProblemDriveNeedsPrefix = CompositeFormat.Parse(Strings.ProblemDriveNeedsPrefix);
    public static readonly CompositeFormat ProblemUnsupportedGame = CompositeFormat.Parse(Strings.ProblemUnsupportedGame);
    public static readonly CompositeFormat ProblemSwfUnknownFillStyle = CompositeFormat.Parse(Strings.ProblemSwfUnknownFillStyle);
    public static readonly CompositeFormat ProblemSwfUnknownBitmapFormat = CompositeFormat.Parse(Strings.ProblemSwfUnknownBitmapFormat);
    public static readonly CompositeFormat ModelAddonMale = CompositeFormat.Parse(Strings.ModelAddonMale);
    public static readonly CompositeFormat ModelAddonFemale = CompositeFormat.Parse(Strings.ModelAddonFemale);
    public static readonly CompositeFormat ModlistVortex = CompositeFormat.Parse(Strings.ModlistVortex);
    public static readonly CompositeFormat ModlistMo2 = CompositeFormat.Parse(Strings.ModlistMo2);
    public static readonly CompositeFormat ProblemUnknownKeywords = CompositeFormat.Parse(Strings.ProblemUnknownKeywords);
    public static readonly CompositeFormat ProblemRecordNotFound = CompositeFormat.Parse(Strings.ProblemRecordNotFound);
    public static readonly CompositeFormat ProblemCannotOverride = CompositeFormat.Parse(Strings.ProblemCannotOverride);
    public static readonly CompositeFormat ProblemLinkCleared = CompositeFormat.Parse(Strings.ProblemLinkCleared);
    public static readonly CompositeFormat ProblemBuiltFileEdited = CompositeFormat.Parse(Strings.ProblemBuiltFileEdited);
    public static readonly CompositeFormat ProblemNotOurs = CompositeFormat.Parse(Strings.ProblemNotOurs);
    public static readonly CompositeFormat ProblemLayerFileGone = CompositeFormat.Parse(Strings.ProblemLayerFileGone);
    public static readonly CompositeFormat ProblemLayerFileChanged = CompositeFormat.Parse(Strings.ProblemLayerFileChanged);
    public static readonly CompositeFormat ProblemForeignFolder = CompositeFormat.Parse(Strings.ProblemForeignFolder);
    public static readonly CompositeFormat ProblemSpriggitFailed = CompositeFormat.Parse(Strings.ProblemSpriggitFailed);
    public static readonly CompositeFormat ProblemUnexpressible = CompositeFormat.Parse(Strings.ProblemUnexpressible);
    public static readonly CompositeFormat ProblemNoFormat = CompositeFormat.Parse(Strings.ProblemNoFormat);
    public static readonly CompositeFormat ProblemEditRecordMissing = CompositeFormat.Parse(Strings.ProblemEditRecordMissing);
    public static readonly CompositeFormat ProblemNeedsPlugin = CompositeFormat.Parse(Strings.ProblemNeedsPlugin);
    public static readonly CompositeFormat ProblemWriterFailed = CompositeFormat.Parse(Strings.ProblemWriterFailed);
    public static readonly CompositeFormat ProblemRuleAcrossWriters = CompositeFormat.Parse(Strings.ProblemRuleAcrossWriters);
    public static readonly CompositeFormat ProblemRuleAsMatchedNow = CompositeFormat.Parse(Strings.ProblemRuleAsMatchedNow);
    public static readonly CompositeFormat ProblemRuleRecordByRecord = CompositeFormat.Parse(Strings.ProblemRuleRecordByRecord);
    public static readonly CompositeFormat ProblemSplitCannotWrite = CompositeFormat.Parse(Strings.ProblemSplitCannotWrite);
    public static readonly CompositeFormat ProblemSplitFindsDifferently = CompositeFormat.Parse(Strings.ProblemSplitFindsDifferently);
    public static readonly CompositeFormat ProblemRuleReadsDifferently = CompositeFormat.Parse(Strings.ProblemRuleReadsDifferently);
    public static readonly CompositeFormat ProblemReadAlsoTests = CompositeFormat.Parse(Strings.ProblemReadAlsoTests);
    public static readonly CompositeFormat ProblemReadDoesNotTest = CompositeFormat.Parse(Strings.ProblemReadDoesNotTest);
    public static readonly CompositeFormat FilterHasKeyword = CompositeFormat.Parse(Strings.FilterHasKeyword);
    public static readonly CompositeFormat FilterEffectHasKeyword = CompositeFormat.Parse(Strings.FilterEffectHasKeyword);
    public static readonly CompositeFormat FilterTextEquals = CompositeFormat.Parse(Strings.FilterTextEquals);
    public static readonly CompositeFormat FilterTextContains = CompositeFormat.Parse(Strings.FilterTextContains);
    public static readonly CompositeFormat FilterMatchingCase = CompositeFormat.Parse(Strings.FilterMatchingCase);
    public static readonly CompositeFormat FilterDefinedIn = CompositeFormat.Parse(Strings.FilterDefinedIn);
    public static readonly CompositeFormat FilterFromTo = CompositeFormat.Parse(Strings.FilterFromTo);
    public static readonly CompositeFormat FilterAtLeast = CompositeFormat.Parse(Strings.FilterAtLeast);
    public static readonly CompositeFormat FilterAtMost = CompositeFormat.Parse(Strings.FilterAtMost);
    public static readonly CompositeFormat FilterHasSlot = CompositeFormat.Parse(Strings.FilterHasSlot);
    public static readonly CompositeFormat FilterInList = CompositeFormat.Parse(Strings.FilterInList);
    public static readonly CompositeFormat FilterLinksTo = CompositeFormat.Parse(Strings.FilterLinksTo);
    public static readonly CompositeFormat FilterTraitIs = CompositeFormat.Parse(Strings.FilterTraitIs);
    public static readonly CompositeFormat FilterFormIs = CompositeFormat.Parse(Strings.FilterFormIs);
    public static readonly CompositeFormat FilterChance = CompositeFormat.Parse(Strings.FilterChance);
    public static readonly CompositeFormat ProblemTraitMissing = CompositeFormat.Parse(Strings.ProblemTraitMissing);
    public static readonly CompositeFormat ProblemPluginsAfterProject = CompositeFormat.Parse(Strings.ProblemPluginsAfterProject);
    public static readonly CompositeFormat ProblemLayerCannotExpress = CompositeFormat.Parse(Strings.ProblemLayerCannotExpress);
    public static readonly CompositeFormat LayerOfferIntro = CompositeFormat.Parse(Strings.LayerOfferIntro);

    public static readonly CompositeFormat SynthesisToolsFoundVersion = CompositeFormat.Parse(Strings.SynthesisToolsFoundVersion);

    public static readonly CompositeFormat SynthesisToolsOld = CompositeFormat.Parse(Strings.SynthesisToolsOld);

    public static readonly CompositeFormat SynthesisSettingsTitle = CompositeFormat.Parse(Strings.SynthesisSettingsTitle);

    public static readonly CompositeFormat SynthesisSettingsBad = CompositeFormat.Parse(Strings.SynthesisSettingsBad);

    public static readonly CompositeFormat SynthesisPluginMissing = CompositeFormat.Parse(Strings.SynthesisPluginMissing);

    public static readonly CompositeFormat SynthesisSettingsRepeated = CompositeFormat.Parse(Strings.SynthesisSettingsRepeated);

    public static readonly CompositeFormat SynthesisBuilding = CompositeFormat.Parse(Strings.SynthesisBuilding);

    public static readonly CompositeFormat ModlistChangedMod = CompositeFormat.Parse(Strings.ModlistChangedMod);
    public static readonly CompositeFormat ModlistChangedPlugin = CompositeFormat.Parse(Strings.ModlistChangedPlugin);
    public static readonly CompositeFormat ModlistChangedFiles = CompositeFormat.Parse(Strings.ModlistChangedFiles);
    public static readonly CompositeFormat ModlistChangedGone = CompositeFormat.Parse(Strings.ModlistChangedGone);
    public static readonly CompositeFormat ProblemNeededPluginNotLoading = CompositeFormat.Parse(Strings.ProblemNeededPluginNotLoading);
    public static readonly CompositeFormat ToolRunning = CompositeFormat.Parse(Strings.ToolRunning);

    public static readonly CompositeFormat ToolFailed = CompositeFormat.Parse(Strings.ToolFailed);

    public static readonly CompositeFormat MountFailed = CompositeFormat.Parse(Strings.MountFailed);

    public static readonly CompositeFormat SynthesisWritesIntro = CompositeFormat.Parse(Strings.SynthesisWritesIntro);

    public static readonly CompositeFormat ToolChangedFiles = CompositeFormat.Parse(Strings.ToolChangedFiles);

    public static readonly CompositeFormat ToolDeletedFiles = CompositeFormat.Parse(Strings.ToolDeletedFiles);

    public static readonly CompositeFormat ImportLayersTitle = CompositeFormat.Parse(Strings.ImportLayersTitle);

    public static readonly CompositeFormat ImportLayersGap = CompositeFormat.Parse(Strings.ImportLayersGap);

    public static readonly CompositeFormat LayersRunDetail = CompositeFormat.Parse(Strings.LayersRunDetail);

    public static readonly CompositeFormat LayersRunFrom = CompositeFormat.Parse(Strings.LayersRunFrom);

    public static readonly CompositeFormat LayersRunFromWrites = CompositeFormat.Parse(Strings.LayersRunFromWrites);

    public static readonly CompositeFormat ProblemGeneratedRetype = CompositeFormat.Parse(Strings.ProblemGeneratedRetype);

    public static readonly CompositeFormat ProblemOriginalsStillActive = CompositeFormat.Parse(Strings.ProblemOriginalsStillActive);
    public static readonly CompositeFormat ProblemWrittenFilesDiffer = CompositeFormat.Parse(Strings.ProblemWrittenFilesDiffer);

    public static readonly CompositeFormat LayerOfferGenerated = CompositeFormat.Parse(Strings.LayerOfferGenerated);
    public static readonly CompositeFormat LayersRetypeIntro = CompositeFormat.Parse(Strings.LayersRetypeIntro);
    public static readonly CompositeFormat RecordsClearEditsRunOnly = CompositeFormat.Parse(Strings.RecordsClearEditsRunOnly);
    public static readonly CompositeFormat RecordsClearEditsKept = CompositeFormat.Parse(Strings.RecordsClearEditsKept);
    public static readonly CompositeFormat SettingsRetiredIds = CompositeFormat.Parse(Strings.SettingsRetiredIds);
    public static readonly CompositeFormat RebindSummary = CompositeFormat.Parse(Strings.RebindSummary);
    public static readonly CompositeFormat ImportUnreadableRecord = CompositeFormat.Parse(Strings.ImportUnreadableRecord);
    public static readonly CompositeFormat LayerOfferNew = CompositeFormat.Parse(Strings.LayerOfferNew);
    public static readonly CompositeFormat ProblemRecordGone = CompositeFormat.Parse(Strings.ProblemRecordGone);
    public static readonly CompositeFormat ProblemCannotCreate = CompositeFormat.Parse(Strings.ProblemCannotCreate);
    public static readonly CompositeFormat RerunGeneratorGone = CompositeFormat.Parse(Strings.RerunGeneratorGone);

    public static readonly CompositeFormat CarriedField = CompositeFormat.Parse(Strings.CarriedField);
    public static readonly CompositeFormat CarriedChangedEntries = CompositeFormat.Parse(Strings.CarriedChangedEntries);
    public static readonly CompositeFormat CarriedRemovedEntries = CompositeFormat.Parse(Strings.CarriedRemovedEntries);
    public static readonly CompositeFormat CarriedRemovedFormListEntries = CompositeFormat.Parse(Strings.CarriedRemovedFormListEntries);
    public static readonly CompositeFormat TraitsGivenBy = CompositeFormat.Parse(Strings.TraitsGivenBy);
    public static readonly CompositeFormat TraitsGivenByMod = CompositeFormat.Parse(Strings.TraitsGivenByMod);
    public static readonly CompositeFormat TraitsGivenByMany = CompositeFormat.Parse(Strings.TraitsGivenByMany);
    public static readonly CompositeFormat TraitsAppliedBy = CompositeFormat.Parse(Strings.TraitsAppliedBy);
    public static readonly CompositeFormat TraitsAppliedByMod = CompositeFormat.Parse(Strings.TraitsAppliedByMod);
    public static readonly CompositeFormat TraitsAppliedByMany = CompositeFormat.Parse(Strings.TraitsAppliedByMany);
    public static readonly CompositeFormat ExportNeedsPlugins = CompositeFormat.Parse(Strings.ExportNeedsPlugins);
    public static readonly CompositeFormat ExportTooManyNew = CompositeFormat.Parse(Strings.ExportTooManyNew);
    public static readonly CompositeFormat PatchersFailed = CompositeFormat.Parse(Strings.PatchersFailed);
    public static readonly CompositeFormat EntryRank = CompositeFormat.Parse(Strings.EntryRank);
    public static readonly CompositeFormat EntryCount = CompositeFormat.Parse(Strings.EntryCount);
    public static readonly CompositeFormat EntryRemovedBy = CompositeFormat.Parse(Strings.EntryRemovedBy);
    public static readonly CompositeFormat EntryRemoveNamed = CompositeFormat.Parse(Strings.EntryRemoveNamed);
    public static readonly CompositeFormat EntryGiveNamed = CompositeFormat.Parse(Strings.EntryGiveNamed);

    public static string Format(CompositeFormat format, params object?[] args) => string.Format(CultureInfo.CurrentCulture, format, args);
}
