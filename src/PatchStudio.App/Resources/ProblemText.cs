// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Core;
using PatchStudio.Core.Assets;
using PatchStudio.Core.Documents;
using PatchStudio.Core.Export;
using PatchStudio.Core.Import;
using PatchStudio.Core.Logging;
using PatchStudio.Core.Modlists.ModManagers;
using PatchStudio.Core.Modlists.VirtualFiles;
using PatchStudio.Core.NpcAppearance;
using PatchStudio.Core.Patchers;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Logging;
using PatchStudio.Tools;

namespace PatchStudio.Resources;

/// <summary>A problem as the user reads it.</summary>
internal static class ProblemText
{
    /// <summary>What an exception says: the problem it carries, or its own message; logged with its trace, as every failure shown passes through here.</summary>
    public static string Of(Exception error)
    {
        var text = (error as ToolFailedException ?? (error as ProblemException)?.InnerException as ToolFailedException) is { } tool
            ? ToolFailureText.Of(tool)
            : Of(Failures.Of(error));
        Log.For(FailureLog.Category).Shown(text, error);
        return text;
    }

    /// <returns>Null for no problem.</returns>
    public static string? Optional(Problem? problem) => problem is null ? null : Of(problem);

    /// <param name="problem">The problem.</param>
    /// <param name="formName">A form's name or editor ID; its FormKey when null.</param>
    public static string Of(Problem problem, Func<FormKey, string>? formName = null)
    {
        formName ??= form => form.ToString();
        return problem switch
        {
            PatcherText text => text.Text,
            Failed failed => failed.Message,
            NoSession => Strings.ProblemNoSession,
            NotInDataFolder p => Formats.Format(Formats.ProblemNotInDataFolder, p.Path),
            PatcherAssemblyMissing p => Formats.Format(Formats.ProblemPatcherAssemblyMissing, p.Path),
            NoPatcherExported p => Formats.Format(Formats.ProblemNoPatcherExported, p.Patcher),
            SeveralPatchersExported p => Formats.Format(Formats.ProblemSeveralPatchersExported, p.Patcher),
            ContractMismatch p => Formats.Format(Formats.ProblemContractMismatch, p.Patcher, p.Targets, p.Host),
            NotWellFormed p => Formats.Format(Formats.ProblemNotWellFormed, p.Path, p.Message),
            WrongRoot p => Formats.Format(Formats.ProblemWrongRoot, p.Path, p.Expected, p.Found),
            NoVersion p => Formats.Format(Formats.ProblemNoVersion, p.Path),
            FailsSchema p => Punctuation.Labeled(Punctuation.Located(p.Path, p.Line, p.Column), p.Message),
            WrittenByNewer p => Formats.Format(Formats.ProblemWrittenByNewer, p.Path),
            NotEmpty p => Formats.Format(Formats.ProblemNotEmpty, p.Path),
            NotAProject p => Formats.Format(Formats.ProblemNotAProject, p.Path),
            ProjectFolderGone p => Formats.Format(Formats.ProblemProjectFolderGone, p.Path),
            ProjectFilesChanged p => Formats.Format(Formats.ProblemProjectFilesChanged, p.Path),
            UnreadablePart p => Part(p),
            UnknownKeywords p => Formats.Format(Formats.ProblemUnknownKeywords, Punctuation.List(p.EditorIds)),
            RuleChangesNothing => Strings.ProblemRuleChangesNothing,
            NoGamePath p => Formats.Format(Formats.ProblemNoGamePath, p.Profile),
            IniKeyMissing p => Formats.Format(Formats.ProblemIniKeyMissing, p.Ini, p.Key),
            DriveNeedsPrefix p => Formats.Format(Formats.ProblemDriveNeedsPrefix, p.Drive),
            UnsupportedGame p => Formats.Format(Formats.ProblemUnsupportedGame, p.Name),
            UnreadableFile { Path: { } path } p => Punctuation.Labeled(path, Fault(p)),
            UnreadableFile p => Fault(p),
            NotWritable p => Formats.Format(Formats.ProblemNotWritable, formName(p.Record)),
            RecordNotFound p => Formats.Format(Formats.ProblemRecordNotFound, formName(p.Record)),
            CannotOverride p => Formats.Format(Formats.ProblemCannotOverride, formName(p.Record), p.RecordType),
            LinkCleared p => Formats.Format(Formats.ProblemLinkCleared, formName(p.Record)),
            BuiltFileEdited p => Formats.Format(Formats.ProblemBuiltFileEdited, p.Path),
            FaceChoiceGone p => Formats.Format(Formats.ProblemFaceChoiceGone, formName(p.Npc), p.Plugin.FileName),
            FaceAlreadyLoads p => Formats.Format(Formats.ProblemFaceAlreadyLoads, formName(p.Npc), p.Plugin.FileName),
            FaceLinkMissing p => Formats.Format(Formats.ProblemFaceLinkMissing, formName(p.Npc), formName(p.Link)),
            FaceRaceKept p => Formats.Format(Formats.ProblemFaceRaceKept, formName(p.Npc), formName(p.Race), p.Mod),
            FaceLinkCleared p => Formats.Format(Formats.ProblemFaceLinkCleared, formName(p.Record), formName(p.Link), p.Mod),
            FaceGenMissing { Mod: { } mod } p => Formats.Format(Formats.ProblemFaceGenMissing, formName(p.Npc), mod),
            FaceGenMissing p => Formats.Format(Formats.ProblemFaceGenNone, formName(p.Npc)),
            NotOurs p => Formats.Format(Formats.ProblemNotOurs, p.Path),
            NeededPluginNotLoading p => Formats.Format(Formats.ProblemNeededPluginNotLoading, PluginText.Of(p.Plugin)),
            ModlistStillChanging => Strings.ProblemModlistStillChanging,
            LayerFileGone p => Formats.Format(Formats.ProblemLayerFileGone, p.Path),
            LayerFileChanged p => Formats.Format(Formats.ProblemLayerFileChanged, p.Path),
            ForeignFolder p => Formats.Format(Formats.ProblemForeignFolder, p.Folder),
            SpriggitFailed p => Formats.Format(Formats.ProblemSpriggitFailed, p.Plugin, p.Error),
            Unexpressible p => Formats.Format(
                p.Cause switch
                {
                    UnexpressedCause.NoFormat => Formats.ProblemNoFormat,
                    UnexpressedCause.RecordMissing => Formats.ProblemEditRecordMissing,
                    _ => Formats.ProblemUnexpressible,
                },
                formName(p.Edit.Target), ChangeText.Of(p.Edit.Change, formName)),
            NeedsPlugin p => Formats.Format(Formats.ProblemNeedsPlugin, formName(p.Edit.Target), ChangeText.Of(p.Edit.Change, formName)),
            FromWriter p => Punctuation.Labeled(WriterText.Name(p.Writer), Of(p.Problem, formName)),
            WriterFailed p => Formats.Format(Formats.ProblemWriterFailed, WriterText.Name(p.Writer), Of(p.Error, formName)),
            RuleAcrossWriters p => Formats.Format(Formats.ProblemRuleAcrossWriters, p.Records, Punctuation.List(p.Writers.Select(WriterText.Name))),
            RuleAsMatchedNow p => Formats.Format(Formats.ProblemRuleAsMatchedNow, p.Records, WriterText.Name(p.Writer)),
            RuleRecordByRecord p => Formats.Format(Formats.ProblemRuleRecordByRecord, p.Records, WriterText.Name(p.Writer), Split(p)),
            RuleReadsDifferently p => ReadsDifferently(p, formName),
            TraitMissing p => Formats.Format(Formats.ProblemTraitMissing, p.Trait),
            TraitsFailed p => Formats.Format(Formats.ProblemTraitsFailed, p.Patcher, formName(p.Record), Of(p.Error, formName)),
            GeneratedKeepsType p => Formats.Format(Formats.ProblemGeneratedRetype, p.Layer, WriterText.Name(p.Target)),
            WrittenFilesDiffer p => Formats.Format(Formats.ProblemWrittenFilesDiffer, p.Layer, Punctuation.List(p.Files)),
            LayerSupersedes p => Supersedes(p),
            FrameworkLinesUnread p => Formats.Format(
                p.Kind switch
                {
                    UnreadKind.Unsupported => Formats.ProblemLinesUnsupported,
                    UnreadKind.Failing => Formats.ProblemLinesFailing,
                    UnreadKind.Random => Formats.ProblemLinesRandom,
                    UnreadKind.Skipped => Formats.ProblemLinesSkipped,
                    _ => throw new ArgumentOutOfRangeException(nameof(problem), p.Kind, null),
                },
                p.Framework, string.Join('\n', p.Lines)),
            PatcherNotOpened p => Formats.Format(Formats.PatchersFailed, p.Patcher, Of(p.Error)),
            LayerCannotExpress p => Formats.Format(Formats.ProblemLayerCannotExpress, p.Layer, p.Edits.Count, WriterText.Name(p.Writer)),
            PluginsAfterProject p => Formats.Format(Formats.ProblemPluginsAfterProject, p.Plugin.FileName, Punctuation.List(p.After.Select(a => a.FileName.String))),
            PrecombinedEdits p => Formats.Format(Formats.ProblemPrecombinedEdits, p.References.Count, p.Cells),
            CellsSkipped { Missing.Count: 0 } p => Formats.Format(Formats.ProblemCellsSkippedCenter, p.Layer, p.Cells.Count),
            CellsSkipped p => Formats.Format(Formats.ProblemCellsSkipped, p.Layer, p.Cells.Count, Punctuation.List(p.Missing.Select(m => m.FileName.String))),
            RecordGone p => Formats.Format(Formats.ProblemRecordGone, formName(p.Record)),
            RuleWithoutTargets => Strings.ProblemRuleWithoutTargets,
            CannotCreate p => Formats.Format(Formats.ProblemCannotCreate, p.EditorId ?? formName(p.Record), p.RecordType),
            Carried p => Carried(p),
            _ => problem.ToString(),
        };
    }

