// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Hhs;

/// <summary>Which sources of heights HHS reads: its MCM defaults, then the user's MCM settings over them, each a loose file (settings.cpp ReadAllSettings).</summary>
/// <param name="Text">bEnableTextFile.</param>
/// <param name="Json">bEnableJsonFile.</param>
/// <param name="ExtraData">bEnableExtraData.</param>
internal sealed record HhsSettings(bool Text, bool Json, bool ExtraData)
{
    public static readonly string[] Files = ["MCM/Config/FO4HHS/Settings.ini", "MCM/Settings/FO4HHS.ini"];

    public static HhsSettings Read(IModlistContext modlist)
    {
        var settings = new HhsSettings(true, true, true);
        foreach (var file in Files.Where(modlist.IsLoose))
        {
            if (IniValues.Open(modlist, file) is { } ini)
            {
                settings = new HhsSettings(
                    SimpleIniBool.Read(ini.Get("Main", "bEnableTextFile"), settings.Text),
                    SimpleIniBool.Read(ini.Get("Main", "bEnableJsonFile"), settings.Json),
                    SimpleIniBool.Read(ini.Get("Main", "bEnableExtraData"), settings.ExtraData));
            }
        }
        return settings;
    }
}
