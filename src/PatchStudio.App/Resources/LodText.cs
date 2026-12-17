// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.DynDolod;
using PatchStudio.Tools;

namespace PatchStudio.Resources;

/// <summary>Words for DynDOLOD's and xLODGen's runs.</summary>
internal static class LodText
{
    public static string Of(LodProgress progress) => progress.Stage switch
    {
        LodStage.Preparing => Strings.LodPreparing,
        LodStage.Textures => Strings.LodTextures,
        LodStage.Detail => Strings.LodGenerating,
        LodStage.Open => Strings.LodOpen,
        LodStage.Terrain when progress.World is { } world => Formats.Format(Formats.TerrainWorld, world),
        LodStage.Terrain => Strings.TerrainGenerating,
        LodStage.TerrainOpen => Strings.TerrainOpen,
        _ => Strings.LodTaking,
    };

    public static string Of(LodFailedException failed) => failed.Failure switch
    {
        LodFailure.NoWine => Formats.Format(Formats.LodNoWine, WineFlatpak.App),
        LodFailure.NoTexGen => Strings.LodNoTexGen,
        LodFailure.Running => Strings.LodRunning,
        LodFailure.NoRoom => Strings.LodNoRoom,
        _ => failed.Said.Length > 0 ? Punctuation.Labeled(Strings.LodStopped, failed.Said) : Strings.LodStopped,
    };
}