    /// <summary>Every form the problems name, to look their names up at once.</summary>
    public static IReadOnlySet<FormKey> Forms(IEnumerable<Problem> problems)
    {
        HashSet<FormKey> forms = [];
        foreach (var problem in problems)
        {
            Of(problem, form =>
            {
                forms.Add(form);
                return "";
            });
        }
        return forms;
    }

    private static string Supersedes(LayerSupersedes layer) => layer.Items[0].Reason switch
    {
        SupersededReason.Imported => Formats.Format(Formats.ProblemLayerSupersedes, layer.Layer, layer.Records, Punctuation.List(layer.Items.Select(Superseded))),
        SupersededReason.EarlierOutput => Formats.Format(Formats.ProblemEarlierOutputActive, layer.Layer, Punctuation.List(layer.Items.Select(Superseded))),
        _ => layer.Items[0].Reason.ToString(),
    };

    private static string Superseded(Superseded item)
    {
        var named = item.Mod is { } mod ? Formats.Format(Formats.ProblemSupersededIn, item.Name, mod) : item.Name;
        return item.Lacking.Count > 0 ? Formats.Format(Formats.ProblemSupersededLacking, named, Punctuation.List(item.Lacking)) : named;
    }

    private static string Split(RuleRecordByRecord rule) => rule.Reason switch
    {
        RuleSplitReason.NotOneRecordType => Strings.ProblemSplitNotOneType,
        RuleSplitReason.DiffersByRecord => Strings.ProblemSplitDiffers,
        RuleSplitReason.WriterCannotWrite => Formats.Format(Formats.ProblemSplitCannotWrite, WriterText.Name(rule.Writer)),
        RuleSplitReason.FindsDifferently => Formats.Format(Formats.ProblemSplitFindsDifferently, rule.FoundInGame, rule.Records, WriterText.Name(rule.Writer)),
        _ => rule.Reason.ToString(),
    };

