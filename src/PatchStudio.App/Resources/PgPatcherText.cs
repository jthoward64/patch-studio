// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.PgPatcher;

namespace PatchStudio.Resources;

/// <summary>Words for PGPatcher's runs.</summary>
internal static class PgPatcherText
{
    public static string Of(PatchStage stage) => stage switch
    {
        PatchStage.Outfits => Strings.PgPatcherOutfits,
        PatchStage.Preparing => Strings.PgPatcherPreparing,
        PatchStage.Patching => Strings.PgPatcherPatching,
        _ => Strings.PgPatcherTaking,
    };

    public static string Of(PatchFailedException failed) => failed.Failure switch
    {
        PatchFailure.Running => Strings.PgPatcherRunning,
        PatchFailure.NoRoom => Strings.PgPatcherNoRoom,
        _ => failed.Said.Length > 0 ? Punctuation.Labeled(Strings.PgPatcherStopped, failed.Said) : Strings.PgPatcherStopped,
    };
}
