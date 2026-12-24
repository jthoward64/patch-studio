// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.DynDolod;

namespace PatchStudio.Resources;

/// <summary>How a grass cache run stands, and why one gave nothing, in words.</summary>
internal static class GrassText
{
    public static string Of(LodProgress progress) => progress.Stage switch
    {
        LodStage.Preparing => Strings.GrassPreparing,
        LodStage.Grass when progress.World is { } world => Formats.Format(Formats.GrassWorld, world),
        LodStage.Grass => Strings.GrassGenerating,
        _ => Strings.GrassTaking,
    };

    public static string Of(LodFailedException failed) => failed.Failure switch
    {
        LodFailure.Running => Strings.GrassRunning,
        LodFailure.NoRoom => Strings.GrassNoRoom,
        _ => ToolFailureText.Behind(failed, failed.Said) is { Length: > 0 } why ? Punctuation.Labeled(Strings.GrassStopped, why) : Strings.GrassStopped,
    };
}
