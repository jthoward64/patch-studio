// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Core.Patching;
using PatchStudio.Resources;

namespace PatchStudio.ViewModels.Health;

/// <summary>The names of the kinds of findings the host words, which their checks leave to it.</summary>
internal static class ProblemKindText
{
    /// <param name="code">The finding's code, as <see cref="Core.Health.ProjectProblems"/> gives it.</param>
    /// <returns>Null for a code the host has no name for.</returns>
    public static string? Of(string code) => code switch
    {
        nameof(PatcherNotOpened) => Strings.HealthKindPatcherNotOpened,
        $"{nameof(FrameworkLinesUnread)}.{nameof(UnreadKind.Unsupported)}" => Strings.HealthKindLinesUnsupported,
        $"{nameof(FrameworkLinesUnread)}.{nameof(UnreadKind.Failing)}" => Strings.HealthKindLinesFailing,
        $"{nameof(FrameworkLinesUnread)}.{nameof(UnreadKind.Random)}" => Strings.HealthKindLinesRandom,
        $"{nameof(FrameworkLinesUnread)}.{nameof(UnreadKind.Skipped)}" => Strings.HealthKindLinesSkipped,
        nameof(PluginsAfterProject) => Strings.HealthKindPluginsAfter,
        $"{nameof(LayerSupersedes)}.{nameof(SupersededReason.Imported)}" => Strings.HealthKindSupersedesImported,
        $"{nameof(LayerSupersedes)}.{nameof(SupersededReason.EarlierOutput)}" => Strings.HealthKindSupersedesOutput,
        nameof(Core.Export.WriterFailed) => Strings.HealthKindWriterFailed,
        nameof(LayerCannotExpress) => Strings.HealthKindCannotExpress,
        nameof(WrittenFilesDiffer) => Strings.HealthKindFilesDiffer,
        nameof(RecordGone) => Strings.HealthKindRecordGone,
        nameof(TraitMissing) => Strings.HealthKindTraitMissing,
        nameof(TraitsFailed) => Strings.HealthKindTraitsFailed,
        nameof(RuleWithoutTargets) => Strings.HealthKindNoTargets,
        nameof(PrecombinedEdits) => Strings.HealthKindPrecombinedEdits,
        nameof(CellsSkipped) => Strings.HealthKindCellsSkipped,
        nameof(CannotCreate) => Strings.HealthKindCannotCreate,
        _ => null,
    };
}
