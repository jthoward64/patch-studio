// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Tests.Pandora;

internal static class PandoraMods
{
    /// <summary>Adds a mod whose patch gives the game's main behavior a variable.</summary>
    public static void Patch(SkyrimMo2 game, string code, string name, string variable)
    {
        game.Files("Moves", $"Pandora_Engine/mod/{code}/info.xml", $"<mod code=\"{code}\"><name>{name}</name><author>Me</author><site>s</site></mod>");
        game.Files("Moves", $"Pandora_Engine/mod/{code}/patches/0_master.xml", $"""
            <patch>
              <Append path="#0106/variableNames"><hkcstring>{variable}</hkcstring></Append>
              <Append path="#0107/wordVariableValues"><hkobject><hkparam name="value">0</hkparam></hkobject></Append>
              <Append path="#0108/variableInfos"><hkobject><hkparam name="role"><hkobject><hkparam name="role">ROLE_DEFAULT</hkparam><hkparam name="flags">0</hkparam></hkobject></hkparam><hkparam name="type">VARIABLE_TYPE_BOOL</hkparam></hkobject></Append>
            </patch>
            """);
    }
}
