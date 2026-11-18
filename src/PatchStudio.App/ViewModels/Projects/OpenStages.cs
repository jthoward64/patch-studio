// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core;
using PatchStudio.Resources;

namespace PatchStudio.ViewModels.Projects;

internal static class OpenStages
{
    private static readonly int Count = Enum.GetValues<OpenStage>().Length;

    /// <returns>What the step is doing, for the user.</returns>
    public static string Text(OpenStage stage) => stage switch
    {
        OpenStage.ScanningFiles => Strings.OpenScanningFiles,
        OpenStage.ReadingLoadOrder => Strings.OpenReadingLoadOrder,
        OpenStage.IndexingArchives => Strings.OpenIndexingArchives,
        OpenStage.ReadingRecordTypes => Strings.OpenReadingRecordTypes,
        OpenStage.OpeningPatchers => Strings.OpeningPatchers,
        OpenStage.Replaying => Strings.OpenReplaying,
        _ => throw new ArgumentOutOfRangeException(nameof(stage)),
    };

    /// <returns>How much of opening is done when the step starts, from 0 to 1.</returns>
    public static double Done(OpenStage stage) => (double)stage / Count;
}
