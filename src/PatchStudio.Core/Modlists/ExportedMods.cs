// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Modlists;

/// <summary>Folders PatchStudio exports into carry a marker; a mod folder with one is never read as part of a modlist.</summary>
public static class ExportedMods
{
    /// <summary>Lists the files the last export wrote.</summary>
    public const string Marker = ".patchstudio-export";

    public static bool IsExport(string folder) => File.Exists(Path.Combine(folder, Marker));
}