    private static string ReadsDifferently(RuleReadsDifferently rule, Func<FormKey, string> formName)
    {
        string Tests(IReadOnlyList<Contract.Rules.RuleFilter> tests) => Punctuation.List(tests.Select(t => FilterText.Of(t, formName)));
        List<string> parts = [Formats.Format(Formats.ProblemRuleReadsDifferently, rule.Records, WriterText.Name(rule.Writer))];
        if (rule.OnlyInGame.Count > 0)
        {
            parts.Add(Formats.Format(Formats.ProblemReadAlsoTests, Tests(rule.OnlyInGame)));
        }
        if (rule.OnlyInRule.Count > 0)
        {
            parts.Add(Formats.Format(Formats.ProblemReadDoesNotTest, Tests(rule.OnlyInRule)));
        }
        return string.Join("; ", parts);
    }

    private static string Part(UnreadablePart part) => part.Part switch
    {
        DocumentPart.ProjectModlist => Formats.Format(Formats.ProblemNoModlistInProject, part.Path),
        DocumentPart.ProjectAction => Formats.Format(Formats.ProblemUnreadableAction, part.Path),
        DocumentPart.ProjectLayer => Formats.Format(Formats.ProblemLayerMissing, part.Path),
        DocumentPart.Modlist => Formats.Format(Formats.ProblemUnreadableModlist, part.Path),
        _ => part.ToString(),
    };

