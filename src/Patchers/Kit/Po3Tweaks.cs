// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Patchers.Kit;

/// <summary>powerof3's Tweaks, whose presence lets frameworks look forms up by editor ID.</summary>
public static class Po3Tweaks
{
    public const string Path = "SKSE/Plugins/po3_Tweaks.dll";

    private const string Ini = "SKSE/Plugins/po3_Tweaks.ini";

    /// <summary>
    /// Whether Tweaks puts editor IDs the game drops into its editor ID map (Fixes.cpp:64-65): installed, and <c>[Fixes]
    /// bLoadEditorIDs</c> not off as REX's store reads it through SimpleIni (TIniSetting.cpp:11-15), on by default (Settings.h:81).
    /// </summary>
    /// <remarks>An INI without <c>bDistantRefLoadCrash</c> has its old keys renamed first, so <c>Load EditorIDs</c> stands in (Settings.cpp:31-52).</remarks>
    public static bool LoadsEditorIds(IModlistContext modlist)
    {
        if (!modlist.FileExists(Path))
        {
            return false;
        }
        if (!modlist.FileExists(Ini))
        {
            return true;
        }
        var fixes = IniFile.Read(modlist, Ini, keyOnly: false).FirstOrDefault(s => s.Name.Equals("Fixes", StringComparison.OrdinalIgnoreCase));
        // without multikey, a repeated key's later value replaces the earlier (SimpleIni.h AddEntry)
        string? Value(string key) => fixes?.Entries.LastOrDefault(e => e.Key.Equals(key, StringComparison.OrdinalIgnoreCase))?.Value;
        var migrating = Value("bDistantRefLoadCrash") is null && Value("Load EditorIDs") is not null;
        return SimpleIniBool.Read(Value(migrating ? "Load EditorIDs" : "bLoadEditorIDs"), fallback: true);
    }
}
