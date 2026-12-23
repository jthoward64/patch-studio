// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Tools;
using PatchStudio.VoiceSynth;

namespace PatchStudio.Resources;

/// <summary>Words for making voice files.</summary>
internal static class SynthText
{
    public static string Of(SynthFailedException failed) => failed.Failure switch
    {
        SynthFailure.NoWine => Formats.Format(Formats.SynthNoWine, WineFlatpak.App),
        SynthFailure.Running => Strings.SynthRunning,
        SynthFailure.PortTaken => Strings.SynthPortTaken,
        SynthFailure.NothingMade => Strings.SynthNothingMade,
        SynthFailure.NoRoom => Strings.SynthNoRoom,
        _ => failed.Said.Length > 0 ? Punctuation.Labeled(Strings.SynthDidNotStart, failed.Said) : Strings.SynthDidNotStart,
    };
}
