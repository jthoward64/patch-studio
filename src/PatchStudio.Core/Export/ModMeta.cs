// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using Mutagen.Bethesda;
using PatchStudio.Contract;
using PatchStudio.Core.Modlists.ModManagers;

namespace PatchStudio.Core.Export;

/// <summary>The <c>meta.ini</c> an export carries for Mod Organizer 2: the game, the export's date as its version, and what made it.</summary>
internal static class ModMeta
{
    public const string FileName = MetaIni.FileName;

    public static void Write(IWrittenFiles output, GameRelease release, DateOnly made)
    {
        List<string> lines = ["[General]"];
        if (GameName(release) is { } game)
        {
            lines.Add("gameName=" + game);
        }
        lines.Add("modid=0");
        lines.Add("version=" + made.ToString("yyyy.MM.dd", CultureInfo.InvariantCulture));
        lines.Add("comments=Made with PatchStudio");
        output.WriteLines(FileName, lines);
    }

    // Mod Organizer 2's short names; it fills in the rest on install
    private static string? GameName(GameRelease release) => release switch
    {
        GameRelease.SkyrimSE => "SkyrimSE",
        GameRelease.Fallout4 => "Fallout4",
        _ => null,
    };

    public static bool Is(string path) => path.Equals(FileName, StringComparison.OrdinalIgnoreCase);
}
