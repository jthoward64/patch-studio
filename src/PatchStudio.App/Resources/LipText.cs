// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.LipSync;
using PatchStudio.Tools;

namespace PatchStudio.Resources;

/// <summary>Words for making lip data.</summary>
internal static class LipText
{
    /// <summary>LipGenerator, and what it comes with.</summary>
    public const string Program = "LipGenerator (Fallout 4: Creation Kit)";

    public static string Of(LipFailedException failed) => failed.Failure switch
    {
        LipFailure.NoWine => Formats.Format(Formats.LipsNoWine, WineFlatpak.App),
        LipFailure.Running => Strings.LipsRunning,
        LipFailure.NothingMade => Strings.LipsNothingMade,
        LipFailure.NoRoom => Strings.LipsNoRoom,
        _ => ToolFailureText.Behind(failed, failed.Said) is { Length: > 0 } why ? Punctuation.Labeled(Strings.LipsDidNotStart, why) : Strings.LipsDidNotStart,
    };
}
