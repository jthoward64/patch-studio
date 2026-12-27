// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.BodySlide;
using PatchStudio.DynDolod;
using PatchStudio.LipSync;
using PatchStudio.Pandora;
using PatchStudio.PgPatcher;
using PatchStudio.Tools;
using PatchStudio.VoiceSynth;

namespace PatchStudio.Resources;

/// <summary>Words for why a run for a layer gave nothing.</summary>
internal static class RunFailureText
{
    public static string Of(RunFailedException failed) => failed switch
    {
        BuildFailedException building => BodySlideText.Of(building),
        LipFailedException making => LipText.Of(making),
        SynthFailedException making => SynthText.Of(making),
        LodFailedException making => LodText.Of(making),
        PatchFailedException patching => PgPatcherText.Of(patching),
        BehaviorFailedException => ToolFailureText.Behind(Strings.PandoraStopped, failed),
        _ => throw new ArgumentException($"No words for {failed.GetType().Name}", nameof(failed)),
    };
}