    private static string Fault(UnreadableFile file) => file.Fault switch
    {
        FileFault.WrongFormat => file.Kind switch
        {
            FileKind.Ba2 => Strings.ProblemNotBa2,
            FileKind.Swf => Strings.ProblemNotSwf,
            FileKind.Dds => Strings.ProblemNotDds,
            FileKind.Svg => Strings.ProblemNotSvg,
            _ => Strings.ProblemNifDoesNotParse,
        },
        FileFault.DoesNotParse => Strings.ProblemNifDoesNotParse,
        FileFault.NoNameTable => Strings.ProblemBa2NoNameTable,
        FileFault.LzmaCompressed => Strings.ProblemSwfLzma,
        FileFault.TagPastEnd => Strings.ProblemSwfTagPastEnd,
        FileFault.UnterminatedString => Strings.ProblemSwfUnterminatedString,
        FileFault.EndsInsideTag => Strings.ProblemSwfEndsInsideTag,
        FileFault.UnknownFillStyle => Formats.Format(Formats.ProblemSwfUnknownFillStyle, file.Code),
        FileFault.UnknownBitmapFormat => Formats.Format(Formats.ProblemSwfUnknownBitmapFormat, file.Code),
        FileFault.BitmapTooShort => Strings.ProblemSwfBitmapTooShort,
        _ => file.ToString(),
    };

    private static string Carried(Carried carried) => carried.Change.Kind switch
    {
        CarriedKind.Field => Formats.Format(Formats.CarriedField, carried.RecordType, carried.Change.Field, carried.Count),
        CarriedKind.ChangedEntries => Formats.Format(Formats.CarriedChangedEntries, carried.RecordType, carried.Count),
        CarriedKind.RemovedEntries => Formats.Format(Formats.CarriedRemovedEntries, carried.RecordType, carried.Count),
        CarriedKind.RemovedFormListEntries => Formats.Format(Formats.CarriedRemovedFormListEntries, carried.RecordType, carried.Count),
        _ => carried.ToString(),
    };
}
